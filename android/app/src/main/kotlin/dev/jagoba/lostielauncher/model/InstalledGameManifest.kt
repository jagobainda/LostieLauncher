package dev.jagoba.lostielauncher.model

import java.io.File
import java.util.UUID

data class InstalledGameManifest(
    val gameId: String,
    val id: UUID,
    val name: String,
    val version: String,
    val variant: String?,
) {
    val game: LocalGame get() = LocalGame(id, name, version, variant)
}

internal data class InstalledGameManifestOptions(val directory: File)
