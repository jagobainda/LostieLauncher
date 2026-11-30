package dev.jagoba.lostielauncher.ui.component

import androidx.annotation.DrawableRes
import androidx.compose.animation.Crossfade
import androidx.compose.animation.core.Animatable
import androidx.compose.animation.core.Easing
import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.animation.core.tween
import androidx.compose.foundation.background
import androidx.compose.foundation.border
import androidx.compose.foundation.clickable
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.interaction.collectIsHoveredAsState
import androidx.compose.foundation.interaction.collectIsPressedAsState
import androidx.compose.foundation.layout.Arrangement
import androidx.compose.foundation.layout.Box
import androidx.compose.foundation.layout.Column
import androidx.compose.foundation.layout.ColumnScope
import androidx.compose.foundation.layout.FlowRow
import androidx.compose.foundation.layout.Row
import androidx.compose.foundation.layout.Spacer
import androidx.compose.foundation.layout.defaultMinSize
import androidx.compose.foundation.layout.fillMaxSize
import androidx.compose.foundation.layout.fillMaxWidth
import androidx.compose.foundation.layout.height
import androidx.compose.foundation.layout.padding
import androidx.compose.foundation.layout.size
import androidx.compose.foundation.layout.width
import androidx.compose.foundation.layout.widthIn
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material3.Icon
import androidx.compose.material3.LinearProgressIndicator
import androidx.compose.material3.Text
import androidx.compose.runtime.Composable
import androidx.compose.runtime.Immutable
import androidx.compose.runtime.LaunchedEffect
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.remember
import androidx.compose.runtime.setValue
import androidx.compose.ui.Alignment
import androidx.compose.ui.Modifier
import androidx.compose.ui.draw.clip
import androidx.compose.ui.graphics.FilterQuality
import androidx.compose.ui.graphics.graphicsLayer
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.semantics.Role
import androidx.compose.ui.semantics.contentDescription
import androidx.compose.ui.semantics.semantics
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.Dp
import coil3.compose.AsyncImage
import coil3.compose.AsyncImagePainter
import dev.jagoba.lostielauncher.R
import dev.jagoba.lostielauncher.content.Strings
import dev.jagoba.lostielauncher.model.LibraryCardStatus
import dev.jagoba.lostielauncher.ui.LocalStrings
import dev.jagoba.lostielauncher.ui.theme.FixedColors
import dev.jagoba.lostielauncher.ui.theme.LauncherBorders
import dev.jagoba.lostielauncher.ui.theme.LauncherMotion
import dev.jagoba.lostielauncher.ui.theme.LauncherOpacity
import dev.jagoba.lostielauncher.ui.theme.LauncherRadii
import dev.jagoba.lostielauncher.ui.theme.LauncherSizes
import dev.jagoba.lostielauncher.ui.theme.LauncherSpacing
import dev.jagoba.lostielauncher.ui.theme.LauncherType
import dev.jagoba.lostielauncher.ui.theme.LocalLauncherColors
import dev.jagoba.lostielauncher.ui.theme.accentButton
import dev.jagoba.lostielauncher.util.net.HttpsUrls
import kotlin.math.PI
import kotlin.math.cos
import kotlin.math.roundToInt
import kotlinx.coroutines.withTimeoutOrNull

@Immutable
data class LibraryGameCardState(
    val title: String,
    val logoUrl: String?,
    val size: String,
    val version: String,
    val status: LibraryCardStatus,
    val progress: Float = 0f,
    val extractionProgress: Float? = null,
    val remainingTime: String? = null,
    val speed: String? = null,
    val waitingForConnection: Boolean = false,
    val canStart: Boolean = true,
    val canPause: Boolean = true,
    val canCancel: Boolean = true,
    val canUpdate: Boolean = true,
    val waitingForWifi: Boolean = false,
)

@Immutable
data class InstalledGameCardState(
    val title: String,
    val logoUrl: String?,
    val installedVersion: String,
    val specialType: String?,
    val updateVersion: String?,
    val canPlay: Boolean = true,
    val canUpdate: Boolean = true,
    val canSwitchSpecialVersion: Boolean = true,
    val canUninstall: Boolean = true,
    val isUpdating: Boolean = false,
    val isUninstalling: Boolean = false,
    val isLaunching: Boolean = false,
)

