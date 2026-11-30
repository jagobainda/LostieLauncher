package dev.jagoba.lostielauncher.ui.viewmodel

import androidx.lifecycle.SavedStateHandle
import androidx.lifecycle.ViewModel
import androidx.lifecycle.viewModelScope
import dagger.hilt.android.lifecycle.HiltViewModel
import dev.jagoba.lostielauncher.model.GameInfo
import dev.jagoba.lostielauncher.model.GameLaunchFeedbackOptions
import dev.jagoba.lostielauncher.model.GameLaunchResult
import dev.jagoba.lostielauncher.model.GameLocationReference
import dev.jagoba.lostielauncher.model.GameRunningSignal
import dev.jagoba.lostielauncher.model.GameTarget
import dev.jagoba.lostielauncher.model.GameUninstallOutcome
import dev.jagoba.lostielauncher.model.InstalledGamesState
import dev.jagoba.lostielauncher.model.LauncherSection
import dev.jagoba.lostielauncher.model.LocalGame
import dev.jagoba.lostielauncher.model.MissingGameId
import dev.jagoba.lostielauncher.model.OpenGameLocationResult
import dev.jagoba.lostielauncher.service.download.DownloadManager
import dev.jagoba.lostielauncher.service.game.GameInstallationService
import dev.jagoba.lostielauncher.service.game.GameLaunchService
import dev.jagoba.lostielauncher.service.game.GameLocationService
import dev.jagoba.lostielauncher.service.presentation.LauncherDataCoordinator
import dev.jagoba.lostielauncher.service.presentation.LibraryNavigationAction
import dev.jagoba.lostielauncher.service.presentation.NavigationStore
import dev.jagoba.lostielauncher.util.log.Logger
import dev.jagoba.lostielauncher.util.policy.GameIdentityMatcher
import dev.jagoba.lostielauncher.util.version.VersionUtils
import java.util.UUID
import javax.inject.Inject
import kotlinx.coroutines.delay
import kotlinx.coroutines.flow.MutableStateFlow
import kotlinx.coroutines.flow.StateFlow
import kotlinx.coroutines.flow.asStateFlow
import kotlinx.coroutines.flow.combine
import kotlinx.coroutines.flow.distinctUntilChanged
import kotlinx.coroutines.flow.map
import kotlinx.coroutines.flow.update
import kotlinx.coroutines.launch

data class InstalledGameUiState(
    val game: LocalGame,
    val remote: GameInfo?,
    val hasUpdate: Boolean,
    val isUpdating: Boolean,
    val isUninstalling: Boolean,
    val isLaunching: Boolean = false,
) {
    val canPlay: Boolean
        get() = !isUpdating && !isUninstalling && !isLaunching && (!hasUpdate || !game.type.isNullOrEmpty())
    val canUpdate: Boolean get() = !isUpdating && !isUninstalling && hasUpdate
    val canSwitchSpecialVersion: Boolean get() = !isUpdating && !isUninstalling && remote != null
    val canUninstall: Boolean get() = !isUninstalling
}

enum class GamesNotice {
    NOT_SUPPORTED_YET,
    GAME_NOT_FOUND,
    INTEGRITY_MISMATCH,
    LAUNCH_FAILED,
    GAME_RUNNING,
    POSSIBLY_RUNNING,
    FILES_NOT_FOUND,
    FILES_LEFT_BEHIND,
    NOTHING_DELETED,
    LOCATION_NO_HANDLER,
}

data class GamesUiState(
    val isLoading: Boolean = true,
    val installedStateKnown: Boolean = false,
    val games: List<InstalledGameUiState> = emptyList(),
    val pendingUninstall: GameTarget? = null,
    val blockingLocation: GameLocationReference? = null,
    val reinstallGameId: String? = null,
    val notice: GamesNotice? = null,
    val noticeGameName: String? = null,
) {
    val isEmpty: Boolean get() = !isLoading && installedStateKnown && games.isEmpty()
    val isListVisible: Boolean get() = !isLoading && games.isNotEmpty()
    val isInstalledStateUnsupported: Boolean get() = !isLoading && !installedStateKnown
}

