package dev.jagoba.lostielauncher.service.game

import dev.jagoba.lostielauncher.core.coroutines.TestDispatcherProvider
import dev.jagoba.lostielauncher.core.di.NetworkModule
import dev.jagoba.lostielauncher.model.DownloadedFile
import dev.jagoba.lostielauncher.model.GameInstallationRequest
import dev.jagoba.lostielauncher.model.GameInstallationResult
import dev.jagoba.lostielauncher.model.GameLaunchResult
import dev.jagoba.lostielauncher.model.GameTarget
import dev.jagoba.lostielauncher.model.InstalledGameManifest
import dev.jagoba.lostielauncher.model.InstalledGameManifestOptions
import dev.jagoba.lostielauncher.model.InstalledGamesState
import dev.jagoba.lostielauncher.model.KirinOptions
import dev.jagoba.lostielauncher.model.LocalGame
import dev.jagoba.lostielauncher.service.library.LocalLibraryStore
import dev.jagoba.lostielauncher.util.file.FileDigests
import dev.jagoba.lostielauncher.util.log.Logger
import io.kotest.matchers.collections.shouldBeEmpty
import io.kotest.matchers.shouldBe
import io.mockk.coEvery
import io.mockk.every
import io.mockk.mockk
import io.mockk.verify
import java.io.File
import java.nio.file.Path
import java.util.UUID
import java.util.zip.ZipEntry
import java.util.zip.ZipOutputStream
import kotlinx.coroutines.test.StandardTestDispatcher
import kotlinx.coroutines.test.runTest
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.io.TempDir
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.NullSource
import org.junit.jupiter.params.provider.ValueSource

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
    private val library = mockk<LocalLibraryStore>(relaxed = true)
    private val game = GameTarget(null, "Pokémon Añil")
    private val options get() = KirinOptions(directory.resolve("games").toFile(), File(""), "", "", "", "", "", "")
    private val gameDirectory get() = File(options.gamesRoot, "pok-mon-a-il")
    private val manifestFile get() = directory.resolve("manifests/pok-mon-a-il.json").toFile()
    private val manifest = InstalledGameManifest("pok-mon-a-il", UUID.randomUUID(), game.name, "v1.0.0", null)
    private val manifests by lazy {
        FileInstalledGameManifestStore(
            InstalledGameManifestOptions(directory.resolve("manifests").toFile()),
            NetworkModule.provideJson(),
            logger,
            TestDispatcherProvider(dispatcher),
        )
    }

    private fun createSut() = KirinGameLaunchService(
        PendingGameLaunchService(logger),
        shortcut,
        kirinSetup,
        options,
        TestDispatcherProvider(dispatcher),
        logger,
    )

    @Test
    fun `opens the Kirin shortcut for an existing game directory`() = runTest(dispatcher) {
        gameDirectory.mkdirs()

        createSut().launch(game) shouldBe GameLaunchResult.Launched

        verify(exactly = 1) { shortcut.open(gameDirectory) }
    }

    @Test
    fun `opens an installed game after it rewrites its mkxp json with other content and size`() = runTest(dispatcher) {
        installGame()
        File(gameDirectory, "mkxp.json").writeText("""{"fullscreen":true,"volume":40}""")

        createSut().launch(game) shouldBe GameLaunchResult.Launched

        verify(exactly = 1) { shortcut.open(gameDirectory) }
    }

    @ParameterizedTest
    @ValueSource(
        strings = [
            """{"mkxp.json":{"size":1,"sha256":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa"}}""",
            """{"../escape.txt":{"size":-1,"sha256":"short"}}""",
            """"broken"""",
        ],
    )
    fun `opens a game whose older manifest lists files and keeps its metadata over the shared registry`(files: String) =
        runTest(dispatcher) {
            val installation = installGame()
            manifestFile.writeText(
                """{"gameId":"pok-mon-a-il","id":"${manifest.id}","name":"Pokémon Añil","version":"v1.0.0",""" +
                    """"files":$files}""",
            )
            coEvery { library.getGames() } returns listOf(LocalGame(manifest.id, game.name, "999", "fake"))

            createSut().launch(game) shouldBe GameLaunchResult.Launched
            installation.refreshInstalled()

            verify(exactly = 1) { shortcut.open(gameDirectory) }
            manifests.readAll() shouldBe listOf(manifest)
            installation.installedGames.value shouldBe InstalledGamesState.Available(listOf(manifest.game))
        }

    @ParameterizedTest
    @NullSource
    @ValueSource(strings = ["", "{not json"])
    fun `opens an installed game whose internal manifest is missing or unreadable`(content: String?) =
        runTest(dispatcher) {
            installGame()
            if (content == null) manifestFile.delete() else manifestFile.writeText(content)
            manifests.readAll().shouldBeEmpty()

            createSut().launch(game) shouldBe GameLaunchResult.Launched

            verify(exactly = 1) { shortcut.open(gameDirectory) }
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

    private suspend fun installGame(): ArchiveGameInstallationService {
        val archive = directory.resolve("game.zip").toFile()
        ZipOutputStream(archive.outputStream()).use { zip ->
            for ((name, content) in listOf("Game.exe" to "exe", "mkxp.json" to "{}")) {
                zip.putNextEntry(ZipEntry(name))
                zip.write(content.toByteArray())
                zip.closeEntry()
            }
        }
        val installation = ArchiveGameInstallationService(
            PendingGameInstallationService(logger),
            library,
            manifests,
            mockk(relaxed = true),
            options,
            mockk { every { isGranted() } returns true },
            { 0L },
            TestDispatcherProvider(dispatcher),
            logger,
        )
        val request = GameInstallationRequest(
            DownloadedFile(manifest.gameId, manifest.name, manifest.version, null, archive.path),
            manifest.id,
            FileDigests.sha256(archive, options.archiveBufferSizeBytes),
            manifest.variant,
        )
        installation.install(request) shouldBe GameInstallationResult.Installed(manifest.game)
        return installation
    }
}
