package dev.jagoba.lostielauncher.service.game

import dev.jagoba.lostielauncher.core.coroutines.DispatcherProvider
import dev.jagoba.lostielauncher.model.InstalledGameManifest
import dev.jagoba.lostielauncher.model.InstalledGameManifestOptions
import dev.jagoba.lostielauncher.util.file.AtomicFileWriter
import dev.jagoba.lostielauncher.util.log.Logger
import java.io.File
import java.io.IOException
import java.util.UUID
import javax.inject.Inject
import javax.inject.Singleton
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock
import kotlinx.coroutines.withContext
import kotlinx.serialization.Serializable
import kotlinx.serialization.json.Json

internal interface InstalledGameManifestStore {
    suspend fun readAll(): List<InstalledGameManifest>

    suspend fun write(manifest: InstalledGameManifest)

    suspend fun remove(gameId: String)
}

@Singleton
internal class FileInstalledGameManifestStore @Inject constructor(
    private val options: InstalledGameManifestOptions,
    private val json: Json,
    private val logger: Logger,
    private val dispatchers: DispatcherProvider,
) : InstalledGameManifestStore {
    private val gate = Mutex()

    override suspend fun readAll(): List<InstalledGameManifest> = withContext(dispatchers.io) {
        gate.withLock {
            if (!options.directory.isDirectory) return@withLock emptyList()
            val files = options.directory
                .listFiles { file -> file.isFile && file.name.endsWith(MANIFEST_EXTENSION) }
                .orEmpty()
                .sortedBy(File::getName)
            files.mapNotNull { file ->
                val expectedGameId = file.name.removeSuffix(MANIFEST_EXTENSION)
                try {
                    decode(file, expectedGameId).also { decoded ->
                        if (decoded == null) logger.error("Ignoring invalid internal game manifest '${file.name}'.")
                    }
                } catch (cancelled: CancellationException) {
                    throw cancelled
                } catch (error: Exception) {
                    logger.error("Could not read internal game manifest '${file.name}'.", error)
                    null
                }
            }
        }
    }

    override suspend fun write(manifest: InstalledGameManifest) = withContext(dispatchers.io) {
        gate.withLock {
            val file = manifestFile(manifest.gameId)
                ?: throw IOException("Invalid manifest id: '${manifest.gameId}'.")
            encode(file, manifest)
        }
    }

    override suspend fun remove(gameId: String) = withContext(dispatchers.io) {
        gate.withLock {
            val file = manifestFile(gameId) ?: return@withLock
            if (file.exists() && !file.delete()) {
                logger.error("Could not delete internal game manifest for $gameId.")
            }
        }
    }

    private fun manifestFile(gameId: String): File? {
        if (gameId.isBlank() || '/' in gameId || '\\' in gameId) return null
        val file = File(options.directory, "$gameId$MANIFEST_EXTENSION")
        return file.takeIf { it.canonicalFile.parentFile == options.directory.canonicalFile }
    }

    private fun encode(file: File, manifest: InstalledGameManifest) {
        val payload = ManifestPayload(
            gameId = manifest.gameId,
            id = manifest.id.toString(),
            name = manifest.name,
            version = manifest.version,
            variant = manifest.variant,
        )
        AtomicFileWriter.writeText(file, json.encodeToString(payload))
    }

    private fun decode(file: File, expectedGameId: String): InstalledGameManifest? {
        val payload = json.decodeFromString<ManifestPayload>(file.readText())
        if (payload.gameId != expectedGameId || payload.name.isBlank()) return null
        val id = runCatching { UUID.fromString(payload.id) }.getOrNull() ?: return null
        return InstalledGameManifest(
            gameId = payload.gameId,
            id = id,
            name = payload.name,
            version = payload.version,
            variant = payload.variant,
        )
    }

    private companion object {
        const val MANIFEST_EXTENSION = ".json"
    }
}

@Serializable
private data class ManifestPayload(
    val gameId: String,
    val id: String,
    val name: String,
    val version: String,
    val variant: String? = null,
)
