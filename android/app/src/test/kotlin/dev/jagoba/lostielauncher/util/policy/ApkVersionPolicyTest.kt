package dev.jagoba.lostielauncher.util.policy

import io.kotest.matchers.shouldBe
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.CsvSource

@DisplayName("ApkVersionPolicy")
class ApkVersionPolicyTest {
    @ParameterizedTest(name = "{0} -> {1}")
    @CsvSource(
        "0.4.0, true",
        "0.4.0-beta8, false",
        "v0.4.1, true",
        "1.0, true",
        "0.3.5, false",
        "0.3.9-beta1, false",
        "not-a-version, false",
        "'', false",
    )
    fun `supports the minimum version and later, ranking pre-releases below stable`(
        version: String,
        supported: Boolean,
    ) {
        ApkVersionPolicy.isSupported(version, MINIMUM) shouldBe supported
    }

    @ParameterizedTest(name = "{0} against 0.4.0-beta8 -> {1}")
    @CsvSource(
        "0.4.0-beta7, false",
        "0.4.0-beta8, true",
        "0.4.0-beta10, true",
        "0.4.0, true",
    )
    fun `supports a pre-release minimum and later versions`(version: String, supported: Boolean) {
        ApkVersionPolicy.isSupported(version, "0.4.0-beta8") shouldBe supported
    }

    @Test
    fun `an unparseable minimum supports nothing`() {
        ApkVersionPolicy.isSupported("9.9.9", "latest") shouldBe false
    }

    @ParameterizedTest(name = "release {0}, installed {1} -> {2}")
    @CsvSource(
        "0.4.2, , true",
        "0.4.2, 0.3.5, true",
        "0.4.2, 0.4.0, true",
        "0.4.0, 0.4.0-beta8, true",
        "0.4.0-beta8, , false",
        "0.4.2, 0.4.2, false",
        "0.4.0, 0.4.2, false",
        "0.3.9, , false",
    )
    fun `offers a release at the minimum or later that is newer than the installed one`(
        release: String,
        installed: String?,
        offered: Boolean,
    ) {
        ApkVersionPolicy.isOffered(release, installed, MINIMUM) shouldBe offered
    }

    @ParameterizedTest(name = "release {0}, installed {1} -> {2}")
    @CsvSource(
        "0.0.1, , true",
        "1.2.0, 1.1.9, true",
        "1.2.0, 1.2.0-beta1, true",
        "1.2.0-beta1, 1.2.0, false",
        "1.2.0, 1.2.0, false",
        "1.1.0, 1.2.0, false",
        "not-a-version, 1.2.0, false",
    )
    fun `without a minimum, offers any release newer than the installed one`(
        release: String,
        installed: String?,
        offered: Boolean,
    ) {
        ApkVersionPolicy.isOffered(release, installed, null) shouldBe offered
    }

    @ParameterizedTest(name = "release {0}, installed {1}, minimum {2} -> {3}")
    @CsvSource(
        "1.2.0, 1.0.0, , OPTIONAL",
        "1.2.0, 1.0.0, 1.1.0, REQUIRED",
        "1.2.0, 1.0.0, 1.2.0, REQUIRED",
        "1.2.0, 1.1.0-beta1, 1.1.0, REQUIRED",
        "1.2.0, 1.1.0, 1.1.0, OPTIONAL",
        "1.2.0, 1.1.5, v1.1.0, OPTIONAL",
        "1.2.0, 1.0.0, 1.3.0, INVALID_MINIMUM",
        "1.2.0, 1.0.0, latest, INVALID_MINIMUM",
        "1.2.0, 1.0.0, '', INVALID_MINIMUM",
        "1.2.0, , 1.1.0, OPTIONAL",
        "1.2.0, unknown, 1.1.0, OPTIONAL",
        "1.2.0, , 1.3.0, INVALID_MINIMUM",
    )
    fun `requires the update only below a minimum that the offered release satisfies`(
        release: String,
        installed: String?,
        minimum: String?,
        expected: String,
    ) {
        ApkVersionPolicy.requirement(release, installed, minimum) shouldBe ApkUpdateRequirement.valueOf(expected)
    }

    private companion object {
        const val MINIMUM = "0.4.0"
    }
}
