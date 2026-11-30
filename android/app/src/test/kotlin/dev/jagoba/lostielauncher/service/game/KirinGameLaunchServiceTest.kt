package dev.jagoba.lostielauncher.service.game

import dev.jagoba.lostielauncher.core.coroutines.TestDispatcherProvider
import dev.jagoba.lostielauncher.model.GameLaunchResult
import dev.jagoba.lostielauncher.model.GameTarget
import dev.jagoba.lostielauncher.model.InstalledGameFileDigest
import dev.jagoba.lostielauncher.model.InstalledGameManifest
import dev.jagoba.lostielauncher.model.InstalledGameManifestLookup
import dev.jagoba.lostielauncher.model.InstalledGameManifestOptions
import dev.jagoba.lostielauncher.model.KirinOptions
import dev.jagoba.lostielauncher.util.file.FileDigests
import dev.jagoba.lostielauncher.util.log.Logger
import io.kotest.matchers.shouldBe
import io.mockk.coEvery
import io.mockk.coVerify
import io.mockk.every
import io.mockk.mockk
import io.mockk.verify
import java.io.File
import java.io.IOException
import java.nio.file.Path
import java.util.UUID
import kotlinx.coroutines.test.StandardTestDispatcher
import kotlinx.coroutines.test.runTest
import kotlinx.serialization.json.Json
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.io.TempDir

@DisplayName("KirinGameLaunchService")
class KirinGameLaunchServiceTest {
    @TempDir
    lateinit var directory: Path

    private val dispatcher = StandardTestDispatcher()
    private val logger = mockk<Logger>(relaxed = true)
    private val shortcut = mockk<KirinShortcut>(relaxed = true)
    private val kirinSetup = mockk<KirinSetupService> {
        coEvery { isOfficialKirinInstalled() } returns true
    }
    private val manifests = mockk<InstalledGameManifestStore> {
        coEvery { read(any()) } returns InstalledGameManifestLookup.NotFound
        coEvery { replace(any(), any()) } returns true
    }
    private val game = GameTarget(null, "Pokémon Añil")
    private val gameDirectory get() = directory.resolve("pok-mon-a-il").toFile()

    private fun createSut(manifestStore: InstalledGameManifestStore = manifests) = KirinGameLaunchService(
        PendingGameLaunchService(logger),
        shortcut,
        kirinSetup,
        manifestStore,
        KirinOptions(directory.toFile(), File(""), "", "", "", "", "", ""),
        TestDispatcherProvider(dispatcher),
        logger,
    )

    @Test
    fun `opens the Kirin shortcut for a legacy game directory without a manifest`() = runTest(dispatcher) {
        gameDirectory.mkdirs()

        createSut().launch(game) shouldBe GameLaunchResult.Launched

        verify(exactly = 1) { shortcut.open(gameDirectory) }
    }

    @Test
    fun `opens the Kirin shortcut when every manifest file matches and ignores extra runtime files`() =
        runTest(dispatcher) {
            val manifest = installedManifest("Game.exe" to "original")
            File(gameDirectory, "Save/Game.rxdata").apply {
                parentFile?.mkdirs()
                writeText("save-data")
            }
            coEvery { manifests.read("pok-mon-a-il") } returns InstalledGameManifestLookup.Found(manifest)

            createSut().launch(game) shouldBe GameLaunchResult.Launched

            verify(exactly = 1) { shortcut.open(gameDirectory) }
        }

    @Test
    fun `refuses to launch a game when a file recorded in the manifest was modified`() = runTest(dispatcher) {
        val manifest = installedManifest("Game.exe" to "original")
        File(gameDirectory, "Game.exe").apply {
            writeText("tampered")
            setLastModified(lastModified() + 60_000)
        }
        coEvery { manifests.read("pok-mon-a-il") } returns InstalledGameManifestLookup.Found(manifest)

        createSut().launch(game) shouldBe GameLaunchResult.IntegrityMismatch

        verify(exactly = 0) { shortcut.open(any()) }
    }

    @Test
    fun `does not rewrite the manifest when every file keeps its recorded size and modification time`() =
        runTest(dispatcher) {
            val manifest = installedManifest("Game.exe" to "original")
            coEvery { manifests.read("pok-mon-a-il") } returns InstalledGameManifestLookup.Found(manifest)

            createSut().launch(game) shouldBe GameLaunchResult.Launched

            coVerify(exactly = 0) { manifests.replace(any(), any()) }
        }

