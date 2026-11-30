package dev.jagoba.lostielauncher.ui.screen

import dev.jagoba.lostielauncher.content.stringsFor
import dev.jagoba.lostielauncher.model.AppLanguage
import dev.jagoba.lostielauncher.model.DownloadStatus
import dev.jagoba.lostielauncher.model.GameInstallationState
import dev.jagoba.lostielauncher.model.LibraryCardStatus
import dev.jagoba.lostielauncher.model.LocalGame
import dev.jagoba.lostielauncher.ui.component.downloadProgressDetail
import dev.jagoba.lostielauncher.ui.viewmodel.InstalledGameUiState
import dev.jagoba.lostielauncher.ui.viewmodel.LibraryGameUiState
import dev.jagoba.lostielauncher.ui.viewmodel.testDownload
import dev.jagoba.lostielauncher.ui.viewmodel.testGame
import dev.jagoba.lostielauncher.util.format.FreeSpaceFormatter
import io.kotest.matchers.shouldBe
import io.kotest.matchers.shouldNotBe
import java.util.UUID
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test

@DisplayName("CardStateMapping")
class CardStateMappingTest {
    private val game = testGame(version = "v2.0")

    @Test
    fun `downloading library row carries progress speed and remaining time`() {
        val card = libraryRow(DownloadStatus.DOWNLOADING, LibraryCardStatus.DOWNLOADING).toCardState()
        card.title shouldBe game.name
        card.size shouldBe FreeSpaceFormatter.formatGigabytes(game.sizeGb)
        card.version shouldBe "v2.0"
        card.progress shouldBe 50f
        card.speed shouldBe "0.0 KB/s"
        card.remainingTime shouldBe "10s"
        card.canPause shouldBe true
        card.canCancel shouldBe true
    }

    @Test
    fun `queued library row waits for a connection without a stale speed`() {
        val card = libraryRow(DownloadStatus.QUEUED, LibraryCardStatus.DOWNLOADING).toCardState()
        card.waitingForConnection shouldBe true
        card.waitingForWifi shouldBe false
        card.speed shouldBe null
        card.progress shouldBe 50f
        downloadProgressDetail(card, stringsFor(AppLanguage.ENG)) shouldBe
            stringsFor(AppLanguage.ENG).statusWaitingForConnection
        libraryRow(DownloadStatus.DOWNLOADING, LibraryCardStatus.DOWNLOADING).toCardState()
            .waitingForConnection shouldBe false
    }

    @Test
    fun `queued automatic library row shows waiting for Wi-Fi and keeps cancel`() {
        val card = libraryRow(DownloadStatus.QUEUED, LibraryCardStatus.DOWNLOADING, automatic = true).toCardState()
        card.waitingForWifi shouldBe true
        card.waitingForConnection shouldBe false
        card.canCancel shouldBe true
        card.speed shouldBe null
        downloadProgressDetail(card, stringsFor(AppLanguage.ENG)) shouldBe
            stringsFor(AppLanguage.ENG).statusWaitingForWifi
        downloadProgressDetail(card, stringsFor(AppLanguage.ESP)) shouldBe
            stringsFor(AppLanguage.ESP).statusWaitingForWifi
        libraryRow(DownloadStatus.DOWNLOADING, LibraryCardStatus.DOWNLOADING, automatic = true).toCardState()
            .waitingForWifi shouldBe false
    }

    @Test
    fun `paused library row has no speed and keeps its progress`() {
        val card = libraryRow(DownloadStatus.PAUSED, LibraryCardStatus.PAUSED).toCardState()
        card.speed shouldBe null
        card.progress shouldBe 50f
        card.canPause shouldBe false
    }

    @Test
    fun `library row without transfer starts at zero`() {
        val row = libraryRow(null, LibraryCardStatus.AVAILABLE)
        val card = row.copy(download = null).toCardState()
        card.progress shouldBe 0f
        card.speed shouldBe null
        card.canCancel shouldBe false
    }

    @Test
    fun `extracting library row carries installation progress separately from the completed download`() {
        val row = libraryRow(DownloadStatus.COMPLETED, LibraryCardStatus.EXTRACTING)
            .copy(installation = GameInstallationState.Extracting(37))

        row.toCardState().extractionProgress shouldBe 37f
        row.copy(installation = GameInstallationState.Extracting()).toCardState().extractionProgress shouldBe null
    }

    @Test
    fun `orphan download row without known size maps an empty size label`() {
        val card = libraryRow(DownloadStatus.QUEUED, LibraryCardStatus.DOWNLOADING)
            .copy(formattedSize = "")
            .toCardState()
        card.size shouldBe ""
    }

    @Test
    fun `library card keys never collide with the status banner key`() {
        libraryGameKey(testGame(name = "Library Status Banner").gameId) shouldNotBe LIBRARY_BANNER_KEY
        libraryGameKey(testGame(name = "Banner").gameId) shouldNotBe LIBRARY_BANNER_KEY
        libraryGameKey(LIBRARY_BANNER_KEY) shouldNotBe LIBRARY_BANNER_KEY
    }

    @Test
    fun `installed row shows the catalogue version only when it is an update`() {
        installedRow(hasUpdate = true).toCardState().updateVersion shouldBe "v2.0"
        installedRow(hasUpdate = false).toCardState().updateVersion shouldBe null
    }

    @Test
    fun `installed row maps its guards`() {
        val card = installedRow(hasUpdate = false).copy(isUpdating = true).toCardState()
        card.title shouldBe "Local Name"
        card.installedVersion shouldBe "v1.0"
        card.specialType shouldBe "NUZLOCKE"
        card.logoUrl shouldBe game.logoUrl
        card.canPlay shouldBe false
        card.canSwitchSpecialVersion shouldBe false
        card.canUninstall shouldBe true
        card.isUpdating shouldBe true
    }

    @Test
    fun `installed row that is launching disables play and carries the launch status`() {
        val card = installedRow(hasUpdate = false).copy(isLaunching = true).toCardState()
        card.isLaunching shouldBe true
        card.canPlay shouldBe false
        card.canUninstall shouldBe true
        installedRow(hasUpdate = false).toCardState().isLaunching shouldBe false
    }

    private fun libraryRow(status: DownloadStatus?, cardStatus: LibraryCardStatus, automatic: Boolean = false) =
        LibraryGameUiState(
            game = game,
            download = testDownload(game, status ?: DownloadStatus.PAUSED, automatic = automatic),
            installation = null,
            status = cardStatus,
            remainingTime = "10s",
            canStart = cardStatus == LibraryCardStatus.AVAILABLE,
            canUpdate = false,
            canSwitchSpecialVersion = true,
        )

    private fun installedRow(hasUpdate: Boolean) = InstalledGameUiState(
        game = LocalGame(UUID.randomUUID(), "Local Name", "v1.0", "NUZLOCKE"),
        remote = game,
        hasUpdate = hasUpdate,
        isUpdating = false,
        isUninstalling = false,
    )
}
