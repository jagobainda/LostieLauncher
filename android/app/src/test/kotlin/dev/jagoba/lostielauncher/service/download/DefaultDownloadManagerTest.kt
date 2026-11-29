package dev.jagoba.lostielauncher.service.download

import app.cash.turbine.test
import dev.jagoba.lostielauncher.core.coroutines.TestDispatcherProvider
import dev.jagoba.lostielauncher.model.DownloadCommandResult
import dev.jagoba.lostielauncher.model.DownloadOptions
import dev.jagoba.lostielauncher.model.DownloadRequest
import dev.jagoba.lostielauncher.model.DownloadStatus
import dev.jagoba.lostielauncher.model.GameDownloadArgs
import dev.jagoba.lostielauncher.util.log.Logger
import io.kotest.matchers.shouldBe
import io.mockk.coEvery
import io.mockk.coVerify
import io.mockk.every
import io.mockk.mockk
import io.mockk.slot
import io.mockk.verify
import java.io.File
import java.time.Clock
import java.time.Instant
import java.time.ZoneOffset
import java.util.UUID
import kotlinx.coroutines.CancellationException
import kotlinx.coroutines.CompletableDeferred
import kotlinx.coroutines.CoroutineDispatcher
import kotlinx.coroutines.async
import kotlinx.coroutines.flow.flow
import kotlinx.coroutines.flow.flowOf
import kotlinx.coroutines.test.StandardTestDispatcher
import kotlinx.coroutines.test.runTest
import kotlinx.coroutines.yield
import org.junit.jupiter.api.BeforeEach
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.EnumSource
import org.junit.jupiter.params.provider.ValueSource

@DisplayName("DefaultDownloadManager")
class DefaultDownloadManagerTest {
    private val dao = mockk<DownloadDao>()
    private val scheduler = mockk<DownloadWorkScheduler>()
    private val fileStore = mockk<DownloadFileStore>()
    private val logger = mockk<Logger>(relaxed = true)
    private val workId = UUID.fromString("11111111-2222-3333-4444-555555555555")
    private val waitingStatuses = listOf(DownloadStatus.QUEUED.name)
    private val destinationPath = File("downloads/demo.zip").absolutePath
    private val keptDestinationPath = File("downloads/kept.zip").absolutePath

    @BeforeEach
    fun configureDefaults() {
        every { dao.observeAll() } returns flowOf(emptyList())
        every { scheduler.nextId() } returns workId
        every { scheduler.enqueue(any(), any(), any()) } returns Unit
        coEvery { scheduler.cancel(any()) } returns Unit
        every { fileStore.destinationFor(any()) } returns File(destinationPath)
        every { fileStore.isManagedPath(any()) } returns true
        every { fileStore.relocatePath(any()) } answers { firstArg() }
        every { fileStore.deleteArtifacts(any()) } returns 0
        every { fileStore.hasResumablePartial(any()) } returns false
        every { fileStore.hasArtifacts(any()) } returns true
        every { fileStore.purgeStale(any(), any(), any(), any()) } returns 0
        coEvery { dao.get(any()) } returns null
        coEvery { dao.getWithStatuses(any()) } returns emptyList()
        coEvery { dao.deleteByGameIds(any()) } returns 0
        coEvery { dao.upsert(any()) } returns Unit
        coEvery { dao.setStatus(any(), any(), any(), any()) } returns Unit
        coEvery { dao.cancelAutomatic(any(), any(), any(), any()) } returns 1
    }