private data class GamesProjection(
    val isLoading: Boolean,
    val installedStateKnown: Boolean,
    val games: List<InstalledGameUiState>,
)

@HiltViewModel
class GamesViewModel @Inject constructor(
    private val installation: GameInstallationService,
    private val launch: GameLaunchService,
    private val locations: GameLocationService,
    private val coordinator: LauncherDataCoordinator,
    private val navigation: NavigationStore,
    private val downloads: DownloadManager,
    private val launchFeedback: GameLaunchFeedbackOptions,
    private val logger: Logger,
    private val savedState: SavedStateHandle,
) : ViewModel() {
    private val mutableState = MutableStateFlow(restoreUiState(savedState))
    private val uninstalling = MutableStateFlow<Set<String>>(emptySet())
    private val launching = mutableSetOf<String>()
    private val slowLaunches = MutableStateFlow<Set<String>>(emptySet())
    val state: StateFlow<GamesUiState> = mutableState.asStateFlow()

    init {
        viewModelScope.launch {
            combine(
                installation.installedGames,
                coordinator.catalogue,
                downloads.downloads
                    .map { rows -> rows.filter { it.status.isActive }.mapTo(mutableSetOf()) { it.gameId } }
                    .distinctUntilChanged(),
                uninstalling,
                slowLaunches,
            ) { installed, catalogue, activeGameIds, uninstallingNames, launchingNames ->
                val known = installed as? InstalledGamesState.Available
                val games = known?.games.orEmpty().map { local ->
                    toUiState(local, catalogue.games, activeGameIds, uninstallingNames, launchingNames)
                }
                GamesProjection(catalogue.isLoading, known != null, games)
            }.collect { projection ->
                mutableState.value = mutableState.value.copy(
                    isLoading = projection.isLoading,
                    installedStateKnown = projection.installedStateKnown,
                    games = projection.games,
                )
                if (!projection.isLoading && projection.installedStateKnown) {
                    logger.debug("Installed games loaded: ${projection.games.size} games.")
                }
            }
        }
    }

    fun navigateToLibrary() {
        navigation.navigate(LauncherSection.LIBRARY)
    }

    fun update(gameName: String) {
        val row = find(gameName) ?: return
        if (!row.canUpdate) return
        val gameId = row.remote?.gameId ?: return
        logger.debug("Starting update: $gameName.")
        navigation.navigate(LauncherSection.LIBRARY, gameId, LibraryNavigationAction.UPDATE)
    }

    fun switchToSpecialVersion(gameName: String) {
        val row = find(gameName) ?: return
        if (!row.canSwitchSpecialVersion) return
        val gameId = row.remote?.gameId ?: return
        logger.debug("Switching to special version: $gameName.")
        navigation.navigate(LauncherSection.LIBRARY, gameId, LibraryNavigationAction.SPECIAL_VERSION)
    }

    fun play(gameName: String) {
        val row = find(gameName) ?: return
        val name = row.game.name
        if (!row.canPlay || !launching.add(name)) return
        logger.debug("Launching game: $gameName.")
        val status = viewModelScope.launch {
            delay(launchFeedback.statusDelay)
            slowLaunches.update { it + name }
        }
        viewModelScope.launch {
            try {
                when (launch.launch(target(row.game))) {
                    GameLaunchResult.Launched -> updatePrompt {
                        it.copy(notice = null, noticeGameName = null, reinstallGameId = null)
                    }

                    GameLaunchResult.GameNotFound -> updatePrompt {
                        it.copy(notice = GamesNotice.GAME_NOT_FOUND, noticeGameName = null, reinstallGameId = null)
                    }

                    GameLaunchResult.IntegrityMismatch -> updatePrompt {
                        it.copy(
                            notice = GamesNotice.INTEGRITY_MISMATCH,
                            noticeGameName = row.game.name,
                            reinstallGameId = row.remote?.gameId,
                        )
                    }

                    GameLaunchResult.LaunchFailed -> updatePrompt {
                        it.copy(notice = GamesNotice.LAUNCH_FAILED, noticeGameName = null, reinstallGameId = null)
                    }

                    GameLaunchResult.NotSupportedYet -> updatePrompt {
                        it.copy(notice = GamesNotice.NOT_SUPPORTED_YET, noticeGameName = null, reinstallGameId = null)
                    }
                }
            } finally {
                status.cancel()
                slowLaunches.update { it - name }
                launching.remove(name)
            }
        }
    }

    fun confirmReinstall() {
        val gameId = mutableState.value.reinstallGameId ?: return
        dismissPrompt()
        logger.debug("Reinstalling game after integrity mismatch: $gameId.")
        navigation.navigate(LauncherSection.LIBRARY, gameId, LibraryNavigationAction.REINSTALL)
    }

    fun requestUninstall(gameName: String) {
        val row = find(gameName) ?: return
        if (!row.canUninstall) return
        viewModelScope.launch {
            val game = target(row.game)
            when (launch.runningSignal(game)) {
                GameRunningSignal.TRACKED_SESSION -> {
                    logger.info("Uninstall refused, the launcher is still tracking a live process for: ${game.name}.")
                    updatePrompt { it.copy(notice = GamesNotice.GAME_RUNNING, noticeGameName = game.name) }
                }

                GameRunningSignal.POSSIBLY_RUNNING -> {
                    logger.info("${game.name} may still be running; warning the user instead of refusing.")
                    updatePrompt { it.copy(pendingUninstall = game, notice = GamesNotice.POSSIBLY_RUNNING) }
                }

                GameRunningSignal.NOT_RUNNING, GameRunningSignal.NOT_SUPPORTED_YET ->
                    updatePrompt { it.copy(pendingUninstall = game) }
            }
        }
    }

    fun confirmUninstall() {
        val game = mutableState.value.pendingUninstall ?: return
        updatePrompt { it.copy(pendingUninstall = null, notice = null) }
        logger.info("Uninstalling game: ${game.name}.")
        viewModelScope.launch {
            uninstalling.value += game.name
            try {
                val result = installation.uninstall(game)
                if (result.outcome == GameUninstallOutcome.COMPLETED) logger.info("Game uninstalled: ${game.name}.")
                coordinator.purgeStaleDownloads()
                val notice = when (result.outcome) {
                    GameUninstallOutcome.COMPLETED -> null
                    GameUninstallOutcome.FILES_NOT_FOUND -> GamesNotice.FILES_NOT_FOUND
                    GameUninstallOutcome.FILES_LEFT_BEHIND -> GamesNotice.FILES_LEFT_BEHIND
                    GameUninstallOutcome.NOTHING_DELETED -> GamesNotice.NOTHING_DELETED
                    GameUninstallOutcome.GAME_RUNNING -> GamesNotice.GAME_RUNNING
                    GameUninstallOutcome.NOT_SUPPORTED_YET -> GamesNotice.NOT_SUPPORTED_YET
                }
                updatePrompt {
                    it.copy(
                        notice = notice,
                        noticeGameName = game.name,
                        blockingLocation = result.blockingLocation,
                    )
                }
            } finally {
                uninstalling.value -= game.name
            }
        }
    }

    fun openBlockingLocation() {
        val location = mutableState.value.blockingLocation ?: return
        viewModelScope.launch { reportOpen(locations.openBlockingLocation(location)) }
    }

    fun dismissPrompt() {
        mutableState.value.pendingUninstall?.let { logger.debug("Uninstall cancelled by user: ${it.name}.") }
        updatePrompt {
            it.copy(
                pendingUninstall = null,
                reinstallGameId = null,
                notice = null,
                noticeGameName = null,
            )
        }
    }

    private fun reportOpen(result: OpenGameLocationResult) {
        val notice = when (result) {
            OpenGameLocationResult.Opened, OpenGameLocationResult.NotFound -> null
            OpenGameLocationResult.NoHandler -> GamesNotice.LOCATION_NO_HANDLER
            OpenGameLocationResult.NotSupportedYet -> GamesNotice.NOT_SUPPORTED_YET
        }
        updatePrompt { it.copy(notice = notice) }
    }

    private fun updatePrompt(transform: (GamesUiState) -> GamesUiState) {
        val updated = transform(mutableState.value)
        mutableState.value = updated
        savedState[PENDING_UNINSTALL_ID_KEY] = updated.pendingUninstall?.id?.toString()
        savedState[PENDING_UNINSTALL_NAME_KEY] = updated.pendingUninstall?.name
        savedState[BLOCKING_LOCATION_TOKEN_KEY] = updated.blockingLocation?.token
        savedState[BLOCKING_LOCATION_DISPLAY_KEY] = updated.blockingLocation?.displayName
        savedState[REINSTALL_GAME_ID_KEY] = updated.reinstallGameId
        savedState[NOTICE_KEY] = updated.notice?.name
        savedState[NOTICE_GAME_NAME_KEY] = updated.noticeGameName
    }

    private fun toUiState(
        local: LocalGame,
        catalogue: List<GameInfo>,
        activeGameIds: Set<String>,
        uninstallingNames: Set<String>,
        launchingNames: Set<String>,
    ): InstalledGameUiState {
        val remote = GameIdentityMatcher.findRemote(local, catalogue)
        return InstalledGameUiState(
            game = local,
            remote = remote,
            hasUpdate = remote != null && VersionUtils.isNewerVersion(remote.version, local.version),
            isUpdating = remote != null && remote.gameId in activeGameIds,
            isUninstalling = local.name in uninstallingNames,
            isLaunching = local.name in launchingNames,
        )
    }

    private fun find(gameName: String): InstalledGameUiState? =
        state.value.games.firstOrNull { it.game.name.equals(gameName, ignoreCase = true) }

    private fun target(game: LocalGame): GameTarget = GameTarget(game.id.takeUnless { it == MissingGameId }, game.name)

    private companion object {
        const val PENDING_UNINSTALL_ID_KEY = "games.pendingUninstall.id"
        const val PENDING_UNINSTALL_NAME_KEY = "games.pendingUninstall.name"
        const val BLOCKING_LOCATION_TOKEN_KEY = "games.blockingLocation.token"
        const val BLOCKING_LOCATION_DISPLAY_KEY = "games.blockingLocation.displayName"
        const val REINSTALL_GAME_ID_KEY = "games.reinstallGameId"
        const val NOTICE_KEY = "games.notice"
        const val NOTICE_GAME_NAME_KEY = "games.noticeGameName"

        fun restoreUiState(savedState: SavedStateHandle): GamesUiState {
            val uninstallName = savedState.get<String>(PENDING_UNINSTALL_NAME_KEY)
            val uninstallId = savedState.get<String>(PENDING_UNINSTALL_ID_KEY)?.let {
                runCatching { UUID.fromString(it) }.getOrNull()
            }
            val locationToken = savedState.get<String>(BLOCKING_LOCATION_TOKEN_KEY)
            val noticeName = savedState.get<String>(NOTICE_KEY)
            return GamesUiState(
                pendingUninstall = uninstallName?.let { GameTarget(uninstallId, it) },
                blockingLocation = locationToken?.let {
                    GameLocationReference(it, savedState.get<String>(BLOCKING_LOCATION_DISPLAY_KEY))
                },
                reinstallGameId = savedState.get<String>(REINSTALL_GAME_ID_KEY),
                notice = GamesNotice.entries.firstOrNull { it.name == noticeName },
                noticeGameName = savedState.get<String>(NOTICE_GAME_NAME_KEY),
            )
        }
    }
}