private enum class CardButtonStyle { ACCENT, SUCCESS, SECONDARY }

internal val PROGRESS_STATUSES = setOf(
    LibraryCardStatus.DOWNLOADING,
    LibraryCardStatus.PAUSED,
    LibraryCardStatus.VERIFYING_INTEGRITY,
    LibraryCardStatus.EXTRACTING,
    LibraryCardStatus.INSTALLATION_PENDING,
)

private const val FULL_PROGRESS = 100f

internal val LibraryCardActionsReserve =
    LauncherSizes.CardButtonMinWidth + LauncherSpacing.Small + LauncherSizes.CardIconButtonSize

internal val InstalledCardActionsReserve =
    (LauncherSizes.CardButtonMinWidth + LauncherSizes.CardIconButtonSize) * 2 + LauncherSpacing.Small * 3

private val SineInOut = Easing { fraction -> -(cos(PI * fraction).toFloat() - 1f) / 2f }

@Composable
fun LibraryGameCard(
    state: LibraryGameCardState,
    onDownload: () -> Unit,
    onPause: () -> Unit,
    onCancel: () -> Unit,
    onUpdate: () -> Unit,
    modifier: Modifier = Modifier,
) {
    val strings = LocalStrings.current
    GameCardFrame(
        logoUrl = state.logoUrl,
        pulsing = state.status == LibraryCardStatus.DOWNLOADING,
        takeover = rememberLibraryCardTakeover(state.status),
        actionsReserve = LibraryCardActionsReserve,
        fillStackedActions = false,
        modifier = modifier,
        text = {
            GameTitle(state.title)
            FlowRow(
                modifier = Modifier.padding(top = LauncherSpacing.Small),
                horizontalArrangement = Arrangement.spacedBy(LauncherSpacing.ExtraLarge),
            ) {
                if (state.size.isNotEmpty()) MetaItem(R.drawable.ic_card_harddisk, state.size)
                MetaItem(R.drawable.ic_card_tag, state.version)
            }
        },
        status = {
            when (state.status) {
                in PROGRESS_STATUSES -> DownloadProgress(state)
                LibraryCardStatus.INSTALLATION_UNSUPPORTED -> StatusNotice(strings.statusNotSupportedYet)
                LibraryCardStatus.INSTALLATION_FAILED -> StatusNotice(strings.installationErrorTitle)
                else -> Unit
            }
        },
        actions = {
            when (state.status) {
                LibraryCardStatus.AVAILABLE -> CardButton(
                    style = CardButtonStyle.ACCENT,
                    icon = R.drawable.ic_card_download,
                    label = strings.btnDownload,
                    enabled = state.canStart,
                    onClick = onDownload,
                )

                LibraryCardStatus.DOWNLOADING -> TransferActionRow(
                    icon = R.drawable.ic_card_pause,
                    label = strings.btnPause,
                    enabled = state.canPause,
                    onClick = onPause,
                    canCancel = state.canCancel,
                    onCancel = onCancel,
                )

                LibraryCardStatus.PAUSED -> TransferActionRow(
                    icon = R.drawable.ic_card_play,
                    label = strings.btnResume,
                    enabled = state.canStart,
                    onClick = onDownload,
                    canCancel = state.canCancel,
                    onCancel = onCancel,
                )

                LibraryCardStatus.INSTALLATION_FAILED -> TransferActionRow(
                    icon = R.drawable.ic_card_update,
                    label = strings.btnRetry,
                    enabled = state.canStart,
                    onClick = onDownload,
                    canCancel = state.canCancel,
                    onCancel = onCancel,
                )

                LibraryCardStatus.INSTALLATION_PENDING -> CancelButton(state.canCancel, onCancel)

                LibraryCardStatus.DOWNLOADED, LibraryCardStatus.INSTALLATION_UNSUPPORTED -> CardButton(
                    style = CardButtonStyle.SECONDARY,
                    icon = R.drawable.ic_card_check,
                    label = strings.btnDownloaded,
                    enabled = false,
                    disabledAlpha = LauncherOpacity.CARD_STATUS_CHIP,
                    opaqueIcon = true,
                    onClick = {},
                )

                LibraryCardStatus.UPDATE_AVAILABLE -> CardButton(
                    style = CardButtonStyle.SUCCESS,
                    icon = R.drawable.ic_card_update,
                    label = strings.btnUpdate,
                    enabled = state.canUpdate,
                    onClick = onUpdate,
                )

                else -> Unit
            }
        },
    )
}

