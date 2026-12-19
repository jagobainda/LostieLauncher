package dev.jagoba.lostielauncher.service.game

import dev.jagoba.lostielauncher.model.InstalledGameManifest
import dev.jagoba.lostielauncher.model.LocalGame
import dev.jagoba.lostielauncher.model.MissingGameId
import io.kotest.matchers.shouldBe
import java.util.UUID
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test

@DisplayName("InstalledGameIntegrity")
class InstalledGameIntegrityTest {
    private val gameId = UUID.fromString("11111111-2222-3333-4444-555555555555")

    @Test
    fun `overrides tampered version and variant in the shared registry using the internal manifest`() {
        val manifest = InstalledGameManifest("demo", gameId, "Demo", "v1.0.0", null)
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
        val manifest = InstalledGameManifest("demo", gameId, "Demo", "v1.0.0", null)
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
        val present = InstalledGameManifest("demo", gameId, "Demo", "v1.0.0", null)
        val deleted = InstalledGameManifest("gone", UUID.randomUUID(), "Gone", "v1.0.0", null)

        val reconciled = InstalledGameIntegrity.reconcileInstalledGames(
            registryGames = listOf(legacy),
            manifests = listOf(present, deleted),
            directoryExists = { it == "demo" },
        )

        reconciled shouldBe listOf(legacy, present.game)
    }
}
