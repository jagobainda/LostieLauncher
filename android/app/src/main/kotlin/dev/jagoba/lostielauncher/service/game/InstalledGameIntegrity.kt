package dev.jagoba.lostielauncher.service.game

import dev.jagoba.lostielauncher.model.InstalledGameManifest
import dev.jagoba.lostielauncher.model.LocalGame
import dev.jagoba.lostielauncher.model.MissingGameId
import dev.jagoba.lostielauncher.model.gameSlug
import java.util.Locale
import java.util.UUID

internal object InstalledGameIntegrity {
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