@Composable
fun InstalledGameCard(
    state: InstalledGameCardState,
    onPlay: () -> Unit,
    onUpdate: () -> Unit,
    onSwitchSpecialVersion: () -> Unit,
    onUninstall: () -> Unit,
    modifier: Modifier = Modifier,
) {
    val strings = LocalStrings.current
    val colors = LocalLauncherColors.current
    GameCardFrame(
        logoUrl = state.logoUrl,
        pulsing = false,
        takeover = CardTakeover.UNINSTALLING.takeIf { state.isUninstalling },
        actionsReserve = InstalledCardActionsReserve,
        fillStackedActions = true,
        modifier = modifier,
        text = {
            GameTitle(state.title)
            FlowRow(
                modifier = Modifier.padding(top = LauncherSpacing.Small),
                itemVerticalAlignment = Alignment.CenterVertically,
            ) {
                MetaItem(R.drawable.ic_card_tag, state.installedVersion)
                if (!state.specialType.isNullOrEmpty()) {
                    Text(
                        text = state.specialType,
                        color = colors.secondaryBg,
                        fontSize = LauncherType.BadgeSize,
                        fontWeight = LauncherType.Bold,
                        modifier = Modifier
                            .padding(start = LauncherSpacing.Medium)
                            .background(colors.primaryFg, RoundedCornerShape(LauncherRadii.Micro))
                            .padding(horizontal = LauncherSpacing.Small, vertical = LauncherSpacing.Hair),
                    )
                }
                if (state.updateVersion != null) {
                    Row(verticalAlignment = Alignment.CenterVertically) {
                        Icon(
                            painter = painterResource(R.drawable.ic_card_arrow_right),
                            contentDescription = null,
                            tint = colors.primaryFg,
                            modifier = Modifier
                                .padding(horizontal = LauncherSpacing.Medium)
                                .size(LauncherSizes.CardUpdateArrow),
                        )
                        Text(
                            text = state.updateVersion,
                            color = colors.primaryFg,
                            fontSize = LauncherType.CaptionSize,
                            fontWeight = LauncherType.SemiBold,
                        )
                    }
                }
            }
        },
        status = {
            when {
                state.isUpdating -> IndeterminateProgress()
                state.isLaunching -> LaunchProgress()
            }
        },
        actions = {
            CardActions(
                labelled = {
                    CardButton(
                        style = CardButtonStyle.ACCENT,
                        icon = R.drawable.ic_card_play,
                        label = strings.btnPlay,
                        enabled = state.canPlay,
                        minWidth = Dp.Unspecified,
                        onClick = onPlay,
                    )
                    if (state.updateVersion != null) {
                        CardButton(
                            style = CardButtonStyle.SUCCESS,
                            icon = R.drawable.ic_card_update,
                            label = strings.btnUpdate,
                            enabled = state.canUpdate,
                            minWidth = Dp.Unspecified,
                            onClick = onUpdate,
                        )
                    }
                },
                icons = {
                    GameIconButton(
                        R.drawable.ic_card_key,
                        strings.tooltipSwitchSpecialVersion,
                        state.canSwitchSpecialVersion,
                        onSwitchSpecialVersion,
                    )
                    GameIconButton(R.drawable.ic_card_trash, strings.tooltipUninstall, state.canUninstall, onUninstall)
                },
            )
        },
    )
}

