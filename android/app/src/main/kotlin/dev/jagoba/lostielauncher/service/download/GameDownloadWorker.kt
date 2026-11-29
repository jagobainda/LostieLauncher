package dev.jagoba.lostielauncher.service.download

import android.content.Context
import android.os.Build
import androidx.work.CoroutineWorker
import androidx.work.WorkerParameters
import dagger.hilt.android.EntryPointAccessors
import dev.jagoba.lostielauncher.content.Strings
import dev.jagoba.lostielauncher.content.stringsFor
import dev.jagoba.lostielauncher.model.DownloadStatus
import dev.jagoba.lostielauncher.model.GameInstallationResult
import kotlinx.coroutines.flow.first

internal class GameDownloadWorker(appContext: Context, parameters: WorkerParameters) :
    CoroutineWorker(appContext, parameters) {
    override suspend fun doWork(): Result {
        val gameId = inputData.getString(GAME_ID_INPUT) ?: return Result.failure()
        val dependencies = EntryPointAccessors.fromApplication(
            applicationContext,
            DownloadWorkerEntryPoint::class.java,
        )
        val runtime = AndroidDownloadWorkerRuntime(dependencies)
        return when (dependencies.runner().run(gameId, id.toString(), runtime)) {
            DownloadWorkerOutcome.SUCCESS -> Result.success()
            DownloadWorkerOutcome.FAILURE -> Result.failure()
        }
    }

    private inner class AndroidDownloadWorkerRuntime(private val dependencies: DownloadWorkerEntryPoint) :
        DownloadWorkerRuntime {
        private var strings: Strings? = null

        override fun canStartForeground(): Boolean =
            Build.VERSION.SDK_INT < Build.VERSION_CODES.S || dependencies.foregroundState().isInForeground

        override suspend fun setForeground(displayName: String, phase: DownloadNotificationPhase) {
            this@GameDownloadWorker.setForeground(
                dependencies.foregroundInfoFactory().create(displayName, phase, strings()),
            )
        }

        override suspend fun notifyProgress(displayName: String, phase: DownloadNotificationPhase) {
            dependencies.foregroundInfoFactory().notifyProgress(displayName, phase, strings())
        }

        override fun clearProgress(displayName: String) {
            dependencies.foregroundInfoFactory().clearProgress(displayName)
        }

        override suspend fun notifyResult(displayName: String, result: GameInstallationResult) {
            dependencies.foregroundInfoFactory().notifyResult(displayName, result, strings())
        }

        override suspend fun notifyTransferResult(displayName: String, status: DownloadStatus) {
            dependencies.foregroundInfoFactory().notifyTransferResult(displayName, status, strings())
        }

        override fun clearResult(displayName: String) {
            dependencies.foregroundInfoFactory().clearResult(displayName)
        }

        private suspend fun strings(): Strings = strings ?: stringsFor(
            dependencies.appearanceStore().appearance.first().language,
        ).also { strings = it }
    }

    companion object {
        const val GAME_ID_INPUT = "game_id"
    }
}
