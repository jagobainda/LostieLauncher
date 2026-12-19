package dev.jagoba.lostielauncher.service.game

import dev.jagoba.lostielauncher.core.coroutines.TestDispatcherProvider
import dev.jagoba.lostielauncher.model.InstalledGameManifest
import dev.jagoba.lostielauncher.model.InstalledGameManifestOptions
import dev.jagoba.lostielauncher.util.log.Logger
import io.kotest.assertions.throwables.shouldThrow
import io.kotest.matchers.collections.shouldBeEmpty
import io.kotest.matchers.shouldBe
import io.mockk.mockk
import io.mockk.verify
import java.io.File
import java.io.IOException
import java.nio.file.Path
import java.util.UUID
import kotlinx.coroutines.test.StandardTestDispatcher
import kotlinx.coroutines.test.TestScope
import kotlinx.coroutines.test.runTest
import kotlinx.serialization.json.Json
import kotlinx.serialization.json.buildJsonObject
import kotlinx.serialization.json.put
import org.junit.jupiter.api.DisplayName
import org.junit.jupiter.api.Test
import org.junit.jupiter.api.io.TempDir
import org.junit.jupiter.params.ParameterizedTest
import org.junit.jupiter.params.provider.ValueSource

@DisplayName("FileInstalledGameManifestStore")
class FileInstalledGameManifestStoreTest {
    @TempDir
    lateinit var directory: Path

    private val logger = mockk<Logger>(relaxed = true)
    private val manifestsDir get() = directory.resolve("manifests").toFile()
    private val gameId = UUID.fromString("11111111-2222-3333-4444-555555555555")

    @Test
    fun `writes only the game metadata and reads it back`() = runTest {
        val sut = createSut()
        val manifest = manifest("demo").copy(variant = "special")

        sut.write(manifest)

        sut.readAll() shouldBe listOf(manifest)
        Json.parseToJsonElement(File(manifestsDir, "demo.json").readText()) shouldBe buildJsonObject {
            put("gameId", "demo")
            put("id", gameId.toString())
            put("name", "Demo")
            put("version", "v1.0.0")
            put("variant", "special")
        }
    }

    @ParameterizedTest
    @ValueSource(
        strings = [
            "{}",
            """{"Game.exe":{"size":1,"sha256":"aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa","lastModifiedMillis":1700000000000}}""",
            """{"../escape.txt":{"size":-1,"sha256":"short"}}""",
            """{"Game.exe":null}""",
            """[1,"broken"]""",
            """"broken"""",
            "null",
        ],
    )
    fun `ignores the files field of an older manifest whatever it contains and does not rewrite it`(files: String) =
        runTest {
            val content = """{"gameId":"demo","id":"$gameId","name":"Demo","version":"v1.0.0","files":$files}"""
            manifestsDir.mkdirs()
            File(manifestsDir, "demo.json").writeText(content)

            createSut().readAll() shouldBe listOf(manifest("demo"))

            File(manifestsDir, "demo.json").readText() shouldBe content
        }

    @Test
    fun `returns no manifests when its directory does not exist`() = runTest {
        createSut().readAll().shouldBeEmpty()
    }

    @Test
    fun `removes an existing manifest file`() = runTest {
        val sut = createSut()
        sut.write(manifest("demo"))

        sut.remove("demo")

        sut.readAll().shouldBeEmpty()
        File(manifestsDir, "demo.json").exists() shouldBe false
    }

    @Test
    fun `reads all valid manifests and skips corrupted or temporary files`() = runTest {
        val sut = createSut()
        val alpha = manifest("alpha")
        val beta = manifest("beta")
        sut.write(beta)
        sut.write(alpha)
        File(manifestsDir, "broken.json").writeText("{not json")
        File(manifestsDir, "alpha.json.tmp").writeText("partial")

        sut.readAll() shouldBe listOf(alpha, beta)
    }

    @ParameterizedTest
    @ValueSource(
        strings = [
            "not json",
            """{"gameId":"other","id":"11111111-2222-3333-4444-555555555555","name":"Demo","version":"v1"}""",
            """{"gameId":"demo","id":"not-a-uuid","name":"Demo","version":"v1"}""",
            """{"gameId":"demo","id":"11111111-2222-3333-4444-555555555555","name":" ","version":"v1"}""",
            """{"gameId":"demo","id":"11111111-2222-3333-4444-555555555555","name":"Demo"}""",
        ],
    )
    fun `ignores a manifest that is malformed or has invalid metadata`(content: String) = runTest {
        manifestsDir.mkdirs()
        File(manifestsDir, "demo.json").writeText(content)

        createSut().readAll().shouldBeEmpty()

        verify(exactly = 1) { logger.error(match { "internal game manifest 'demo.json'" in it }, any()) }
    }

    @Test
    fun `refuses to write a manifest with an escaping game id`() = runTest {
        val sut = createSut()

        shouldThrow<IOException> { sut.write(manifest("../escape")) }
    }

    private fun TestScope.createSut() = FileInstalledGameManifestStore(
        options = InstalledGameManifestOptions(manifestsDir),
        json = Json { ignoreUnknownKeys = true },
        logger = logger,
        dispatchers = TestDispatcherProvider(StandardTestDispatcher(testScheduler)),
    )

    private fun manifest(gameId: String) = InstalledGameManifest(
        gameId = gameId,
        id = this.gameId,
        name = gameId.replaceFirstChar(Char::uppercaseChar),
        version = "v1.0.0",
        variant = null,
    )
}
