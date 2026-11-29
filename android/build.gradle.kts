buildscript {
    dependencies {
        constraints {
            classpath(libs.bouncycastle.bcprov) { because("GHSA-9pwp-9qqc-pr26, GHSA-qp49-qgx5-5m26") }
            classpath(libs.bouncycastle.bcpkix) { because("GHSA-wg6q-6289-32hp") }
            classpath(libs.bouncycastle.bcutil) { because("GHSA-9pwp-9qqc-pr26, GHSA-qp49-qgx5-5m26") }
            classpath(libs.guava) { because("GHSA-xxph-c9ww-hj94") }
            classpath(libs.jose4j) { because("GHSA-3677-xxcr-wjqv") }
            classpath(libs.jdom2) { because("GHSA-2363-cqg2-863c") }
            classpath(libs.commons.lang3) { because("GHSA-j288-q9x7-2f5v") }
            classpath(libs.httpclient) { because("GHSA-7r82-7xv7-xcpj") }
        }
    }
}

plugins {
    alias(libs.plugins.android.application) apply false
    alias(libs.plugins.kotlin.compose) apply false
    alias(libs.plugins.kotlin.serialization) apply false
    alias(libs.plugins.ksp) apply false
    alias(libs.plugins.hilt) apply false
    alias(libs.plugins.android.junit) apply false
    alias(libs.plugins.spotless)
}

val ktlintSettings = mapOf(
    "ktlint_code_style" to "intellij_idea",
    "max_line_length" to "120",
    "ktlint_function_naming_ignore_when_annotated_with" to "Composable",
)

spotless {
    kotlin {
        target("**/*.kt")
        targetExclude("**/build/**")
        ktlint(libs.versions.ktlint.get()).editorConfigOverride(ktlintSettings)
    }
    kotlinGradle {
        target("**/*.gradle.kts")
        targetExclude("**/build/**")
        ktlint(libs.versions.ktlint.get()).editorConfigOverride(ktlintSettings)
    }
}