    @Test
    fun `records modification times after fully verifying a manifest written without them`() = runTest(dispatcher) {
        val store = createStore()
        val manifest = installedManifest("Game.exe" to "original", "Data/Map001.rxdata" to "map", recordTimes = false)
        store.write(manifest)

        createSut(store).launch(game) shouldBe GameLaunchResult.Launched

        store.read("pok-mon-a-il") shouldBe InstalledGameManifestLookup.Found(
            manifest.copy(
                files = manifest.files.mapValues { (path, digest) ->
                    digest.copy(lastModifiedMillis = File(gameDirectory, path).lastModified())
                },
            ),
        )
        verify(exactly = 1) { shortcut.open(gameDirectory) }
    }

    @Test
    fun `leaves a manifest without modification times untouched when one of its files was altered`() =
        runTest(dispatcher) {
            val store = createStore()
            val manifest = installedManifest("Game.exe" to "original", recordTimes = false)
            store.write(manifest)
            File(gameDirectory, "Game.exe").writeText("tampered")

            createSut(store).launch(game) shouldBe GameLaunchResult.IntegrityMismatch

            store.read("pok-mon-a-il") shouldBe InstalledGameManifestLookup.Found(manifest)
            verify(exactly = 0) { shortcut.open(any()) }
        }

    @Test
    fun `opens the game when the refreshed manifest cannot be saved`() = runTest(dispatcher) {
        val manifest = installedManifest("Game.exe" to "original", recordTimes = false)
        coEvery { manifests.read("pok-mon-a-il") } returns InstalledGameManifestLookup.Found(manifest)
        coEvery { manifests.replace(any(), any()) } throws IOException("disk full")

        createSut().launch(game) shouldBe GameLaunchResult.Launched

        verify(exactly = 1) { shortcut.open(gameDirectory) }
        verify(exactly = 1) { logger.error(match { "pok-mon-a-il" in it }, ofType<IOException>()) }
    }

    @Test
    fun `refuses to launch a game when its internal manifest is unreadable`() = runTest(dispatcher) {
        gameDirectory.mkdirs()
        coEvery { manifests.read("pok-mon-a-il") } returns InstalledGameManifestLookup.Corrupted

        createSut().launch(game) shouldBe GameLaunchResult.IntegrityMismatch

        verify(exactly = 0) { shortcut.open(any()) }
    }

    @Test
    fun `reports a missing game directory without opening Kirin`() = runTest(dispatcher) {
        createSut().launch(game) shouldBe GameLaunchResult.GameNotFound

        verify(exactly = 0) { shortcut.open(any()) }
    }

    @Test
    fun `refuses to hand off a game if the installed signer has changed`() = runTest(dispatcher) {
        gameDirectory.mkdirs()
        coEvery { kirinSetup.isOfficialKirinInstalled() } returns false

        createSut().launch(game) shouldBe GameLaunchResult.LaunchFailed

        verify(exactly = 0) { shortcut.open(any()) }
    }

    @Test
    fun `reports a failed launch when Kirin cannot be opened`() = runTest(dispatcher) {
        gameDirectory.mkdirs()
        every { shortcut.open(any()) } throws IllegalStateException("No activity")

        createSut().launch(game) shouldBe GameLaunchResult.LaunchFailed
    }

    private fun createStore() = FileInstalledGameManifestStore(
        InstalledGameManifestOptions(directory.resolve("manifests").toFile()),
        Json { ignoreUnknownKeys = true },
        logger,
        TestDispatcherProvider(dispatcher),
    )

    private suspend fun installedManifest(
        vararg files: Pair<String, String>,
        recordTimes: Boolean = true,
    ): InstalledGameManifest {
        val digests = files.associate { (path, content) ->
            val file = File(gameDirectory, path).apply {
                parentFile?.mkdirs()
                writeText(content)
            }
            val digest = FileDigests.sha256(file, 4 * 1024)
            path to InstalledGameFileDigest(digest.size, digest.sha256, file.lastModified().takeIf { recordTimes })
        }
        return InstalledGameManifest("pok-mon-a-il", UUID.randomUUID(), game.name, "v1.0.0", null, digests)
    }
}