@Composable
private fun GameCardFrame(
    logoUrl: String?,
    pulsing: Boolean,
    takeover: CardTakeover?,
    actionsReserve: Dp,
    fillStackedActions: Boolean,
    modifier: Modifier,
    text: @Composable ColumnScope.() -> Unit,
    status: @Composable () -> Unit,
    actions: @Composable () -> Unit,
) {
    val colors = LocalLauncherColors.current
    val shape = RoundedCornerShape(LauncherRadii.Medium)
    val pulse = remember { Animatable(0f) }
    LaunchedEffect(pulsing) {
        if (!pulsing) {
            pulse.snapTo(0f)
            return@LaunchedEffect
        }
        pulse.snapTo(LauncherMotion.PULSE_MIN_ALPHA)
        val half = tween<Float>(LauncherMotion.Pulse.inWholeMilliseconds.toInt(), easing = SineInOut)
        withTimeoutOrNull(LauncherMotion.PulseTotal) {
            while (true) {
                pulse.animateTo(LauncherMotion.PULSE_MAX_ALPHA, half)
                pulse.animateTo(LauncherMotion.PULSE_MIN_ALPHA, half)
            }
        }
        pulse.snapTo(0f)
    }
    val fade = tween<Float>(LauncherMotion.TakeoverFade.inWholeMilliseconds.toInt())
    val contentAlpha by animateFloatAsState(if (takeover == null) 1f else 0f, fade, label = "card-content")
    Box(modifier.widthIn(max = LauncherSizes.GameCardMaxWidth).fillMaxWidth().background(colors.secondaryBg, shape)) {
        GameCardColumns(
            logo = { GameLogo(logoUrl) },
            text = { Column(content = text) },
            status = status,
            actions = actions,
            actionsReserve = actionsReserve,
            fillStackedActions = fillStackedActions,
            modifier = Modifier
                .graphicsLayer { alpha = contentAlpha }
                .padding(LauncherSpacing.Card),
        )
        Crossfade(takeover, Modifier.matchParentSize(), fade, label = "card-takeover") {
            if (it != null) CardTakeoverGlyph(it, Modifier.fillMaxSize())
        }
        Box(
            Modifier
                .matchParentSize()
                .graphicsLayer { alpha = pulse.value }
                .border(LauncherBorders.Thick, colors.primaryFg, shape),
        )
    }
}

@Composable
internal fun GameLogo(
    url: String?,
    width: Dp = LauncherSizes.GameCardLogoWidth,
    height: Dp = LauncherSizes.GameCardLogoHeight,
    placeholderSize: Dp = LauncherSizes.GameCardLogoPlaceholder,
) {
    val colors = LocalLauncherColors.current
    val model = remember(url) { HttpsUrls.parseOrNull(url)?.toString() }
    var loaded by remember(model) { mutableStateOf(false) }
    Box(
        Modifier
            .size(width, height)
            .clip(RoundedCornerShape(LauncherRadii.Medium))
            .background(colors.tertiaryBg)
            .padding(LauncherSpacing.Snug),
        contentAlignment = Alignment.Center,
    ) {
        if (!loaded) {
            Icon(
                painter = painterResource(R.drawable.ic_card_pokeball),
                contentDescription = null,
                tint = colors.overlayMedium,
                modifier = Modifier.size(placeholderSize),
            )
        }
        if (model != null) {
            AsyncImage(
                model = model,
                contentDescription = null,
                contentScale = ContentScale.Fit,
                filterQuality = FilterQuality.High,
                onState = { loaded = it is AsyncImagePainter.State.Success },
                modifier = Modifier.fillMaxSize(),
            )
        }
    }
}

@Composable
internal fun GameTitle(title: String) {
    Text(
        text = title,
        color = LocalLauncherColors.current.secondaryFg,
        fontSize = LauncherType.HeadingSize,
        fontWeight = LauncherType.Bold,
        maxLines = 2,
        overflow = TextOverflow.Ellipsis,
    )
}

@Composable
private fun MetaItem(@DrawableRes icon: Int, text: String, modifier: Modifier = Modifier) {
    val color = LocalLauncherColors.current.secondaryFgDim
    Row(modifier, verticalAlignment = Alignment.CenterVertically) {
        Icon(
            painter = painterResource(icon),
            contentDescription = null,
            tint = color,
            modifier = Modifier.size(LauncherSizes.CardMetaIcon),
        )
        Spacer(Modifier.width(LauncherSpacing.ExtraSmall))
        Text(text, color = color, fontSize = LauncherType.CaptionSize)
    }
}

@Composable
private fun IndeterminateProgress() {
    val colors = LocalLauncherColors.current
    LinearProgressIndicator(
        modifier = Modifier.fillMaxWidth().height(LauncherSizes.ProgressBarHeight),
        color = colors.primaryFg,
        trackColor = colors.overlayLight,
    )
}

