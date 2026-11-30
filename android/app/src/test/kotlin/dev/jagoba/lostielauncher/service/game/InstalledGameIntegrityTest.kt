package dev.jagoba.lostielauncher.service.game

import dev.jagoba.lostielauncher.model.InstalledGameFileDigest
import dev.jagoba.lostielauncher.model.InstalledGameManifest
import dev.jagoba.lostielauncher.model.LocalGame
import dev.jagoba.lostielauncher.model.MissingGameId
import dev.jagoba.lostielauncher.util.file.FileDigests
import io.kotest.matchers.shouldBe
import java.io.File
import java.io.IOException
import java.nio.file.Files
import java.nio.file.Path
import java.util.UUID
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.withContext
import org.junit.jupiter.api.Assumptions.assumeTrue
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.io.TempDir
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.ValueSource

@DisplayName("InstalledGameIntegrity")
class InstalledGameIntegrityTest {
    @TempDir
    lateinit var directory: Path

    private val gameDir get() = directory.resolve("demo").toFile()
    private val gameId = UUID.fromString("11111111-2222-3333-4444-555555555555")

    @Test
    fun `accepts a game directory whose manifest files match and ignores extra runtime files`() = runTest {
        writeFile("Game.exe", "exe-content")
        writeFile("Data/Scripts.rxdata", "scripts")
        val manifest = createManifest("Game.exe", "Data/Scripts.rxdata")
        writeFile("Save/Game.rxdata", "player-save")

        InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS) shouldBe
            InstalledGameIntegrityResult.Valid(manifest)
    }

    @Test
    fun `accepts a file whose size and modification time match without reading its content`() = runTest {
        writeFile("Game.exe", "abcd")
        val manifest = createManifest("Game.exe").withFile("Game.exe") { it.copy(sha256 = "0".repeat(64)) }

        InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS) shouldBe
            InstalledGameIntegrityResult.Valid(manifest)
    }

    @Test
    fun `hashes a file whose modification time changed and records the new time when its content still matches`() =
        runTest {
            writeFile("Game.exe", "abcd")
            val manifest = createManifest("Game.exe")
            File(gameDir, "Game.exe").setLastModified(CHANGED_TIME)

            val result = InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)

            result shouldBe InstalledGameIntegrityResult.Valid(
                manifest.withFile("Game.exe") { it.copy(lastModifiedMillis = CHANGED_TIME) },
            )
        }

    @Test
    fun `rejects a file whose modification time and content changed while its size stayed the same`() = runTest {
        writeFile("Game.exe", "abcd")
        val manifest = createManifest("Game.exe")
        writeFile("Game.exe", "abce").setLastModified(CHANGED_TIME)

        val result = InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)

        result shouldBe InstalledGameIntegrityResult.Mismatch("digest mismatch for 'Game.exe'")
    }

    @Test
    fun `rejects a file whose size changed without hashing it`() = runTest {
        writeFile("Data/asset.txt", "original")
        val manifest = createManifest("Data/asset.txt").withFile("Data/asset.txt") { it.copy(sha256 = "0".repeat(64)) }
        val recordedTime = File(gameDir, "Data/asset.txt").lastModified()
        writeFile("Data/asset.txt", "tampered-longer").setLastModified(recordedTime)

        val result = InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)

        result shouldBe InstalledGameIntegrityResult.Mismatch("size mismatch for 'Data/asset.txt'")
    }

    @ParameterizedTest
    @ValueSource(booleans = [false, true])
    fun `rejects a manifest file that is missing or was replaced by a directory`(replacedByDirectory: Boolean) =
        runTest {
            writeFile("Game.exe", "exe")
            val manifest = createManifest("Game.exe")
            File(gameDir, "Game.exe").delete()
            if (replacedByDirectory) File(gameDir, "Game.exe").mkdirs()

            val result = InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)

            result shouldBe InstalledGameIntegrityResult.Mismatch("missing file 'Game.exe'")
        }

    @Test
    fun `rejects a manifest file that was replaced by a symbolic link`() = runTest {
        writeFile("Game.exe", "exe")
        val manifest = createManifest("Game.exe")
        val copy = writeFile("Data/Game.exe", "exe").apply { setLastModified(File(gameDir, "Game.exe").lastModified()) }
        File(gameDir, "Game.exe").delete()
        createSymbolicLinkOrSkip(gameDir.toPath().resolve("Game.exe"), copy.toPath())

        val result = InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)

        result shouldBe InstalledGameIntegrityResult.Mismatch("missing file 'Game.exe'")
    }

    @Test
    fun `rejects a file whose parent directory was replaced by a link outside the game`() = runTest {
        val original = writeFile("Data/Scripts.rxdata", "scripts")
        val manifest = createManifest("Data/Scripts.rxdata")
        val outside = directory.resolve("outside").toFile()
        File(outside, "Scripts.rxdata").apply {
            parentFile?.mkdirs()
            writeText("scripts")
            setLastModified(original.lastModified())
        }
        File(gameDir, "Data").deleteRecursively()
        createSymbolicLinkOrSkip(gameDir.toPath().resolve("Data"), outside.toPath())

        val result = InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)

        result shouldBe InstalledGameIntegrityResult.Mismatch("file 'Data/Scripts.rxdata' escapes game directory")
    }

    @Test
    fun `verifies every file of a manifest without modification times and records them`() = runTest {
        writeFile("Game.exe", "exe").setLastModified(INSTALL_TIME)
        writeFile("Data/Scripts.rxdata", "scripts").setLastModified(CHANGED_TIME)
        val manifest = createManifest("Game.exe", "Data/Scripts.rxdata", recordTimes = false)

        val result = InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)

        result shouldBe InstalledGameIntegrityResult.Valid(
            manifest
                .withFile("Game.exe") { it.copy(lastModifiedMillis = INSTALL_TIME) }
                .withFile("Data/Scripts.rxdata") { it.copy(lastModifiedMillis = CHANGED_TIME) },
        )
    }

    @Test
    fun `records the modification time of every file when several workers verify in parallel`() = runTest {
        val paths = (1..FILE_COUNT).map { index -> "Data/Map$index.rxdata" }
        paths.forEach { path -> writeFile(path, path).setLastModified(INSTALL_TIME) }
        val manifest = createManifest(*paths.toTypedArray(), recordTimes = false)

        val result = withContext(Dispatchers.Default) {
            InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)
        }

        result shouldBe InstalledGameIntegrityResult.Valid(
            manifest.copy(
                files = manifest.files.mapValues { (_, digest) ->
                    digest.copy(lastModifiedMillis = INSTALL_TIME)
                },
            ),
        )
    }

    @Test
    fun `rejects an altered file of a manifest without modification times`() = runTest {
        writeFile("Game.exe", "abcd")
        val manifest = createManifest("Game.exe", recordTimes = false)
        writeFile("Game.exe", "abce")

        val result = InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)

        result shouldBe InstalledGameIntegrityResult.Mismatch("digest mismatch for 'Game.exe'")
    }

    @ParameterizedTest
    @ValueSource(strings = ["../outside.txt", "Data/../../outside.txt"])
    fun `rejects a manifest entry that escapes the game directory`(entry: String) = runTest {
        writeFile("Game.exe", "exe")
        val outside = directory.resolve("outside.txt").toFile().apply { writeText("outside") }
        val digest = FileDigests.sha256(outside, BUFFER_SIZE)
        val manifest = createManifest("Game.exe").let { manifest ->
            manifest.copy(
                files =
                manifest.files +
                    (entry to InstalledGameFileDigest(digest.size, digest.sha256, outside.lastModified())),
            )
        }

        val result = InstalledGameIntegrity.verify(gameDir, manifest, BUFFER_SIZE, WORKERS)

        result shouldBe InstalledGameIntegrityResult.Mismatch("invalid manifest entry '$entry'")
    }

    @Test
    fun `overrides tampered version and variant in the shared registry using the internal manifest`() {
        val manifest = InstalledGameManifest("demo", gameId, "Demo", "v1.0.0", null, emptyMap())
        val tampered = LocalGame(gameId, "Demo", "999", "fake")
        var mismatches = 0

        val reconciled = InstalledGameIntegrity.reconcileInstalledGames(
            registryGames = listOf(tampered),
            manifests = listOf(manifest),
            directoryExists = { true },
            onMismatch = { _, _ -> mismatches++ },
        )

        reconciled shouldBe listOf(LocalGame(gameId, "Demo", "v1.0.0", null))
        mismatches shouldBe 1
    }

    @Test
    fun `matches a renamed shared registry entry by catalogue id and deduplicates duplicates`() {
        val manifest = InstalledGameManifest("demo", gameId, "Demo", "v1.0.0", null, emptyMap())
        val renamed = LocalGame(gameId, "Forged Name", "999", "fake")
        val duplicate = LocalGame(MissingGameId, "Demo", "999", null)

        val reconciled = InstalledGameIntegrity.reconcileInstalledGames(
            registryGames = listOf(renamed, duplicate),
            manifests = listOf(manifest),
            directoryExists = { true },
        )

        reconciled shouldBe listOf(LocalGame(gameId, "Demo", "v1.0.0", null))
    }

    @Test
    fun `keeps legacy games without a manifest and restores manifest-backed games missing from the registry`() {
        val legacy = LocalGame(UUID.randomUUID(), "Legacy Game", "v1.0.0", null)
        val present = InstalledGameManifest("demo", gameId, "Demo", "v1.0.0", null, emptyMap())
        val deleted = InstalledGameManifest("gone", UUID.randomUUID(), "Gone", "v1.0.0", null, emptyMap())

        val reconciled = InstalledGameIntegrity.reconcileInstalledGames(
            registryGames = listOf(legacy),
            manifests = listOf(present, deleted),
            directoryExists = { it == "demo" },
        )

        reconciled shouldBe listOf(legacy, present.game)
    }

    private fun writeFile(relativePath: String, content: String): File = File(gameDir, relativePath).apply {
        parentFile?.mkdirs()
        writeText(content)
    }

    private suspend fun createManifest(vararg paths: String, recordTimes: Boolean = true): InstalledGameManifest {
        val digests = paths.associateWith { path ->
            val file = File(gameDir, path)
            val digest = FileDigests.sha256(file, BUFFER_SIZE)
            InstalledGameFileDigest(digest.size, digest.sha256, file.lastModified().takeIf { recordTimes })
        }
        return InstalledGameManifest("demo", gameId, "Demo", "v1.0.0", null, digests)
    }

    private fun createSymbolicLinkOrSkip(link: Path, target: Path) {
        val created = try {
            Files.createSymbolicLink(link, target)
            true
        } catch (_: IOException) {
            false
        } catch (_: UnsupportedOperationException) {
            false
        }
        assumeTrue(created, "This environment cannot create symbolic links.")
    }

    private fun InstalledGameManifest.withFile(
        path: String,
        change: (InstalledGameFileDigest) -> InstalledGameFileDigest,
    ): InstalledGameManifest = copy(files = files + (path to change(files.getValue(path))))

    private companion object {
        const val BUFFER_SIZE = 4 * 1024
        const val WORKERS = 4
        const val FILE_COUNT = 200
        const val INSTALL_TIME = 1_700_000_000_000L
        const val CHANGED_TIME = 1_700_000_100_000L
    }
}