    @Test
    fun `starts one durable work request`() = runTest {
        val entity = slot<DownloadEntity>()
        val sut = createSut(StandardTestDispatcher(testScheduler))

        val result = sut.start(request())

        result shouldBe DownloadCommandResult.ACCEPTED
        coVerify(exactly = 1) { dao.upsert(capture(entity)) }
        entity.captured.status shouldBe DownloadStatus.QUEUED.name
        entity.captured.url shouldBe "https://cdn.test/games/demo/1.zip"
        entity.captured.expectedSha256 shouldBe "a".repeat(64)
        entity.captured.variant shouldBe null
        entity.captured.automatic shouldBe false
        verify(exactly = 1) { fileStore.deleteArtifacts(destinationPath) }
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `enqueues automatic downloads with an unmetered network requirement`() = runTest {
        val entity = slot<DownloadEntity>()
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request(requiresUnmeteredNetwork = true)) shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) { dao.upsert(capture(entity)) }
        entity.captured.automatic shouldBe true
        verify(exactly = 1) { scheduler.enqueue("demo", workId, true) }
    }

    @Test
    fun `keeps the unmetered network requirement when retrying a failed partial automatically`() = runTest {
        coEvery { dao.get("demo") } returns entity(DownloadStatus.FAILED)
        coEvery { dao.replaceWork(any(), any(), any(), any(), any()) } returns 1
        every { fileStore.hasResumablePartial(destinationPath) } returns true
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request(requiresUnmeteredNetwork = true)) shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) {
            dao.replaceWork("demo", DownloadStatus.FAILED.name, workId.toString(), DownloadStatus.QUEUED.name, true)
        }
        verify(exactly = 1) { scheduler.enqueue("demo", workId, true) }
    }

    @Test
    fun `retries a failed matching download without deleting its resumable partial`() = runTest {
        coEvery { dao.get("demo") } returns entity(DownloadStatus.FAILED, automatic = true)
        coEvery { dao.replaceWork(any(), any(), any(), any(), any()) } returns 1
        every { fileStore.hasResumablePartial(destinationPath) } returns true
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request()) shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) {
            dao.replaceWork("demo", DownloadStatus.FAILED.name, workId.toString(), DownloadStatus.QUEUED.name, false)
        }
        coVerify(exactly = 0) { dao.upsert(any()) }
        verify(exactly = 0) { fileStore.deleteArtifacts(any()) }
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `retries a legacy failed download without deleting its resumable partial`() = runTest {
        coEvery { dao.get("demo") } returns entity(DownloadStatus.FAILED).copy(
            expectedSha256 = null,
            variant = null,
        )
        coEvery { dao.replaceWork(any(), any(), any(), any(), any()) } returns 1
        every { fileStore.hasResumablePartial(destinationPath) } returns true
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request()) shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) {
            dao.replaceWork("demo", DownloadStatus.FAILED.name, workId.toString(), DownloadStatus.QUEUED.name, false)
        }
        coVerify(exactly = 0) { dao.upsert(any()) }
        verify(exactly = 0) { fileStore.deleteArtifacts(any()) }
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @ParameterizedTest
    @ValueSource(strings = ["hash", "variant"])
    fun `does not reuse a partial when its pinned metadata changes`(changedMetadata: String) = runTest {
        val existing = when (changedMetadata) {
            "hash" -> entity(DownloadStatus.FAILED).copy(expectedSha256 = "b".repeat(64))
            else -> entity(DownloadStatus.FAILED).copy(variant = "special")
        }
        val replacement = slot<DownloadEntity>()
        coEvery { dao.get("demo") } returns existing
        every { fileStore.hasResumablePartial(destinationPath) } returns true
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request()) shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 0) { dao.replaceWork(any(), any(), any(), any(), any()) }
        coVerify(exactly = 1) { dao.upsert(capture(replacement)) }
        replacement.captured.expectedSha256 shouldBe request().expectedSha256
        replacement.captured.variant shouldBe request().variant
        verify(exactly = 1) { fileStore.deleteArtifacts(destinationPath) }
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `cleans up legacy artifacts when starting a fresh download over an unmanaged failed row`() = runTest {
        val legacyPath = File("legacy/downloads/demo.zip").absolutePath
        coEvery { dao.get("demo") } returns entity(DownloadStatus.FAILED).copy(destinationPath = legacyPath)
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request()) shouldBe DownloadCommandResult.ACCEPTED

        verify(exactly = 1) { fileStore.deleteArtifacts(destinationPath) }
        verify(exactly = 1) { fileStore.deleteArtifacts(legacyPath) }
    }

    @Test
    fun `restarts a paused download in internal storage when its saved path is legacy`() = runTest {
        val legacyPath = File("legacy/downloads/demo.zip").absolutePath
        val updated = slot<DownloadEntity>()
        coEvery { dao.get("demo") } returns
            entity(DownloadStatus.PAUSED, automatic = true).copy(destinationPath = legacyPath)
        every { fileStore.isManagedPath(legacyPath) } returns false
        every { fileStore.relocatePath(legacyPath) } returns destinationPath
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.resume("demo") shouldBe DownloadCommandResult.ACCEPTED

        verify(exactly = 1) { fileStore.deleteArtifacts(legacyPath) }
        coVerify(exactly = 0) { dao.replaceWork(any(), any(), any(), any(), any()) }
        coVerify(exactly = 1) { dao.upsert(capture(updated)) }
        updated.captured shouldBe entity(DownloadStatus.QUEUED, automatic = false).copy(
            destinationPath = destinationPath,
            percent = 0.0,
            bytesPerSecond = 0.0,
            downloadedBytes = 0,
            totalBytes = null,
        )
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `redownloads into internal storage instead of reusing an archive at a legacy path`() = runTest {
        val legacyPath = File("legacy/downloads/demo.zip").absolutePath
        val updated = slot<DownloadEntity>()
        coEvery { dao.get("demo") } returns
            entity(DownloadStatus.INSTALLATION_FAILED, automatic = true).copy(destinationPath = legacyPath)
        every { fileStore.isManagedPath(legacyPath) } returns false
        every { fileStore.relocatePath(legacyPath) } returns destinationPath
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.retry("demo") shouldBe DownloadCommandResult.ACCEPTED

        verify(exactly = 0) { fileStore.hasArchive(any()) }
        verify(exactly = 1) { fileStore.deleteArtifacts(legacyPath) }
        coVerify(exactly = 1) { dao.upsert(capture(updated)) }
        updated.captured shouldBe entity(DownloadStatus.QUEUED, automatic = false).copy(
            destinationPath = destinationPath,
            percent = 0.0,
            downloadedBytes = 0,
            totalBytes = null,
        )
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `rejects a second active download`() = runTest {
        coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returns listOf(entity(DownloadStatus.DOWNLOADING))
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request()) shouldBe DownloadCommandResult.BUSY

        coVerify(exactly = 0) { dao.upsert(any()) }
        verify(exactly = 0) { scheduler.enqueue(any(), any(), any()) }
    }

    @Test
    fun `manual start evicts a waiting automatic download and deletes its artifacts`() = runTest {
        val otherWorkId = UUID.fromString("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")
        val otherPath = File("downloads/other.zip").absolutePath
        val waiting = entity(DownloadStatus.QUEUED, automatic = true).copy(
            gameId = "other",
            workId = otherWorkId.toString(),
            destinationPath = otherPath,
        )
        coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returns listOf(waiting)
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request()) shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) {
            dao.cancelAutomatic("other", otherWorkId.toString(), waitingStatuses, DownloadStatus.CANCELLED.name)
        }
        coVerify(exactly = 1) { scheduler.cancel(otherWorkId) }
        verify(exactly = 1) { fileStore.deleteArtifacts(otherPath) }
        coVerify(exactly = 1) { dao.upsert(match { it.gameId == "demo" && !it.automatic }) }
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `manual start returns busy without deleting artifacts if eviction loses a race`() = runTest {
        val otherWorkId = UUID.fromString("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")
        val otherPath = File("downloads/other.zip").absolutePath
        val waiting = entity(DownloadStatus.QUEUED, automatic = true).copy(
            gameId = "other",
            workId = otherWorkId.toString(),
            destinationPath = otherPath,
        )
        coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returnsMany listOf(
            listOf(waiting),
            listOf(waiting.copy(status = DownloadStatus.DOWNLOADING.name)),
        )
        coEvery {
            dao.cancelAutomatic("other", otherWorkId.toString(), waitingStatuses, DownloadStatus.CANCELLED.name)
        } returns 0
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request()) shouldBe DownloadCommandResult.BUSY

        coVerify(exactly = 1) {
            dao.cancelAutomatic("other", otherWorkId.toString(), waitingStatuses, DownloadStatus.CANCELLED.name)
        }
        coVerify(exactly = 0) { scheduler.cancel(any()) }
        verify(exactly = 0) { fileStore.deleteArtifacts(any()) }
        coVerify(exactly = 0) { dao.upsert(any()) }
        verify(exactly = 0) { scheduler.enqueue(any(), any(), any()) }
    }

    @ParameterizedTest
    @EnumSource(value = DownloadStatus::class, names = ["DOWNLOADING", "INSTALLING"])
    fun `manual start returns busy while an automatic download is downloading or installing`(status: DownloadStatus) =
        runTest {
            val active = entity(status, automatic = true).copy(gameId = "other")
            coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returns listOf(active)
            val sut = createSut(StandardTestDispatcher(testScheduler))

            sut.start(request()) shouldBe DownloadCommandResult.BUSY

            coVerify(exactly = 0) { dao.cancelAutomatic(any(), any(), any(), any()) }
            coVerify(exactly = 0) { scheduler.cancel(any()) }
            verify(exactly = 0) { fileStore.deleteArtifacts(any()) }
            coVerify(exactly = 0) { dao.upsert(any()) }
            verify(exactly = 0) { scheduler.enqueue(any(), any(), any()) }
        }

    @Test
    fun `automatic start returns busy while another automatic download is waiting for Wi-Fi`() = runTest {
        val waiting = entity(DownloadStatus.QUEUED, automatic = true).copy(gameId = "other")
        coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returns listOf(waiting)
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.start(request(requiresUnmeteredNetwork = true)) shouldBe DownloadCommandResult.BUSY

        coVerify(exactly = 0) { dao.cancelAutomatic(any(), any(), any(), any()) }
        coVerify(exactly = 0) { scheduler.cancel(any()) }
        coVerify(exactly = 0) { dao.upsert(any()) }
        verify(exactly = 0) { scheduler.enqueue(any(), any(), any()) }
    }

    @Test
    fun `pauses active work after persisting the paused state`() = runTest {
        coEvery { dao.get("demo") } returns entity(DownloadStatus.DOWNLOADING)
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.pause("demo") shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) { dao.setStatus("demo", DownloadStatus.PAUSED.name, null, false) }
        coVerify(exactly = 1) { scheduler.cancel(workId) }
    }

    @Test
    fun `does not pause an installation in progress`() = runTest {
        coEvery { dao.get("demo") } returns entity(DownloadStatus.INSTALLING)
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.pause("demo") shouldBe DownloadCommandResult.INVALID_STATE

        coVerify(exactly = 0) { dao.setStatus(any(), any(), any(), any()) }
        coVerify(exactly = 0) { scheduler.cancel(any()) }
    }

    @Test
    fun `retries a failed installation from the kept archive with a new worker`() = runTest {
        val entity = slot<DownloadEntity>()
        coEvery { dao.get("demo") } returns entity(DownloadStatus.INSTALLATION_FAILED, automatic = true).copy(
            workId = "old-work",
            errorMessage = "ExtractionFailed",
        )
        every { fileStore.hasArchive(destinationPath) } returns true
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.retry("demo") shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) { dao.upsert(capture(entity)) }
        entity.captured shouldBe entity(DownloadStatus.INSTALLING, automatic = false)
        verify(exactly = 0) { fileStore.deleteArtifacts(any()) }
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `downloads the archive again when a failed installation no longer has it`() = runTest {
        val entity = slot<DownloadEntity>()
        coEvery { dao.get("demo") } returns entity(DownloadStatus.INSTALLATION_FAILED, automatic = true)
        every { fileStore.hasArchive(destinationPath) } returns false
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.retry("demo") shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) { dao.upsert(capture(entity)) }
        entity.captured shouldBe
            entity(DownloadStatus.QUEUED, automatic = false).copy(percent = 0.0, downloadedBytes = 0, totalBytes = null)
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `only retries a failed installation when no other download is active`() = runTest {
        coEvery { dao.get("demo") } returnsMany listOf(
            entity(DownloadStatus.FAILED),
            entity(DownloadStatus.INSTALLATION_FAILED),
        )
        coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returns listOf(entity(DownloadStatus.DOWNLOADING))
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.retry("demo") shouldBe DownloadCommandResult.INVALID_STATE
        sut.retry("demo") shouldBe DownloadCommandResult.BUSY

        coVerify(exactly = 0) { dao.upsert(any()) }
        verify(exactly = 0) { scheduler.enqueue(any(), any(), any()) }
    }

    @Test
    fun `manual retry evicts a waiting automatic download and converts the retried row to manual`() = runTest {
        val otherWorkId = UUID.fromString("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")
        val otherPath = File("downloads/other.zip").absolutePath
        val waiting = entity(DownloadStatus.QUEUED, automatic = true).copy(
            gameId = "other",
            workId = otherWorkId.toString(),
            destinationPath = otherPath,
        )
        val updated = slot<DownloadEntity>()
        coEvery { dao.get("demo") } returns entity(DownloadStatus.INSTALLATION_FAILED, automatic = true)
        coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returns listOf(waiting)
        every { fileStore.hasArchive(destinationPath) } returns true
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.retry("demo") shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) {
            dao.cancelAutomatic("other", otherWorkId.toString(), waitingStatuses, DownloadStatus.CANCELLED.name)
        }
        coVerify(exactly = 1) { scheduler.cancel(otherWorkId) }
        verify(exactly = 1) { fileStore.deleteArtifacts(otherPath) }
        coVerify(exactly = 1) { dao.upsert(capture(updated)) }
        updated.captured.automatic shouldBe false
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `resumes a paused transfer with a new worker`() = runTest {
        coEvery { dao.get("demo") } returns entity(DownloadStatus.PAUSED, automatic = true)
        coEvery { dao.replaceWork(any(), any(), any(), any(), any()) } returns 1
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.resume("demo") shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) {
            dao.replaceWork("demo", DownloadStatus.PAUSED.name, workId.toString(), DownloadStatus.QUEUED.name, false)
        }
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `manual resume evicts a waiting automatic download and converts the resumed row to manual`() = runTest {
        val otherWorkId = UUID.fromString("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")
        val otherPath = File("downloads/other.zip").absolutePath
        val waiting = entity(DownloadStatus.QUEUED, automatic = true).copy(
            gameId = "other",
            workId = otherWorkId.toString(),
            destinationPath = otherPath,
        )
        coEvery { dao.get("demo") } returns entity(DownloadStatus.PAUSED, automatic = true)
        coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returns listOf(waiting)
        coEvery { dao.replaceWork(any(), any(), any(), any(), any()) } returns 1
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.resume("demo") shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) {
            dao.cancelAutomatic("other", otherWorkId.toString(), waitingStatuses, DownloadStatus.CANCELLED.name)
        }
        coVerify(exactly = 1) { scheduler.cancel(otherWorkId) }
        verify(exactly = 1) { fileStore.deleteArtifacts(otherPath) }
        coVerify(exactly = 1) {
            dao.replaceWork("demo", DownloadStatus.PAUSED.name, workId.toString(), DownloadStatus.QUEUED.name, false)
        }
        verify(exactly = 1) { scheduler.enqueue("demo", workId, false) }
    }

    @Test
    fun `cancels work and removes every transfer artifact`() = runTest {
        coEvery { dao.get("demo") } returns entity(DownloadStatus.PAUSED)
        every { fileStore.deleteArtifacts(destinationPath) } returns 2
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.cancel("demo") shouldBe DownloadCommandResult.ACCEPTED

        coVerify(exactly = 1) { dao.setStatus("demo", DownloadStatus.CANCELLED.name, null, true) }
        coVerify(exactly = 1) { scheduler.cancel(workId) }
        verify(exactly = 1) { fileStore.deleteArtifacts(destinationPath) }
    }

    @Test
    fun `cancelAutomatic cancels active automatic downloads without touching manual ones`() = runTest {
        val autoWorkId = UUID.fromString("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee")
        val manualWorkId = UUID.fromString("bbbbbbbb-cccc-dddd-eeee-ffffffffffff")
        val autoPath = File("downloads/auto.zip").absolutePath
        val manualPath = File("downloads/manual.zip").absolutePath
        val automatic = entity(DownloadStatus.DOWNLOADING, automatic = true).copy(
            gameId = "auto",
            workId = autoWorkId.toString(),
            destinationPath = autoPath,
        )
        val manual = entity(DownloadStatus.QUEUED, automatic = false).copy(
            gameId = "manual",
            workId = manualWorkId.toString(),
            destinationPath = manualPath,
        )
        coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returns listOf(automatic, manual)
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.cancelAutomatic()

        coVerify(exactly = 1) {
            dao.cancelAutomatic(
                "auto",
                autoWorkId.toString(),
                DownloadStatus.ActiveNames,
                DownloadStatus.CANCELLED.name,
            )
        }
        coVerify(exactly = 1) { scheduler.cancel(autoWorkId) }
        verify(exactly = 1) { fileStore.deleteArtifacts(autoPath) }
        coVerify(exactly = 0) { dao.cancelAutomatic("manual", any(), any(), any()) }
        coVerify(exactly = 0) { dao.setStatus(any(), any(), any(), any()) }
        coVerify(exactly = 0) { scheduler.cancel(manualWorkId) }
        verify(exactly = 0) { fileStore.deleteArtifacts(manualPath) }
    }

    @Test
    fun `cancelAutomatic leaves a download that finished after it was read`() = runTest {
        val installing = entity(DownloadStatus.INSTALLING, automatic = true)
        coEvery { dao.getWithStatuses(DownloadStatus.ActiveNames) } returns listOf(installing)
        coEvery { dao.cancelAutomatic(any(), any(), any(), any()) } returns 0
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.cancelAutomatic()

        coVerify(exactly = 1) {
            dao.cancelAutomatic("demo", workId.toString(), DownloadStatus.ActiveNames, DownloadStatus.CANCELLED.name)
        }
        coVerify(exactly = 0) { dao.setStatus(any(), any(), any(), any()) }
        coVerify(exactly = 0) { scheduler.cancel(any()) }
        verify(exactly = 0) { fileStore.deleteArtifacts(any()) }
    }

    @Test
    fun `waits for worker cancellation before removing transfer artifacts`() = runTest {
        val workerStopped = CompletableDeferred<Unit>()
        coEvery { dao.get("demo") } returns entity(DownloadStatus.DOWNLOADING)
        coEvery { scheduler.cancel(workId) } coAnswers { workerStopped.await() }
        val sut = createSut(StandardTestDispatcher(testScheduler))

        val result = async { sut.cancel("demo") }
        yield()
        verify(exactly = 0) { fileStore.deleteArtifacts(any()) }

        workerStopped.complete(Unit)
        result.await() shouldBe DownloadCommandResult.ACCEPTED
        verify(exactly = 1) { fileStore.deleteArtifacts(destinationPath) }
    }

    @Test
    fun `maps persistent entities into observable presentation state`() = runTest {
        every { dao.observeAll() } returns flowOf(listOf(entity(DownloadStatus.DOWNLOADING, automatic = true)))
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.downloads.test {
            val item = awaitItem().single()
            item.gameId shouldBe "demo"
            item.status shouldBe DownloadStatus.DOWNLOADING
            item.automatic shouldBe true
            awaitComplete()
        }
    }

    @Test
    fun `reports an empty list when Room cannot read downloads`() = runTest {
        val failure = IllegalStateException("Cannot open database")
        every { dao.observeAll() } returns flow { throw failure }
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.downloads.test {
            awaitItem() shouldBe emptyList()
            awaitComplete()
        }
        verify { logger.error(any(), failure) }
    }

    @Test
    fun `propagates cancellation while observing downloads`() = runTest {
        val cancellation = CancellationException("Cancelled query")
        every { dao.observeAll() } returns flow { throw cancellation }
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.downloads.test {
            awaitError() shouldBe cancellation
        }
        verify(exactly = 0) { logger.error(any(), any()) }
    }

    @Test
    fun `purges stale files and inactive rows whose artifacts are gone`() = runTest {
        val failed = entity(DownloadStatus.FAILED)
        val completed = entity(
            DownloadStatus.COMPLETED,
        ).copy(gameId = "kept", destinationPath = keptDestinationPath)
        every { fileStore.purgeStale(setOf("demo", "kept"), any(), emptySet(), emptySet()) } returns 2
        every { fileStore.hasArtifacts(destinationPath) } returns false
        every { fileStore.hasArtifacts(keptDestinationPath) } returns true
        coEvery { dao.getWithStatuses(DownloadStatus.PurgeableNames) } returns listOf(failed, completed)
        coEvery { dao.deleteByGameIds(listOf("demo")) } returns 1
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.purgeStale(setOf("demo", "kept")) shouldBe 3

        coVerify(exactly = 1) { dao.deleteByGameIds(listOf("demo")) }
        verify(exactly = 1) { fileStore.hasArtifacts(keptDestinationPath) }
    }

    @Test
    fun `protects ongoing transfers while letting failed installations follow archive expiry`() = runTest {
        val paused = entity(DownloadStatus.PAUSED).copy(
            gameId = "orphan-paused",
            destinationPath = File("downloads/orphan-paused.zip").absolutePath,
        )
        val queued = entity(DownloadStatus.QUEUED).copy(
            gameId = "orphan-queued",
            destinationPath = File("downloads/orphan-queued.zip").absolutePath,
        )
        val failedInstall = entity(DownloadStatus.INSTALLATION_FAILED).copy(
            gameId = "orphan-install-failed",
            destinationPath = File("downloads/orphan-install-failed.zip").absolutePath,
        )
        val completed = entity(DownloadStatus.COMPLETED).copy(
            gameId = "orphan-completed",
            destinationPath = File("downloads/orphan-completed.zip").absolutePath,
        )
        val protectedPaths = setOf(paused.destinationPath, queued.destinationPath)
        val retainedArchivePaths = setOf(failedInstall.destinationPath)
        coEvery { dao.getWithStatuses(DownloadStatus.OngoingNames) } returns listOf(paused, queued, failedInstall)
        coEvery { dao.getWithStatuses(DownloadStatus.PurgeableNames) } returns listOf(completed)
        every { fileStore.purgeStale(setOf("catalogue-game"), any(), protectedPaths, retainedArchivePaths) } returns 0
        coEvery { dao.deleteByGameIds(listOf("orphan-completed")) } returns 1
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.purgeStale(setOf("catalogue-game")) shouldBe 1

        verify(exactly = 1) {
            fileStore.purgeStale(setOf("catalogue-game"), any(), protectedPaths, retainedArchivePaths)
        }
        coVerify(exactly = 1) { dao.deleteByGameIds(listOf("orphan-completed")) }
    }

    @Test
    fun `does not purge when the catalogue is empty`() = runTest {
        val sut = createSut(StandardTestDispatcher(testScheduler))

        sut.purgeStale(emptySet()) shouldBe 0

        verify(exactly = 0) { fileStore.purgeStale(any(), any(), any(), any()) }
        coVerify(exactly = 0) { dao.getWithStatuses(any()) }
    }

    private fun createSut(dispatcher: CoroutineDispatcher) = DefaultDownloadManager(
        dao = dao,
        scheduler = scheduler,
        fileStore = fileStore,
        downloadOptions = DownloadOptions("https://cdn.test/games"),
        dispatchers = TestDispatcherProvider(dispatcher),
        clock = Clock.fixed(Instant.parse("2026-09-22T12:00:00Z"), ZoneOffset.UTC),
        logger = logger,
    )

    private fun request(requiresUnmeteredNetwork: Boolean = false) = DownloadRequest(
        displayName = "Demo",
        args = GameDownloadArgs("demo", "1.0", "/demo/1.zip"),
        expectedSha256 = "a".repeat(64),
        requiresUnmeteredNetwork = requiresUnmeteredNetwork,
    )

    private fun entity(status: DownloadStatus, automatic: Boolean = false) = DownloadEntity(
        gameId = "demo",
        displayName = "Demo",
        version = "1.0",
        key = null,
        url = "https://cdn.test/games/demo/1.zip",
        expectedSha256 = "a".repeat(64),
        variant = null,
        destinationPath = destinationPath,
        workId = workId.toString(),
        status = status.name,
        percent = 25.0,
        bytesPerSecond = 100.0,
        downloadedBytes = 25,
        totalBytes = 100,
        errorMessage = null,
        createdAtEpochMillis = 1,
        automatic = automatic,
    )
}
