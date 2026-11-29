package dev.jagoba.lostielauncher.util.policy

import dev.jagoba.lostielauncher.util.version.VersionUtils

internal enum class ApkUpdateRequirement { OPTIONAL, REQUIRED, INVALID_MINIMUM }

object ApkVersionPolicy {
    fun isSupported(version: String?, minimumVersion: String): Boolean {
        val actual = VersionUtils.parseVersion(version) ?: return false
        val minimum = VersionUtils.parseVersion(minimumVersion) ?: return false
        return actual >= minimum
    }

    fun isOffered(releaseVersion: String, installedVersion: String?, minimumVersion: String?): Boolean =
        (minimumVersion == null || isSupported(releaseVersion, minimumVersion)) &&
            (installedVersion == null || VersionUtils.isNewerVersion(releaseVersion, installedVersion))

    internal fun requirement(
        releaseVersion: String,
        installedVersion: String?,
        minimumVersion: String?,
    ): ApkUpdateRequirement = when {
        minimumVersion == null -> ApkUpdateRequirement.OPTIONAL
        !isSupported(releaseVersion, minimumVersion) -> ApkUpdateRequirement.INVALID_MINIMUM
        !VersionUtils.isValidVersion(installedVersion) -> ApkUpdateRequirement.OPTIONAL
        isSupported(installedVersion, minimumVersion) -> ApkUpdateRequirement.OPTIONAL
        else -> ApkUpdateRequirement.REQUIRED
    }
}
