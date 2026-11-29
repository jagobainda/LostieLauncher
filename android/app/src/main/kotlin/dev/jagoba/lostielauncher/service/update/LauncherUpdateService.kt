package dev.jagoba.lostielauncher.service.update

import dev.jagoba.lostielauncher.model.ApkDownloadState
import dev.jagoba.lostielauncher.model.ApkTarget
import dev.jagoba.lostielauncher.model.LauncherUpdateOptions
import dev.jagoba.lostielauncher.service.apk.ApkReleaseInstallerFactory
import dev.jagoba.lostielauncher.util.log.Logger
import dev.jagoba.lostielauncher.util.policy.ApkUpdateRequirement
import dev.jagoba.lostielauncher.util.policy.ApkVersionPolicy
import javax.inject.Inject
import javax.inject.Singleton
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.sync.Mutex
import kotlinx.coroutines.sync.withLock

sealed interface LauncherUpdateCheckResult {
    data object UpToDate : LauncherUpdateCheckResult

    data class Available(val version: String) : LauncherUpdateCheckResult

    data object Failed : LauncherUpdateCheckResult
}

interface LauncherUpdateService {
    val offeredVersion: StateFlow<String?>
    val updateRequired: StateFlow<Boolean>
    val download: StateFlow<ApkDownloadState>

    suspend fun refresh()

    suspend fun check(): LauncherUpdateCheckResult

    suspend fun install()

    suspend fun onInstallPermissionResult()

    fun dismissPermissionRequest()

    fun decline()

    fun acknowledgeFailure()
}

@Singleton
internal class DefaultLauncherUpdateService @Inject constructor(
    installers: ApkReleaseInstallerFactory,
    private val options: LauncherUpdateOptions,
    private val logger: Logger,
) : LauncherUpdateService {
    private val installer = installers.create(
        ApkTarget(
            packageName = options.packageName,
            installerFile = options.installerFile,
            label = "Launcher",
            maxBytes = options.maxInstallerBytes,
            allowedFeedHosts = options.allowedHosts,
            allowedDownloadHosts = options.allowedHosts,
        ),
    )
    private val gate = Mutex()
    private val mutableOfferedVersion = MutableStateFlow<String?>(null)
    override val offeredVersion: StateFlow<String?> = mutableOfferedVersion.asStateFlow()
    private val mutableUpdateRequired = MutableStateFlow(false)
    override val updateRequired: StateFlow<Boolean> = mutableUpdateRequired.asStateFlow()
    override val download: StateFlow<ApkDownloadState> = installer.download

    @Volatile
    private var answered: String? = null

    @Volatile
    private var requirement = ApkUpdateRequirement.OPTIONAL

    private val currentOffered: String? get() = installer.offered?.versionName

    override suspend fun refresh() {
        val wasInstalling = installer.download.value == ApkDownloadState.Installing
        gate.withLock {
            val read = installer.release == null && read(force = false)
            val version = evaluate(settleInstalling = wasInstalling)
            if (read) logOutcome(version)
        }
    }

    override suspend fun check(): LauncherUpdateCheckResult = gate.withLock {
        if (!read(force = true)) return@withLock LauncherUpdateCheckResult.Failed
        answered = null
        installer.dismissCancelled()
        val version = evaluate(settleInstalling = true)
        logOutcome(version)
        if (version == null) LauncherUpdateCheckResult.UpToDate else LauncherUpdateCheckResult.Available(version)
    }

    override suspend fun install() {
        if (currentOffered == null) return
        installer.install()
    }

    override suspend fun onInstallPermissionResult() {
        if (currentOffered == null) return
        installer.onPermissionResult()
    }

    override fun dismissPermissionRequest() {
        installer.dismissPermissionRequest()
        if (!updateRequired.value) currentOffered?.let(::answer)
    }

    override fun decline() {
        if (updateRequired.value) return
        val version = currentOffered ?: return
        logger.info("Update to $version declined by user.")
        installer.dismissCancelled()
        answer(version)
    }

    override fun acknowledgeFailure() {
        val required = updateRequired.value
        installer.acknowledgeFailure()
        val version = currentOffered ?: return
        if (required) logger.info("Required update to $version failed; it will be offered again on the next start.")
        answer(version)
    }

    private suspend fun read(force: Boolean): Boolean {
        logger.info("Checking for updates...")
        return installer.loadRelease(options.feedUrl, force) != null
    }

    private suspend fun evaluate(settleInstalling: Boolean): String? {
        val installedVersion = installer.installedPackage()?.version
        val offered = installer.settle(installedVersion, null, settleInstalling = settleInstalling)
        requirement = offered?.let { ApkVersionPolicy.requirement(it.versionName, installedVersion, it.minimumVersion) }
            ?: ApkUpdateRequirement.OPTIONAL
        val version = offered?.versionName
        if (version == null) installer.deleteInstaller()
        publish()
        return version
    }

    private fun answer(version: String) {
        answered = version
        publish()
    }

    private fun publish() {
        val version = currentOffered?.takeIf { it != answered }
        mutableUpdateRequired.value = version != null && requirement == ApkUpdateRequirement.REQUIRED
        mutableOfferedVersion.value = version
    }

    private fun logOutcome(version: String?) {
        if (requirement == ApkUpdateRequirement.INVALID_MINIMUM) {
            logger.error(
                "Launcher release feed minimum version ${installer.offered?.minimumVersion} is invalid or newer " +
                    "than $version; the update is optional.",
            )
        }
        logger.info(if (version == null) "No updates available." else "Update available: $version.")
    }
}
