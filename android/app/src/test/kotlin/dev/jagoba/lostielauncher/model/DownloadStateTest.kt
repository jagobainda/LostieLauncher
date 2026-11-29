package dev.jagoba.lostielauncher.model

import io.kotest.matchers.shouldBe
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.CsvSource

@DisplayName("DownloadState")
class DownloadStateTest {
    @ParameterizedTest
    @CsvSource(
        "QUEUED, false, true",
        "QUEUED, true, false",
        "DOWNLOADING, false, true",
        "DOWNLOADING, true, true",
        "INSTALLING, false, true",
        "INSTALLING, true, true",
        "PAUSED, false, false",
        "PAUSED, true, false",
        "COMPLETED, true, false",
        "FAILED, true, false",
        "INSTALLATION_FAILED, true, false",
        "PERMISSION_DENIED, true, false",
        "CANCELLED, true, false",
    )
    fun `hasActiveDownload counts blocking transfers and ignores non-blocking rows`(
        status: DownloadStatus,
        automatic: Boolean,
        expected: Boolean,
    ) {
        listOf(snapshot(status, automatic)).hasActiveDownload shouldBe expected
    }

    @Test
    fun `hasActiveDownload still detects a blocking download alongside a waiting automatic download`() {
        val rows = listOf(
            snapshot(DownloadStatus.QUEUED, automatic = true),
            snapshot(DownloadStatus.DOWNLOADING, automatic = false),
        )

        rows.hasActiveDownload shouldBe true
    }

    private fun snapshot(status: DownloadStatus, automatic: Boolean) = DownloadSnapshot(
        gameId = "demo",
        displayName = "Demo",
        version = "v1.0",
        status = status,
        percent = 0.0,
        bytesPerSecond = 0.0,
        downloadedBytes = 0,
        totalBytes = null,
        errorMessage = null,
        automatic = automatic,
    )
}
