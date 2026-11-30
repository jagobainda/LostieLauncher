package dev.jagoba.lostielauncher.service.game

import dev.jagoba.lostielauncher.model.InstalledGameFileDigest
import dev.jagoba.lostielauncher.model.InstalledGameManifest
import dev.jagoba.lostielauncher.model.LocalGame
import dev.jagoba.lostielauncher.model.MissingGameId
import dev.jagoba.lostielauncher.model.gameSlug
import dev.jagoba.lostielauncher.util.file.FileDigests
import java.io.File
import java.io.IOException
import java.nio.file.Files
import java.nio.file.LinkOption
import java.nio.file.Path
import java.nio.file.attribute.BasicFileAttributes
import java.util.Locale
import java.util.UUID
import java.util.concurrent.ConcurrentHashMap
import java.util.concurrent.atomic.AtomicInteger
import java.util.concurrent.atomic.AtomicReference
import kotlinx.coroutines.coroutineScope
import kotlinx.coroutines.ensureActive
import kotlinx.coroutines.launch

internal sealed interface InstalledGameIntegrityResult {
    data class Valid(val manifest: InstalledGameManifest) : InstalledGameIntegrityResult

    data class Mismatch(val reason: String) : InstalledGameIntegrityResult
}

internal object InstalledGameIntegrity {
    suspend fun verify(
        directory: File,
        manifest: InstalledGameManifest,
        bufferSizeBytes: Int,
        workers: Int,
    ): InstalledGameIntegrityResult {
        val canonicalRoot = try {
            directory.canonicalFile.toPath()
        } catch (error: IOException) {
            return InstalledGameIntegrityResult.Mismatch("could not resolve game directory: ${error.message}")
        }
        val files = GameFiles(directory.toPath().toAbsolutePath().normalize(), canonicalRoot, bufferSizeBytes)
        val entries = manifest.files.entries.toList()
        val next = AtomicInteger()
        val mismatch = AtomicReference<InstalledGameIntegrityResult.Mismatch?>()
        val refreshed = ConcurrentHashMap<String, InstalledGameFileDigest>()
        coroutineScope {
            repeat(workers.coerceAtLeast(1)) {
                launch {
                    while (mismatch.get() == null) {
                        ensureActive()
                        val (relativePath, expected) = entries.getOrNull(next.getAndIncrement()) ?: break
                        when (val check = files.check(relativePath, expected)) {
                            is FileCheck.Matched -> check.newModifiedMillis?.let { modified ->
                                refreshed[relativePath] = expected.copy(lastModifiedMillis = modified)
                            }

                            is FileCheck.Failed ->
                                mismatch.compareAndSet(null, InstalledGameIntegrityResult.Mismatch(check.reason))
                        }
                    }
                }
            }
        }
        return mismatch.get() ?: InstalledGameIntegrityResult.Valid(
            if (refreshed.isEmpty()) manifest else manifest.copy(files = manifest.files + refreshed),
        )
    }

    fun lastModifiedMillis(file: Path): Long? = readAttributes(file)?.lastModifiedTime()?.toMillis()

    private fun readAttributes(file: Path): BasicFileAttributes? = try {
        Files.readAttributes(file, BasicFileAttributes::class.java, LinkOption.NOFOLLOW_LINKS)
    } catch (_: IOException) {
        null
    }

    private sealed interface FileCheck {
        data class Matched(val newModifiedMillis: Long?) : FileCheck

        data class Failed(val reason: String) : FileCheck
    }

    private class GameFiles(private val root: Path, private val canonicalRoot: Path, private val bufferSizeBytes: Int) {
        private val containedDirectories = ConcurrentHashMap<Path, Boolean>()

        suspend fun check(relativePath: String, expected: InstalledGameFileDigest): FileCheck {
            val target = root.resolve(relativePath).normalize()
            if (!target.startsWith(root) || target == root) {
                return FileCheck.Failed("invalid manifest entry '$relativePath'")
            }
            val attributes = readAttributes(target)
            if (attributes?.isRegularFile != true) return FileCheck.Failed("missing file '$relativePath'")
            val contained = try {
                containedDirectories.getOrPut(target.parent) {
                    target.parent.toFile().canonicalFile.toPath().startsWith(canonicalRoot)
                }
            } catch (error: IOException) {
                return FileCheck.Failed("could not resolve '$relativePath': ${error.message}")
            }
            if (!contained) return FileCheck.Failed("file '$relativePath' escapes game directory")
            if (attributes.size() != expected.size) return FileCheck.Failed("size mismatch for '$relativePath'")
            val modifiedTime = attributes.lastModifiedTime()
            val modified = modifiedTime.toMillis()
            if (modified == expected.lastModifiedMillis) return FileCheck.Matched(newModifiedMillis = null)
            val actual = try {
                FileDigests.sha256(target.toFile(), bufferSizeBytes)
            } catch (error: IOException) {
                return FileCheck.Failed("could not read '$relativePath': ${error.message}")
            }
            if (actual.size != expected.size || !actual.sha256.equals(expected.sha256, ignoreCase = true)) {
                return FileCheck.Failed("digest mismatch for '$relativePath'")
            }
            val after = readAttributes(target)
            val unchanged = after?.isRegularFile == true &&
                after.size() == expected.size &&
                after.lastModifiedTime() == modifiedTime
            return FileCheck.Matched(modified.takeIf { unchanged })
        }
    }

    fun reconcileInstalledGames(
        registryGames: List<LocalGame>,
        manifests: List<InstalledGameManifest>,
        directoryExists: (String) -> Boolean,
        onMismatch: (manifest: InstalledGameManifest, registryEntry: LocalGame) -> Unit = { _, _ -> },
    ): List<LocalGame> {
        val bySlug = manifests.associateBy { it.gameId }
        val byId = manifests.filter { it.id != MissingGameId }.associateBy { it.id }
        val matchedManifestIds = mutableSetOf<String>()
        val result = mutableListOf<LocalGame>()
        val seenIds = mutableSetOf<UUID>()
        val seenKeys = mutableSetOf<String>()

        fun addUnique(game: LocalGame) {
            val key = gameSlug(game.name).ifEmpty { game.name.lowercase(Locale.ROOT) }
            val idUnique = game.id == MissingGameId || seenIds.add(game.id)
            val keyUnique = seenKeys.add(key)
            if (idUnique && keyUnique) result += game
        }

        for (entry in registryGames) {
            val manifest = bySlug[gameSlug(entry.name)]
                ?: entry.id.takeUnless { it == MissingGameId }?.let(byId::get)
            if (manifest != null) {
                matchedManifestIds += manifest.gameId
                if (entry != manifest.game) onMismatch(manifest, entry)
                addUnique(manifest.game)
            } else {
                addUnique(entry)
            }
        }

        for (manifest in manifests) {
            if (manifest.gameId !in matchedManifestIds && directoryExists(manifest.gameId)) {
                addUnique(manifest.game)
            }
        }

        return result
    }
}