@Composable
private fun LaunchProgress() {
    Column {
        IndeterminateProgress()
        ProgressLabel(
            text = LocalStrings.current.statusVerifying,
            maxLines = 1,
            modifier = Modifier.padding(top = LauncherSpacing.Micro),
        )
    }
}

internal fun downloadProgressDetail(state: LibraryGameCardState, strings: Strings): String? = when {
    state.status != LibraryCardStatus.DOWNLOADING -> null
    state.waitingForWifi -> strings.statusWaitingForWifi
    state.waitingForConnection -> strings.statusWaitingForConnection
    else -> state.remainingTime?.takeIf { it.isNotEmpty() }
}

@Composable
private fun DownloadProgress(state: LibraryGameCardState) {
    val colors = LocalLauncherColors.current
    val strings = LocalStrings.current
    val extracting = state.status == LibraryCardStatus.EXTRACTING
    val indeterminate = state.status == LibraryCardStatus.VERIFYING_INTEGRITY ||
        state.status == LibraryCardStatus.INSTALLATION_PENDING ||
        (extracting && state.extractionProgress == null)
    val value = (if (extracting) state.extractionProgress ?: 0f else state.progress).coerceIn(0f, FULL_PROGRESS)
    val downloading = state.status == LibraryCardStatus.DOWNLOADING
    val barShape = RoundedCornerShape(LauncherRadii.Hair)
    val label = when (state.status) {
        LibraryCardStatus.EXTRACTING -> if (indeterminate) {
            strings.statusExtracting
        } else {
            "${strings.statusExtracting} ${value.roundToInt()}%"
        }

        LibraryCardStatus.VERIFYING_INTEGRITY -> strings.statusVerifying

        LibraryCardStatus.INSTALLATION_PENDING -> strings.statusInstallationPending

        else -> "${value.roundToInt()}%"
    }
    val detail = downloadProgressDetail(state, strings)
    Column {
        if (indeterminate) {
            IndeterminateProgress()
        } else {
            Box(
                Modifier
                    .fillMaxWidth()
                    .height(LauncherSizes.ProgressBarHeight)
                    .background(colors.overlayLight, barShape),
            ) {
                Box(
                    Modifier
                        .fillMaxWidth(value / FULL_PROGRESS)
                        .height(LauncherSizes.ProgressBarHeight)
                        .background(colors.primaryFg, barShape),
                )
            }
        }
        Row(Modifier.padding(top = LauncherSpacing.Micro)) {
            ProgressLabel(
                text = listOfNotNull(label, detail).joinToString(" · "),
                maxLines = 1,
                modifier = Modifier.weight(1f),
            )
            val speed = state.speed
            if (downloading && speed != null) {
                ProgressLabel(speed, maxLines = 1, modifier = Modifier.padding(start = LauncherSpacing.Small))
            }
        }
    }
}

@Composable
private fun ProgressLabel(text: String, modifier: Modifier = Modifier, maxLines: Int = Int.MAX_VALUE) {
    Text(
        text,
        color = LocalLauncherColors.current.secondaryFgDim,
        fontSize = LauncherType.LabelSize,
        maxLines = maxLines,
        overflow = TextOverflow.Ellipsis,
        modifier = modifier,
    )
}

@Composable
internal fun StatusNotice(text: String, modifier: Modifier = Modifier) {
    Row(modifier, verticalAlignment = Alignment.CenterVertically) {
        Icon(
            painter = painterResource(R.drawable.ic_card_not_supported),
            contentDescription = null,
            tint = FixedColors.Warning,
            modifier = Modifier.size(LauncherSizes.CardMetaIcon),
        )
        Spacer(Modifier.width(LauncherSpacing.ExtraSmall))
        ProgressLabel(text)
    }
}

@Composable
private fun TransferActionRow(
    @DrawableRes icon: Int,
    label: String,
    enabled: Boolean,
    onClick: () -> Unit,
    canCancel: Boolean,
    onCancel: () -> Unit,
) {
    Row {
        CardButton(
            style = CardButtonStyle.ACCENT,
            icon = icon,
            label = label,
            enabled = enabled,
            onClick = onClick,
        )
        Spacer(Modifier.width(LauncherSpacing.Small))
        CancelButton(canCancel, onCancel)
    }
}

