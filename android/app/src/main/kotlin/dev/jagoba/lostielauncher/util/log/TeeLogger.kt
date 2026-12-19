package dev.jagoba.lostielauncher.util.log

internal class TeeLogger(private val first: Logger, private val second: Logger) : Logger {
    override fun debug(message: String) {
        val _ = runCatching { first.debug(message) }
        val _ = runCatching { second.debug(message) }
    }

    override fun info(message: String) {
        val _ = runCatching { first.info(message) }
        val _ = runCatching { second.info(message) }
    }

    override fun error(message: String, throwable: Throwable?) {
        val _ = runCatching { first.error(message, throwable) }
        val _ = runCatching { second.error(message, throwable) }
    }
}