@Composable
private fun CancelButton(enabled: Boolean, onClick: () -> Unit) {
    CardButton(
        style = CardButtonStyle.SECONDARY,
        icon = R.drawable.ic_card_close,
        tooltip = LocalStrings.current.btnCancel,
        enabled = enabled,
        onClick = onClick,
    )
}

@Composable
private fun GameIconButton(@DrawableRes icon: Int, tooltip: String, enabled: Boolean, onClick: () -> Unit) {
    CardButton(
        style = CardButtonStyle.SECONDARY,
        icon = icon,
        tooltip = tooltip,
        enabled = enabled,
        iconSize = LauncherSizes.CardIconButtonIcon,
        onClick = onClick,
    )
}

@Composable
private fun CardButton(
    style: CardButtonStyle,
    @DrawableRes icon: Int,
    onClick: () -> Unit,
    label: String? = null,
    tooltip: String? = null,
    enabled: Boolean = true,
    disabledAlpha: Float = LauncherOpacity.CARD_BUTTON_DISABLED,
    opaqueIcon: Boolean = false,
    iconSize: Dp = LauncherSizes.CardButtonIcon,
    minWidth: Dp = if (label != null) LauncherSizes.CardButtonMinWidth else LauncherSizes.CardIconButtonSize,
) {
    val colors = LocalLauncherColors.current
    val interactions = remember { MutableInteractionSource() }
    val pressed by interactions.collectIsPressedAsState()
    val hovered by interactions.collectIsHoveredAsState()
    val active = enabled && (pressed || hovered)
    val background = when (style) {
        CardButtonStyle.ACCENT -> colors.accentButton(enabled, pressed, hovered)

        CardButtonStyle.SUCCESS -> colors.success

        CardButtonStyle.SECONDARY -> when {
            enabled && pressed -> colors.overlayLight
            active -> colors.overlayMedium
            else -> colors.overlayMuted
        }
    }
    val alpha = when {
        !enabled -> disabledAlpha
        style == CardButtonStyle.SUCCESS && pressed -> LauncherOpacity.SUCCESS_PRESSED
        style == CardButtonStyle.SUCCESS && hovered -> LauncherOpacity.SUCCESS_HOVER
        else -> 1f
    }
    val layerAlpha = if (opaqueIcon) 1f else alpha
    val partAlpha = if (opaqueIcon) alpha else 1f
    val labelled = label != null
    val description = label ?: tooltip
    val fontWeight = if (style == CardButtonStyle.SECONDARY) LauncherType.Normal else LauncherType.SemiBold
    val button: @Composable () -> Unit = {
        Box(
            Modifier
                .graphicsLayer { this.alpha = layerAlpha }
                .height(LauncherSizes.CardButtonHeight)
                .defaultMinSize(minWidth = minWidth)
                .background(
                    background.copy(alpha = background.alpha * partAlpha),
                    RoundedCornerShape(LauncherRadii.Small),
                )
                .semantics { description?.let { contentDescription = it } }
                .clickable(
                    interactionSource = interactions,
                    indication = null,
                    enabled = enabled,
                    role = Role.Button,
                    onClick = onClick,
                )
                .then(if (labelled) Modifier.padding(horizontal = LauncherSpacing.MediumLarge) else Modifier),
            contentAlignment = Alignment.Center,
        ) {
            Row(verticalAlignment = Alignment.CenterVertically) {
                Icon(
                    painter = painterResource(icon),
                    contentDescription = null,
                    tint = colors.secondaryFg,
                    modifier = Modifier.size(iconSize),
                )
                if (labelled) {
                    Spacer(Modifier.width(LauncherSpacing.Small))
                    Text(
                        text = label.orEmpty(),
                        color = colors.secondaryFg.copy(alpha = partAlpha),
                        fontSize = LauncherType.CaptionSize,
                        fontWeight = fontWeight,
                        maxLines = 1,
                    )
                }
            }
        }
    }
    if (tooltip != null) LauncherTooltip(text = tooltip, content = button) else button()
}
