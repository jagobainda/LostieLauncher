namespace LostieLauncher.Content;

public interface IStrings
{
    public string TitleHome { get; }
    public string TitleGames { get; }
    public string TitleLibrary { get; }
    public string TitleSettings { get; }
    public string TitleFaqs { get; }
    public string FaqsSearchPlaceholder { get; }
    public string FaqsNoResults { get; }
    public string BtnOk { get; }
    public string BtnYes { get; }
    public string BtnNo { get; }
    public string BtnRetry { get; }
    public string BtnDownload { get; }
    public string BtnDownloaded { get; }
    public string BtnPause { get; }
    public string BtnResume { get; }
    public string BtnUpdate { get; }
    public string BtnPlay { get; }
    public string TooltipOpenFolder { get; }
    public string TooltipOpenHelp { get; }
    public string TooltipUninstall { get; }
    public string TooltipRefresh { get; }
    public string TooltipMinimize { get; }
    public string TooltipClose { get; }
    public string TooltipClearFaqSearch { get; }
    public string TooltipOpenSavedGames { get; }
    public string FolderNotFoundTitle { get; }
    public string FolderNotFoundMessage { get; }
    public string UninstallConfirmTitle { get; }
    public string UninstallConfirmMessage { get; }
    public string UninstallNotFoundTitle { get; }
    public string UninstallNotFoundMessage { get; }
    public string UninstallErrorTitle { get; }
    public string UninstallErrorMessage { get; }
    public string UninstallErrorSeveralMessage { get; }
    public string UninstallRegistryErrorMessage { get; }
    public string UninstallBlockedTitle { get; }
    public string UninstallBlockedMessage { get; }
    public string UninstallGameRunningTitle { get; }
    public string UninstallGameRunningMessage { get; }
    public string UninstallMaybeRunningMessage { get; }
    public string UpdateGameRunningMessage { get; }
    public string UpdateMaybeRunningMessage { get; }
    public string SwitchSpecialVersionGameRunningMessage { get; }
    public string SwitchSpecialVersionMaybeRunningMessage { get; }
    public string UpdateAvailableTitle { get; }
    public string UpdateAvailableMessage { get; }
    public string UpdateRequiredMessage { get; }
    public string SettingsGeneral { get; }
    public string SettingsAppearance { get; }
    public string SettingsStartWithWindows { get; }
    public string SettingsStartMinimized { get; }
    public string SettingsAutoUpdate { get; }
    public string SettingsLanguage { get; }
    public string SettingsDownloadDir { get; }
    public string SettingsTheme { get; }
    public string BtnBrowse { get; }
    public string SettingsCheckForUpdates { get; }
    public string UpToDateTitle { get; }
    public string UpToDateMessage { get; }
    public string UpdateCheckBusyTitle { get; }
    public string UpdateCheckBusyMessage { get; }
    public string UpdateCheckFailedTitle { get; }
    public string UpdateCheckFailedMessage { get; }
    public string ChangeDownloadDirTitle { get; }
    public string ChangeDownloadDirMessage { get; }
    public string ChangeDownloadDirBusyMessage { get; }
    public string TrayOpen { get; }
    public string TrayExit { get; }
    public string ExitWarningTitle { get; }
    public string ExitWarningDownloadMessage { get; }
    public string ExitWarningGameMessage { get; }
    public string ExitWarningBothMessage { get; }
    public string LibraryNoContent { get; }
    public string GamesNoContent { get; }
    public string GamesGoToLibrary { get; }
    public string HomeNews { get; }
    public string HomeNotifications { get; }
    public string HomeNoContent { get; }
    public string DownloadDialogTitle { get; }
    public string DownloadDialogPath { get; }
    public string DownloadDialogGameSize { get; }
    public string DownloadDialogFreeSpace { get; }
    public string DownloadDialogViewPage { get; }
    public string DownloadDialogNoDescription { get; }
    public string DownloadDialogKey { get; }
    public string ShowKey { get; }
    public string HideKey { get; }
    public string DownloadKeyInvalidMessage { get; }
    public string DownloadErrorTitle { get; }
    public string DownloadErrorMessage { get; }
    public string InstallationErrorTitle { get; }
    public string InstallationErrorMessage { get; }
    public string DownloadPermissionDeniedTitle { get; }
    public string DownloadPermissionDeniedMessage { get; }
    public string BtnCancel { get; }
    public string CancelDownloadConfirmTitle { get; }
    public string CancelDownloadConfirmMessage { get; }
    public string StatusExtracting { get; }
    public string StatusVerifying { get; }
    public string StatusUninstalling { get; }
    public string GameExeNotFoundTitle { get; }
    public string GameExeNotFoundMessage { get; }
    public string HashMismatchTitle { get; }
    public string HashMismatchMessage { get; }
    public string WelcomeDialogTitle { get; }
    public string WelcomeDialogDescription { get; }
    public string WelcomeDialogContinue { get; }
    public string RepositoryUrl { get; }
    public string SpecialVersionDialogTitle { get; }
    public string SpecialVersionDialogDescription { get; }
    public string SpecialVersionDialogKeyLabel { get; }
    public string BtnConfirm { get; }
    public string DownloadKeyNotFoundTitle { get; }
    public string DownloadKeyNotFoundMessage { get; }
    public string DownloadKeyMismatchTitle { get; }
    public string DownloadKeyMismatchMessage { get; }
    public string TooltipSwitchSpecialVersion { get; }
    public string SpecialVersionBusyMessage { get; }
    public string ServerActionsUnavailableTitle { get; }
    public string ServerActionsUnavailableMessage { get; }
    public string OfflineModeLabel { get; }
    public string ServerMaintenanceNotificationTitle { get; }
    public string ServerMaintenanceNotificationMessage { get; }
    public string HomeContentUnavailable { get; }
    public string ContentOutOfDateLabel { get; }
    public string ContentOutOfDateMessage { get; }
    public string SettingsGamesStoredIn { get; }
    public string SettingsOneDriveWarning { get; }
    public string OneDriveWarningTitle { get; }
    public string OneDriveWarningMessage { get; }
    public string DownloadDirNotUsableTitle { get; }
    public string DownloadDirNotUsableMessage { get; }
    public string DownloadDirStepCreate { get; }
    public string DownloadDirStepWrite { get; }
    public string DownloadDirStepRename { get; }
}

public class Esp : IStrings
{
    public string TitleHome => "Inicio";
    public string TitleGames => "Mis Juegos";
    public string TitleLibrary => "Biblioteca";
    public string TitleSettings => "Ajustes";
    public string TitleFaqs => "Preguntas frecuentes";
    public string FaqsSearchPlaceholder => "Buscar en las preguntas y respuestas...";
    public string FaqsNoResults => "Sin resultados para tu búsqueda";
    public string BtnOk => "Aceptar";
    public string BtnYes => "Sí";
    public string BtnNo => "No";
    public string BtnRetry => "Reintentar";
    public string BtnDownload => "Descargar";
    public string BtnDownloaded => "Descargado";
    public string BtnPause => "Pausar";
    public string BtnResume => "Reanudar";
    public string BtnUpdate => "Actualizar";
    public string BtnPlay => "Jugar";
    public string TooltipOpenFolder => "Abrir carpeta del juego";
    public string TooltipOpenHelp => "Abrir carpeta de ayuda";
    public string TooltipUninstall => "Desinstalar juego";
    public string TooltipRefresh => "Actualizar";
    public string TooltipMinimize => "Minimizar";
    public string TooltipClose => "Cerrar";
    public string TooltipClearFaqSearch => "Borrar búsqueda";
    public string TooltipOpenSavedGames => "Abrir carpeta de partidas guardadas";
    public string FolderNotFoundTitle => "Carpeta no encontrada";
    public string FolderNotFoundMessage => "La carpeta del juego no se encontró. ¿Quieres reinstalar los archivos?";
    public string UninstallConfirmTitle => "Desinstalar juego";
    public string UninstallConfirmMessage => "¿Seguro que quieres desinstalar {0}? Las partidas guardadas y el registro de tiempo jugado no se perderán.";
    public string UninstallNotFoundTitle => "Archivos no encontrados";
    public string UninstallNotFoundMessage => "No se encontraron los archivos del juego, pero se ha limpiado el registro de la lista.";
    public string UninstallErrorTitle => "Error al desinstalar";
    public string UninstallErrorMessage => "No se pudieron borrar todos los archivos de {0}. El juego se ha quitado de tu lista, pero queda esto en el disco:\n\n{1}\n\n¿Quieres abrir su ubicación para borrarlo a mano?";
    public string UninstallErrorSeveralMessage => "No se pudieron borrar todos los archivos de {0}. El juego se ha quitado de tu lista, pero quedan {2} elementos en el disco, dentro de:\n\n{1}\n\n¿Quieres abrir esa ubicación para borrarlos a mano?";
    public string UninstallRegistryErrorMessage => "No se pudo actualizar el registro local para quitar {0} de tu lista. Comprueba los permisos de la carpeta de descargas e inténtalo de nuevo.";
    public string UninstallBlockedTitle => "No se pudo desinstalar";
    public string UninstallBlockedMessage => "No se ha podido borrar ningún archivo de {0}, así que sigue instalado y en tu lista. Algo lo está bloqueando:\n\n{1}\n\nCierra los programas que puedan estar usándolo e inténtalo de nuevo. ¿Quieres abrir su ubicación?";
    public string UninstallGameRunningTitle => "El juego está abierto";
    public string UninstallGameRunningMessage => "Cierra {0} antes de desinstalarlo.";
    public string UninstallMaybeRunningMessage => "Parece que {0} está en uso por otro programa (el propio juego, un antivirus o el explorador de archivos). Si lo desinstalas ahora es posible que queden archivos sin borrar. ¿Quieres continuar de todas formas?";
    public string UpdateGameRunningMessage => "Cierra {0} antes de actualizarlo.";
    public string UpdateMaybeRunningMessage => "Parece que {0} está en uso por otro programa (el propio juego, un antivirus o el explorador de archivos). Si lo actualizas ahora, la instalación podría fallar. ¿Quieres continuar de todas formas?";
    public string SwitchSpecialVersionGameRunningMessage => "Cierra {0} antes de cambiar a una versión especial.";
    public string SwitchSpecialVersionMaybeRunningMessage => "Parece que {0} está en uso por otro programa (el propio juego, un antivirus o el explorador de archivos). Si cambias de versión ahora, la instalación podría fallar. ¿Quieres continuar de todas formas?";
    public string UpdateAvailableTitle => "Actualización disponible";
    public string UpdateAvailableMessage => "Nueva versión {0} disponible. ¿Reiniciar para actualizar?";
    public string UpdateRequiredMessage => "La versión {0} es obligatoria para seguir usando el launcher. Se instalará y el launcher se reiniciará al aceptar.";
    public string SettingsGeneral => "General";
    public string SettingsAppearance => "Apariencia";
    public string SettingsStartWithWindows => "Iniciar con Windows";
    public string SettingsStartMinimized => "Iniciar minimizado";
    public string SettingsAutoUpdate => "Actualizaciones automáticas";
    public string SettingsLanguage => "Idioma";
    public string SettingsDownloadDir => "Directorio de descargas";
    public string SettingsTheme => "Tema";
    public string BtnBrowse => "Examinar...";
    public string SettingsCheckForUpdates => "Buscar actualizaciones del launcher";
    public string UpToDateTitle => "Sin actualizaciones";
    public string UpToDateMessage => "Ya tienes la última versión del launcher.";
    public string UpdateCheckBusyTitle => "Descarga en curso";
    public string UpdateCheckBusyMessage => "No se pueden buscar actualizaciones mientras hay una descarga en curso. Espera a que termine e inténtalo de nuevo.";
    public string UpdateCheckFailedTitle => "Error al buscar actualizaciones";
    public string UpdateCheckFailedMessage => "No se ha podido comprobar si hay actualizaciones. Revisa tu conexión e inténtalo de nuevo más tarde.";
    public string ChangeDownloadDirTitle => "Cambiar directorio de descargas";
    public string ChangeDownloadDirMessage => "Si tienes juegos instalados, tendrás que moverlos manualmente a la nueva ruta o el launcher no los reconocerá. ¿Deseas continuar?";
    public string ChangeDownloadDirBusyMessage => "No se puede cambiar el directorio de descargas mientras hay una descarga en curso o en pausa. Espera a que termine o cancélala e inténtalo de nuevo.";
    public string TrayOpen => "Abrir";
    public string TrayExit => "Salir";
    public string ExitWarningTitle => "Salir del launcher";
    public string ExitWarningDownloadMessage => "Hay una descarga en curso. Si sales ahora se detendrá, pero podrás reanudarla la próxima vez que abras el launcher. ¿Seguro que quieres salir?";
    public string ExitWarningGameMessage => "Tienes un juego abierto. Si sales ahora no se guardará el tiempo jugado de esta sesión. ¿Seguro que quieres salir?";
    public string ExitWarningBothMessage => "Hay una descarga en curso y un juego abierto. La descarga se detendrá (podrás reanudarla más tarde) y no se guardará el tiempo jugado de esta sesión. ¿Seguro que quieres salir?";
    public string LibraryNoContent => "No disponible";
    public string GamesNoContent => "No tienes juegos instalados";
    public string GamesGoToLibrary => "Ir a la biblioteca";
    public string HomeNews => "Novedades";
    public string HomeNotifications => "Notificaciones";
    public string HomeNoContent => "Sin contenido";
    public string DownloadDialogTitle => "Confirmar descarga";
    public string DownloadDialogPath => "Ruta de descarga";
    public string DownloadDialogGameSize => "Tamaño";
    public string DownloadDialogFreeSpace => "Espacio libre";
    public string DownloadDialogViewPage => "Ver página del juego";
    public string DownloadDialogNoDescription => "Sin descripción disponible.";
    public string DownloadDialogKey => "Clave para versiones especiales (opcional)";
    public string ShowKey => "Mostrar clave";
    public string HideKey => "Ocultar clave";
    public string DownloadKeyInvalidMessage => "El formato de la clave no es válido. Debe seguir el formato XXXX-XXXX-XXXX-XXXX-XXXX.";
    public string DownloadErrorTitle => "Error en la descarga";
    public string DownloadErrorMessage => "No se pudo completar la descarga. Por favor, intenta más tarde. Si el problema persiste, abre un issue en el repositorio de GitHub del launcher.";
    public string InstallationErrorTitle => "Error en la instalación";
    public string InstallationErrorMessage => "No se pudo instalar el juego. Por favor, intenta de nuevo. Si el problema persiste, abre un issue en el repositorio de GitHub del launcher.";
    public string DownloadPermissionDeniedTitle => "Permisos insuficientes";
    public string DownloadPermissionDeniedMessage => "El launcher no tiene permisos para instalar el juego en la ruta de descarga elegida. Prueba a cambiar a otra ruta en Ajustes.";
    public string BtnCancel => "Cancelar";
    public string CancelDownloadConfirmTitle => "Cancelar descarga";
    public string CancelDownloadConfirmMessage => "¿Seguro que quieres cancelar la descarga? Se eliminarán los archivos parcialmente descargados.";
    public string StatusExtracting => "Descomprimiendo...";
    public string StatusVerifying => "Comprobando integridad...";
    public string StatusUninstalling => "Desinstalando...";
    public string GameExeNotFoundTitle => "Juego no encontrado";
    public string GameExeNotFoundMessage => "No se encontró el ejecutable del juego. Intenta reinstalarlo.";
    public string HashMismatchTitle => "Error de integridad";
    public string HashMismatchMessage => "El archivo descargado está dañado o ha sido modificado. Por favor, intenta de nuevo. Si el problema persiste, abre un issue en el repositorio de GitHub del launcher.";
    public string WelcomeDialogTitle => "¡Bienvenido al Lostie Launcher!";
    public string WelcomeDialogDescription => "Descarga, actualiza y juega tus títulos favoritos en un solo lugar. Simple, rápido y sin complicaciones.\n\nSin cuentas, analíticas ni rastreo. Al usar el lanzador se realizan peticiones a nuestros servidores (incluyendo la clave si descargas una versión especial) y a Twitch para comprobar si el canal está en directo, donde cada servicio recibe los datos técnicos de conexión como tu dirección IP. Los registros de diagnóstico se guardan solo en tu equipo durante un máximo de 6 meses.\n\nEste proyecto es opensource. ¿Dudas sobre cómo funciona? Consulta el código fuente";
    public string WelcomeDialogContinue => "Continuar";
    public string RepositoryUrl => "https://github.com/jagobainda/LostieLauncher";
    public string SpecialVersionDialogTitle => "Cambiar a versión especial";
    public string SpecialVersionDialogDescription => "Al cambiar a una versión especial no se pierde nada, funciona como una actualización normal.";
    public string SpecialVersionDialogKeyLabel => "Clave de versión especial";
    public string BtnConfirm => "Confirmar";
    public string DownloadKeyNotFoundTitle => "Clave no encontrada";
    public string DownloadKeyNotFoundMessage => "No se ha encontrado una versión especial con esta clave. Comprueba la clave e inténtalo de nuevo.";
    public string DownloadKeyMismatchTitle => "Clave incorrecta";
    public string DownloadKeyMismatchMessage => "La clave no corresponde a este juego.";
    public string TooltipSwitchSpecialVersion => "Cambiar a versión especial";
    public string SpecialVersionBusyMessage => "No se puede cambiar a una versión especial mientras hay una descarga en curso. Espera a que termine e inténtalo de nuevo.";
    public string ServerActionsUnavailableTitle => "Servidor en mantenimiento";
    public string ServerActionsUnavailableMessage => "El servidor está en mantenimiento. Las descargas, actualizaciones y versiones especiales volverán en cuanto termine.";
    public string OfflineModeLabel => "Modo offline";
    public string ServerMaintenanceNotificationTitle => "Servidor en mantenimiento";
    public string ServerMaintenanceNotificationMessage => "El launcher está en modo offline. Puedes seguir viendo tus juegos instalados; las descargas y actualizaciones se reactivarán automáticamente cuando el servicio vuelva.";
    public string HomeContentUnavailable => "No se ha podido cargar el contenido";
    public string ContentOutOfDateLabel => "Contenido desactualizado";
    public string ContentOutOfDateMessage => "No se ha podido conectar con el servidor. Se muestra el último contenido conocido, que puede estar desactualizado.";
    public string SettingsGamesStoredIn => "Los juegos se guardan en:";
    public string SettingsOneDriveWarning => "Esta carpeta la sincroniza OneDrive: los juegos ocuparán tu almacenamiento en la nube y pueden fallar al abrirse sin conexión. Es mejor elegir otra ubicación.";
    public string OneDriveWarningTitle => "Carpeta sincronizada con OneDrive";
    public string OneDriveWarningMessage => "Esta carpeta la sincroniza OneDrive:\n\n{0}\n\nCada juego ocupa varios gigas, así que se subirían a tu almacenamiento en la nube, la sincronización competiría con las instalaciones y los archivos podrían quedarse solo en línea y no abrirse sin conexión.\n\n¿Quieres usarla de todas formas?";
    public string DownloadDirNotUsableTitle => "Carpeta de descargas no válida";
    public string DownloadDirNotUsableMessage => "El launcher no puede usar esta carpeta:\n\n{0}\n\nLa comprobación falló al {1}.\n\nElige otra carpeta en Ajustes.";
    public string DownloadDirStepCreate => "crear la carpeta";
    public string DownloadDirStepWrite => "escribir un archivo de prueba";
    public string DownloadDirStepRename => "renombrar un archivo de prueba (la carpeta permite escribir, pero no renombrar ni borrar)";
}

public class Eng : IStrings
{
    public string TitleHome => "Home";
    public string TitleGames => "My Games";
    public string TitleLibrary => "Library";
    public string TitleSettings => "Settings";
    public string TitleFaqs => "FAQs";
    public string FaqsSearchPlaceholder => "Search questions and answers...";
    public string FaqsNoResults => "No results for your search";
    public string BtnOk => "OK";
    public string BtnYes => "Yes";
    public string BtnNo => "No";
    public string BtnRetry => "Retry";
    public string BtnDownload => "Download";
    public string BtnDownloaded => "Downloaded";
    public string BtnPause => "Pause";
    public string BtnResume => "Resume";
    public string BtnUpdate => "Update";
    public string BtnPlay => "Play";
    public string TooltipOpenFolder => "Open game folder";
    public string TooltipOpenHelp => "Open help folder";
    public string TooltipUninstall => "Uninstall game";
    public string TooltipRefresh => "Refresh";
    public string TooltipMinimize => "Minimize";
    public string TooltipClose => "Close";
    public string TooltipClearFaqSearch => "Clear search";
    public string TooltipOpenSavedGames => "Open saved games folder";
    public string FolderNotFoundTitle => "Folder not found";
    public string FolderNotFoundMessage => "The game folder was not found. Do you want to reinstall the files?";
    public string UninstallConfirmTitle => "Uninstall game";
    public string UninstallConfirmMessage => "Are you sure you want to uninstall {0}? Your saved games and playtime record will not be lost.";
    public string UninstallNotFoundTitle => "Files not found";
    public string UninstallNotFoundMessage => "The game files were not found, but the entry has been cleaned up from the list.";
    public string UninstallErrorTitle => "Uninstall error";
    public string UninstallErrorMessage => "Some files of {0} could not be deleted. The game has been removed from your list, but this is still on disk:\n\n{1}\n\nDo you want to open its location to delete it manually?";
    public string UninstallErrorSeveralMessage => "Some files of {0} could not be deleted. The game has been removed from your list, but {2} items are still on disk, inside:\n\n{1}\n\nDo you want to open that location to delete them manually?";
    public string UninstallRegistryErrorMessage => "Could not update the local registry to remove {0} from your list. Check the download folder permissions and try again.";
    public string UninstallBlockedTitle => "Could not uninstall";
    public string UninstallBlockedMessage => "No file of {0} could be deleted, so it is still installed and in your list. Something is blocking it:\n\n{1}\n\nClose any program that may be using it and try again. Do you want to open its location?";
    public string UninstallGameRunningTitle => "Game is running";
    public string UninstallGameRunningMessage => "Close {0} before uninstalling it.";
    public string UninstallMaybeRunningMessage => "{0} looks like it is in use by another program (the game itself, an antivirus or the file explorer). Uninstalling now may leave files behind. Do you want to continue anyway?";
    public string UpdateGameRunningMessage => "Close {0} before updating it.";
    public string UpdateMaybeRunningMessage => "{0} looks like it is in use by another program (the game itself, an antivirus or the file explorer). Updating now may cause the installation to fail. Do you want to continue anyway?";
    public string SwitchSpecialVersionGameRunningMessage => "Close {0} before switching to a special version.";
    public string SwitchSpecialVersionMaybeRunningMessage => "{0} looks like it is in use by another program (the game itself, an antivirus or the file explorer). Switching versions now may cause the installation to fail. Do you want to continue anyway?";
    public string UpdateAvailableTitle => "Update available";
    public string UpdateAvailableMessage => "New version {0} available. Restart to update?";
    public string UpdateRequiredMessage => "Version {0} is required to keep using the launcher. It will be installed and the launcher will restart when you press OK.";
    public string SettingsGeneral => "General";
    public string SettingsAppearance => "Appearance";
    public string SettingsStartWithWindows => "Start with Windows";
    public string SettingsStartMinimized => "Start minimized";
    public string SettingsAutoUpdate => "Automatic updates";
    public string SettingsLanguage => "Language";
    public string SettingsDownloadDir => "Download directory";
    public string SettingsTheme => "Theme";
    public string BtnBrowse => "Browse...";
    public string SettingsCheckForUpdates => "Check for launcher updates";
    public string UpToDateTitle => "No updates";
    public string UpToDateMessage => "You already have the latest version of the launcher.";
    public string UpdateCheckBusyTitle => "Download in progress";
    public string UpdateCheckBusyMessage => "Updates can't be checked while a download is in progress. Wait for it to finish and try again.";
    public string UpdateCheckFailedTitle => "Update check failed";
    public string UpdateCheckFailedMessage => "Couldn't check for updates. Check your connection and try again later.";
    public string ChangeDownloadDirTitle => "Change download directory";
    public string ChangeDownloadDirMessage => "If you have installed games, you will need to move them manually to the new path or the launcher won't recognize them. Do you want to continue?";
    public string ChangeDownloadDirBusyMessage => "You can't change the download directory while a download is in progress or paused. Wait for it to finish or cancel it and try again.";
    public string TrayOpen => "Open";
    public string TrayExit => "Exit";
    public string ExitWarningTitle => "Exit the launcher";
    public string ExitWarningDownloadMessage => "A download is in progress. If you exit now it will stop, but you can resume it the next time you open the launcher. Are you sure you want to exit?";
    public string ExitWarningGameMessage => "You have a game open. If you exit now the playtime of this session will not be saved. Are you sure you want to exit?";
    public string ExitWarningBothMessage => "A download is in progress and a game is open. The download will stop (you can resume it later) and the playtime of this session will not be saved. Are you sure you want to exit?";
    public string LibraryNoContent => "Not available";
    public string GamesNoContent => "No games installed";
    public string GamesGoToLibrary => "Go to Library";
    public string HomeNews => "News";
    public string HomeNotifications => "Notifications";
    public string HomeNoContent => "No content";
    public string DownloadDialogTitle => "Confirm download";
    public string DownloadDialogPath => "Download path";
    public string DownloadDialogGameSize => "Size";
    public string DownloadDialogFreeSpace => "Free space";
    public string DownloadDialogViewPage => "View game page";
    public string DownloadDialogNoDescription => "No description available.";
    public string DownloadDialogKey => "Access key for special versions (optional)";
    public string ShowKey => "Show key";
    public string HideKey => "Hide key";
    public string DownloadKeyInvalidMessage => "The key format is invalid. It must follow the format XXXX-XXXX-XXXX-XXXX-XXXX.";
    public string DownloadErrorTitle => "Download failed";
    public string DownloadErrorMessage => "The download could not be completed. Please try again later. If the problem persists, open an issue in the launcher's GitHub repository.";
    public string InstallationErrorTitle => "Installation failed";
    public string InstallationErrorMessage => "The game could not be installed. Please try again. If the problem persists, open an issue in the launcher's GitHub repository.";
    public string DownloadPermissionDeniedTitle => "Insufficient permissions";
    public string DownloadPermissionDeniedMessage => "The launcher doesn't have permission to install the game in the chosen download path. Try changing to a different path in Settings.";
    public string BtnCancel => "Cancel";
    public string CancelDownloadConfirmTitle => "Cancel download";
    public string CancelDownloadConfirmMessage => "Are you sure you want to cancel the download? Partially downloaded files will be deleted.";
    public string StatusExtracting => "Extracting...";
    public string StatusVerifying => "Verifying integrity...";
    public string StatusUninstalling => "Uninstalling...";
    public string GameExeNotFoundTitle => "Game not found";
    public string GameExeNotFoundMessage => "The game executable was not found. Try reinstalling the game.";
    public string HashMismatchTitle => "Integrity error";
    public string HashMismatchMessage => "The downloaded file is corrupted or has been tampered with. Please try again. If the problem persists, open an issue in the launcher's GitHub repository.";
    public string WelcomeDialogTitle => "Welcome to Lostie Launcher!";
    public string WelcomeDialogDescription => "Download, update, and play your favorite games in one place. Simple, fast, and hassle-free.\n\nNo accounts, analytics, or tracking. Using the launcher sends requests to our servers (including the key if you download a special version) and to Twitch to check whether the channel is live, where each service receives technical connection data such as your IP address. Diagnostic logs are stored only on your computer for up to 6 months.\n\nThis project is open source. Questions about how it works? Check the source code";
    public string WelcomeDialogContinue => "Continue";
    public string RepositoryUrl => "https://github.com/jagobainda/LostieLauncher";
    public string SpecialVersionDialogTitle => "Switch to special version";
    public string SpecialVersionDialogDescription => "Switching to a special version won't lose anything, it works like a normal update.";
    public string SpecialVersionDialogKeyLabel => "Special version key";
    public string BtnConfirm => "Confirm";
    public string DownloadKeyNotFoundTitle => "Key not found";
    public string DownloadKeyNotFoundMessage => "No special version was found with this key. Please check the key and try again.";
    public string DownloadKeyMismatchTitle => "Incorrect key";
    public string DownloadKeyMismatchMessage => "The key does not match this game.";
    public string TooltipSwitchSpecialVersion => "Switch to special version";
    public string SpecialVersionBusyMessage => "You can't switch to a special version while a download is in progress. Wait for it to finish and try again.";
    public string ServerActionsUnavailableTitle => "Server maintenance";
    public string ServerActionsUnavailableMessage => "The server is under maintenance. Downloads, updates, and special versions will return as soon as it is finished.";
    public string OfflineModeLabel => "Offline mode";
    public string ServerMaintenanceNotificationTitle => "Server maintenance";
    public string ServerMaintenanceNotificationMessage => "The launcher is in offline mode. You can keep viewing your installed games; downloads and updates will reactivate automatically when the service returns.";
    public string HomeContentUnavailable => "Content could not be loaded";
    public string ContentOutOfDateLabel => "Content may be out of date";
    public string ContentOutOfDateMessage => "The server could not be reached. Showing the last known content, which may be out of date.";
    public string SettingsGamesStoredIn => "Games are stored in:";
    public string SettingsOneDriveWarning => "This folder is synced by OneDrive: games will use your cloud storage and may fail to start offline. Choosing another location is safer.";
    public string OneDriveWarningTitle => "OneDrive-synced folder";
    public string OneDriveWarningMessage => "This folder is synced by OneDrive:\n\n{0}\n\nGames are several gigabytes each, so they would be uploaded to your cloud storage, the sync engine would compete with installs, and files can be left online-only and fail to start offline.\n\nDo you want to use it anyway?";
    public string DownloadDirNotUsableTitle => "Download folder not usable";
    public string DownloadDirNotUsableMessage => "The launcher cannot use this folder:\n\n{0}\n\nThe check failed while {1}.\n\nChoose another folder in Settings.";
    public string DownloadDirStepCreate => "creating the folder";
    public string DownloadDirStepWrite => "writing a test file";
    public string DownloadDirStepRename => "renaming a test file (the folder allows writing, but not renaming or deleting)";
}

public class Cat : IStrings
{
    public string TitleHome => "Inici";
    public string TitleGames => "Els meus jocs";
    public string TitleLibrary => "Biblioteca";
    public string TitleSettings => "Configuració";
    public string TitleFaqs => "Preguntes freqüents";
    public string FaqsSearchPlaceholder => "Cerca a les preguntes i respostes...";
    public string FaqsNoResults => "Sense resultats per a la teva cerca";
    public string BtnOk => "Acceptar";
    public string BtnYes => "Sí";
    public string BtnNo => "No";
    public string BtnRetry => "Reintentar";
    public string BtnDownload => "Descarregar";
    public string BtnDownloaded => "Descarregat";
    public string BtnPause => "Pausar";
    public string BtnResume => "Reprendre";
    public string BtnUpdate => "Actualitzar";
    public string BtnPlay => "Jugar";
    public string TooltipOpenFolder => "Obrir carpeta del joc";
    public string TooltipOpenHelp => "Obrir carpeta d'ajuda";
    public string TooltipUninstall => "Desinstal·lar joc";
    public string TooltipRefresh => "Actualitzar";
    public string TooltipMinimize => "Minimitzar";
    public string TooltipClose => "Tancar";
    public string TooltipClearFaqSearch => "Esborrar la cerca";
    public string TooltipOpenSavedGames => "Obrir carpeta de partides desades";
    public string FolderNotFoundTitle => "Carpeta no trobada";
    public string FolderNotFoundMessage => "La carpeta del joc no s'ha trobat. Vols reinstal·lar els fitxers?";
    public string UninstallConfirmTitle => "Desinstal·lar joc";
    public string UninstallConfirmMessage => "Estàs segur que vols desinstal·lar {0}? Les teves partides desades i el registre de temps jugat no es perdran.";
    public string UninstallNotFoundTitle => "Fitxers no trobats";
    public string UninstallNotFoundMessage => "No s'han trobat els fitxers del joc, però s'ha netejat el registre de la llista.";
    public string UninstallErrorTitle => "Error en desinstal·lar";
    public string UninstallErrorMessage => "No s'han pogut esborrar tots els fitxers de {0}. El joc s'ha tret de la teva llista, però queda això al disc:\n\n{1}\n\nVols obrir la seva ubicació per esborrar-ho a mà?";
    public string UninstallErrorSeveralMessage => "No s'han pogut esborrar tots els fitxers de {0}. El joc s'ha tret de la teva llista, però queden {2} elements al disc, dins de:\n\n{1}\n\nVols obrir aquesta ubicació per esborrar-los a mà?";
    public string UninstallRegistryErrorMessage => "No s'ha pogut actualitzar el registre local per treure {0} de la teva llista. Comprova els permisos de la carpeta de descàrregues i torna-ho a provar.";
    public string UninstallBlockedTitle => "No s'ha pogut desinstal·lar";
    public string UninstallBlockedMessage => "No s'ha pogut esborrar cap fitxer de {0}, així que continua instal·lat i a la teva llista. Alguna cosa el bloqueja:\n\n{1}\n\nTanca els programes que el puguin estar utilitzant i torna-ho a provar. Vols obrir la seva ubicació?";
    public string UninstallGameRunningTitle => "El joc està obert";
    public string UninstallGameRunningMessage => "Tanca {0} abans de desinstal·lar-lo.";
    public string UninstallMaybeRunningMessage => "Sembla que {0} està en ús per un altre programa (el mateix joc, un antivirus o l'explorador de fitxers). Si el desinstal·les ara, pot ser que quedin fitxers sense esborrar. Vols continuar igualment?";
    public string UpdateGameRunningMessage => "Tanca {0} abans d'actualitzar-lo.";
    public string UpdateMaybeRunningMessage => "Sembla que {0} està en ús per un altre programa (el mateix joc, un antivirus o l'explorador de fitxers). Si l'actualitzes ara, la instal·lació pot fallar. Vols continuar igualment?";
    public string SwitchSpecialVersionGameRunningMessage => "Tanca {0} abans de canviar a una versió especial.";
    public string SwitchSpecialVersionMaybeRunningMessage => "Sembla que {0} està en ús per un altre programa (el mateix joc, un antivirus o l'explorador de fitxers). Si canvies de versió ara, la instal·lació pot fallar. Vols continuar igualment?";
    public string UpdateAvailableTitle => "Actualització disponible";
    public string UpdateAvailableMessage => "Nova versió {0} disponible. Reiniciar per actualitzar?";
    public string UpdateRequiredMessage => "La versió {0} és obligatòria per continuar utilitzant el launcher. S'instal·larà i el launcher es reiniciarà en acceptar.";
    public string SettingsGeneral => "General";
    public string SettingsAppearance => "Aparença";
    public string SettingsStartWithWindows => "Iniciar amb Windows";
    public string SettingsStartMinimized => "Iniciar minimitzat";
    public string SettingsAutoUpdate => "Actualitzacions automàtiques";
    public string SettingsLanguage => "Idioma";
    public string SettingsDownloadDir => "Directori de descàrregues";
    public string SettingsTheme => "Tema";
    public string BtnBrowse => "Explorar...";
    public string SettingsCheckForUpdates => "Buscar actualitzacions del launcher";
    public string UpToDateTitle => "Sense actualitzacions";
    public string UpToDateMessage => "Ja tens l'última versió del launcher.";
    public string UpdateCheckBusyTitle => "Descàrrega en curs";
    public string UpdateCheckBusyMessage => "No es poden buscar actualitzacions mentre hi ha una descàrrega en curs. Espera que acabi i torna-ho a provar.";
    public string UpdateCheckFailedTitle => "Error en cercar actualitzacions";
    public string UpdateCheckFailedMessage => "No s'ha pogut comprovar si hi ha actualitzacions. Revisa la connexió i torna-ho a provar més tard.";
    public string ChangeDownloadDirTitle => "Canviar directori de descàrregues";
    public string ChangeDownloadDirMessage => "Si tens jocs instal·lats, hauràs de moure'ls manualment a la nova ruta o el launcher no els reconeixerà. Vols continuar?";
    public string ChangeDownloadDirBusyMessage => "No es pot canviar el directori de descàrregues mentre hi ha una descàrrega en curs o en pausa. Espera que acabi o cancel·la-la i torna-ho a provar.";
    public string TrayOpen => "Obrir";
    public string TrayExit => "Sortir";
    public string ExitWarningTitle => "Sortir del launcher";
    public string ExitWarningDownloadMessage => "Hi ha una descàrrega en curs. Si surts ara s'aturarà, però la podràs reprendre la propera vegada que obris el launcher. Estàs segur que vols sortir?";
    public string ExitWarningGameMessage => "Tens un joc obert. Si surts ara no es desarà el temps jugat d'aquesta sessió. Estàs segur que vols sortir?";
    public string ExitWarningBothMessage => "Hi ha una descàrrega en curs i un joc obert. La descàrrega s'aturarà (la podràs reprendre més tard) i no es desarà el temps jugat d'aquesta sessió. Estàs segur que vols sortir?";
    public string LibraryNoContent => "No disponible";
    public string GamesNoContent => "No tens cap joc instal·lat";
    public string GamesGoToLibrary => "Anar a la biblioteca";
    public string HomeNews => "Novetats";
    public string HomeNotifications => "Notificacions";
    public string HomeNoContent => "Sense contingut";
    public string DownloadDialogTitle => "Confirmar descàrrega";
    public string DownloadDialogPath => "Ruta de descàrrega";
    public string DownloadDialogGameSize => "Mida";
    public string DownloadDialogFreeSpace => "Espai lliure";
    public string DownloadDialogViewPage => "Veure pàgina del joc";
    public string DownloadDialogNoDescription => "Sense descripció disponible.";
    public string DownloadDialogKey => "Clau per a versions especials (opcional)";
    public string ShowKey => "Mostrar clau";
    public string HideKey => "Ocultar clau";
    public string DownloadKeyInvalidMessage => "El format de la clau no és vàlid. Ha de tenir el format XXXX-XXXX-XXXX-XXXX-XXXX.";
    public string DownloadErrorTitle => "Ha fallat la descàrrega";
    public string DownloadErrorMessage => "No s'ha pogut completar la descàrrega. Si us plau, intenta-ho més tard. Si el problema persisteix, obre un issue al repositori de GitHub del launcher.";
    public string InstallationErrorTitle => "Ha fallat la instal·lació";
    public string InstallationErrorMessage => "No s'ha pogut instal·lar el joc. Si us plau, intenta-ho de nou. Si el problema persisteix, obre un issue al repositori de GitHub del launcher.";
    public string DownloadPermissionDeniedTitle => "Permisos insuficients";
    public string DownloadPermissionDeniedMessage => "El launcher no té permisos per instal·lar el joc a la ruta de descàrrega triada. Prova a canviar a una altra ruta a Configuració.";
    public string BtnCancel => "Cancel·lar";
    public string CancelDownloadConfirmTitle => "Cancel·lar descàrrega";
    public string CancelDownloadConfirmMessage => "Estàs segur que vols cancel·lar la descàrrega? Els fitxers descarregats parcialment seran eliminats.";
    public string StatusExtracting => "Descomprimint...";
    public string StatusVerifying => "Comprovant integritat...";
    public string StatusUninstalling => "Desinstal·lant...";
    public string GameExeNotFoundTitle => "Joc no trobat";
    public string GameExeNotFoundMessage => "No s'ha trobat l'executable del joc. Prova a reinstal·lar-lo.";
    public string HashMismatchTitle => "Error d'integritat";
    public string HashMismatchMessage => "El fitxer descarregat està danyat o ha estat modificat. Si us plau, intenta-ho de nou. Si el problema persisteix, obre un issue al repositori de GitHub del launcher.";
    public string WelcomeDialogTitle => "Benvingut al Lostie Launcher!";
    public string WelcomeDialogDescription => "Descarrega, actualitza i juga els teus jocs favorits en un sol lloc. Simple, ràpid i sense complicacions.\n\nSense comptes, analítiques ni seguiment. En fer servir el llançador es fan peticions als nostres servidors (incloent-hi la clau si descarregues una versió especial) i a Twitch per comprovar si el canal és en directe, on cada servei rep les dades tècniques de connexió com la teva adreça IP. Els registres de diagnòstic es guarden només al teu equip durant un màxim de 6 mesos.\n\nAquest projecte és opensource. Dubtes sobre com funciona? Consulta el codi font";
    public string WelcomeDialogContinue => "Continuar";
    public string RepositoryUrl => "https://github.com/jagobainda/LostieLauncher";
    public string SpecialVersionDialogTitle => "Canviar a versió especial";
    public string SpecialVersionDialogDescription => "En canviar a una versió especial no es perd res, funciona com una actualització normal.";
    public string SpecialVersionDialogKeyLabel => "Clau de versió especial";
    public string BtnConfirm => "Confirmar";
    public string DownloadKeyNotFoundTitle => "Clau no trobada";
    public string DownloadKeyNotFoundMessage => "No s'ha trobat cap versió especial amb aquesta clau. Comprova la clau i torna-ho a intentar.";
    public string DownloadKeyMismatchTitle => "Clau incorrecta";
    public string DownloadKeyMismatchMessage => "La clau no correspon a aquest joc.";
    public string TooltipSwitchSpecialVersion => "Canviar a versió especial";
    public string SpecialVersionBusyMessage => "No es pot canviar a una versió especial mentre hi ha una descàrrega en curs. Espera que acabi i torna-ho a provar.";
    public string ServerActionsUnavailableTitle => "Servidor en manteniment";
    public string ServerActionsUnavailableMessage => "El servidor està en manteniment. Les descàrregues, actualitzacions i versions especials tornaran quan acabe.";
    public string OfflineModeLabel => "Mode offline";
    public string ServerMaintenanceNotificationTitle => "Servidor en manteniment";
    public string ServerMaintenanceNotificationMessage => "El launcher està en mode offline. Pots continuar veient els jocs instal·lats; les descàrregues i actualitzacions es reactivaran automàticament quan torne el servei.";
    public string HomeContentUnavailable => "No s'ha pogut carregar el contingut";
    public string ContentOutOfDateLabel => "Contingut desactualitzat";
    public string ContentOutOfDateMessage => "No s'ha pogut connectar amb el servidor. Es mostra l'últim contingut conegut, que pot estar desactualitzat.";
    public string SettingsGamesStoredIn => "Els jocs es desen a:";
    public string SettingsOneDriveWarning => "Aquesta carpeta la sincronitza OneDrive: els jocs ocuparan el teu emmagatzematge al núvol i poden fallar en obrir-se sense connexió. És millor triar una altra ubicació.";
    public string OneDriveWarningTitle => "Carpeta sincronitzada amb OneDrive";
    public string OneDriveWarningMessage => "Aquesta carpeta la sincronitza OneDrive:\n\n{0}\n\nCada joc ocupa diversos gigues, així que es pujarien al teu emmagatzematge al núvol, la sincronització competiria amb les instal·lacions i els fitxers es podrien quedar només en línia i no obrir-se sense connexió.\n\nVols fer-la servir igualment?";
    public string DownloadDirNotUsableTitle => "Carpeta de descàrregues no vàlida";
    public string DownloadDirNotUsableMessage => "El launcher no pot fer servir aquesta carpeta:\n\n{0}\n\nLa comprovació ha fallat en {1}.\n\nTria una altra carpeta a Configuració.";
    public string DownloadDirStepCreate => "crear la carpeta";
    public string DownloadDirStepWrite => "escriure un fitxer de prova";
    public string DownloadDirStepRename => "reanomenar un fitxer de prova (la carpeta permet escriure, però no reanomenar ni esborrar)";
}

public class Eus : IStrings
{
    public string TitleHome => "Hasiera";
    public string TitleGames => "Nire Jokoak";
    public string TitleLibrary => "Liburutegia";
    public string TitleSettings => "Ezarpenak";
    public string TitleFaqs => "Ohiko galderak";
    public string FaqsSearchPlaceholder => "Bilatu galderetan eta erantzunetan...";
    public string FaqsNoResults => "Ez dago emaitzarik zure bilaketarako";
    public string BtnOk => "Ados";
    public string BtnYes => "Bai";
    public string BtnNo => "Ez";
    public string BtnRetry => "Saiatu berriro";
    public string BtnDownload => "Deskargatu";
    public string BtnDownloaded => "Deskargatuta";
    public string BtnPause => "Pausatu";
    public string BtnResume => "Berrekin";
    public string BtnUpdate => "Eguneratu";
    public string BtnPlay => "Jolastu";
    public string TooltipOpenFolder => "Jokoaren karpeta ireki";
    public string TooltipOpenHelp => "Laguntza karpeta ireki";
    public string TooltipUninstall => "Jokoa desinstalatu";
    public string TooltipRefresh => "Freskatu";
    public string TooltipMinimize => "Minimizatu";
    public string TooltipClose => "Itxi";
    public string TooltipClearFaqSearch => "Garbitu bilaketa";
    public string TooltipOpenSavedGames => "Gordetako partiden karpeta ireki";
    public string FolderNotFoundTitle => "Karpeta ez da aurkitu";
    public string FolderNotFoundMessage => "Jokoaren karpeta ez da aurkitu. Fitxategiak berrinstalatu nahi dituzu?";
    public string UninstallConfirmTitle => "Jokoa desinstalatu";
    public string UninstallConfirmMessage => "{0} desinstalatu nahi duzu? Gordetako partidak eta jolasdenbora ez dira galduko.";
    public string UninstallNotFoundTitle => "Fitxategiak ez dira aurkitu";
    public string UninstallNotFoundMessage => "Jokoaren fitxategiak ez dira aurkitu, baina zerrenda garbi utzi da.";
    public string UninstallErrorTitle => "Desinstalazio errorea";
    public string UninstallErrorMessage => "Ezin izan dira {0} jokoaren fitxategi guztiak ezabatu. Jokoa zerrendatik kendu da, baina hau diskoan dago oraindik:\n\n{1}\n\nBere kokapena ireki nahi duzu eskuz ezabatzeko?";
    public string UninstallErrorSeveralMessage => "Ezin izan dira {0} jokoaren fitxategi guztiak ezabatu. Jokoa zerrendatik kendu da, baina {2} elementu daude oraindik diskoan, hemen:\n\n{1}\n\nKokapen hori ireki nahi duzu eskuz ezabatzeko?";
    public string UninstallRegistryErrorMessage => "Ezin izan da tokiko erregistroa eguneratu {0} zure zerrendatik kentzeko. Egiaztatu deskarga karpetaren baimenak eta saiatu berriro.";
    public string UninstallBlockedTitle => "Ezin izan da desinstalatu";
    public string UninstallBlockedMessage => "Ezin izan da {0} jokoaren fitxategirik ezabatu, beraz instalatuta jarraitzen du eta zure zerrendan dago. Zerbaitek blokeatzen du:\n\n{1}\n\nItxi erabiltzen ari daitezkeen programak eta saiatu berriro. Bere kokapena ireki nahi duzu?";
    public string UninstallGameRunningTitle => "Jokoa irekita dago";
    public string UninstallGameRunningMessage => "Itxi {0} desinstalatu aurretik.";
    public string UninstallMaybeRunningMessage => "Badirudi {0} beste programa batek erabiltzen duela (jokoa bera, antibirus bat edo fitxategi-arakatzailea). Orain desinstalatzen baduzu, baliteke fitxategi batzuk ezabatu gabe geratzea. Jarraitu nahi duzu?";
    public string UpdateGameRunningMessage => "Itxi {0} eguneratu aurretik.";
    public string UpdateMaybeRunningMessage => "Badirudi {0} beste programa batek erabiltzen duela (jokoa bera, antibirus bat edo fitxategi-arakatzailea). Orain eguneratzen baduzu, baliteke instalazioak huts egitea. Jarraitu nahi duzu?";
    public string SwitchSpecialVersionGameRunningMessage => "Itxi {0} bertsio berezira aldatu aurretik.";
    public string SwitchSpecialVersionMaybeRunningMessage => "Badirudi {0} beste programa batek erabiltzen duela (jokoa bera, antibirus bat edo fitxategi-arakatzailea). Orain bertsioz aldatzen baduzu, baliteke instalazioak huts egitea. Jarraitu nahi duzu?";
    public string UpdateAvailableTitle => "Eguneraketa eskuragarri";
    public string UpdateAvailableMessage => "{0} bertsio berria eskuragarri. Berrabiarazi eguneratzeko?";
    public string UpdateRequiredMessage => "{0} bertsioa derrigorrezkoa da launcher-a erabiltzen jarraitzeko. Onartzean instalatu eta launcher-a berrabiaraziko da.";
    public string SettingsGeneral => "Orokorra";
    public string SettingsAppearance => "Itxura";
    public string SettingsStartWithWindows => "Windows-ekin hasi";
    public string SettingsStartMinimized => "Minimizatuta hasi";
    public string SettingsAutoUpdate => "Eguneraketa automatikoak";
    public string SettingsLanguage => "Hizkuntza";
    public string SettingsDownloadDir => "Deskarga direktorioa";
    public string SettingsTheme => "Gaia";
    public string BtnBrowse => "Arakatu...";
    public string SettingsCheckForUpdates => "Launcher-aren eguneraketak bilatu";
    public string UpToDateTitle => "Eguneraketarik ez";
    public string UpToDateMessage => "Dagoeneko launcher-aren azken bertsioa duzu.";
    public string UpdateCheckBusyTitle => "Deskarga abian";
    public string UpdateCheckBusyMessage => "Ezin dira eguneraketak bilatu deskarga bat abian dagoen bitartean. Itxaron amaitu arte eta saiatu berriro.";
    public string UpdateCheckFailedTitle => "Errorea eguneraketak bilatzean";
    public string UpdateCheckFailedMessage => "Ezin izan da eguneraketarik dagoen egiaztatu. Egiaztatu konexioa eta saiatu berriro geroago.";
    public string ChangeDownloadDirTitle => "Deskarga direktorioa aldatu";
    public string ChangeDownloadDirMessage => "Jokoak instalatuta badituzu, eskuz mugitu beharko dituzu bide berrira, edo launcher-ak ez ditu ezagutuko. Jarraitu nahi duzu?";
    public string ChangeDownloadDirBusyMessage => "Ezin da deskarga direktorioa aldatu deskarga bat abian edo pausatuta dagoen bitartean. Itxaron amaitu arte edo bertan behera utzi eta saiatu berriro.";
    public string TrayOpen => "Ireki";
    public string TrayExit => "Irten";
    public string ExitWarningTitle => "Launcherretik irten";
    public string ExitWarningDownloadMessage => "Deskarga bat abian da. Orain irtenez gero geldituko da, baina launcherra hurrengoan irekitzean berrekin ahal izango diozu. Ziur zaude irten nahi duzula?";
    public string ExitWarningGameMessage => "Joko bat irekita duzu. Orain irtenez gero, saio honetan jokatutako denbora ez da gordeko. Ziur zaude irten nahi duzula?";
    public string ExitWarningBothMessage => "Deskarga bat abian da eta joko bat irekita duzu. Deskarga geldituko da (geroago berrekin ahal izango diozu) eta saio honetan jokatutako denbora ez da gordeko. Ziur zaude irten nahi duzula?";
    public string LibraryNoContent => "Ez dago eskuragarri";
    public string GamesNoContent => "Ez daukazu jokorik instalatuta";
    public string GamesGoToLibrary => "Liburutegira joan";
    public string HomeNews => "Berriak";
    public string HomeNotifications => "Jakinarazpenak";
    public string HomeNoContent => "Eduki gabe";
    public string DownloadDialogTitle => "Deskarga berretsi";
    public string DownloadDialogPath => "Deskarga bidea";
    public string DownloadDialogGameSize => "Tamaina";
    public string DownloadDialogFreeSpace => "Leku librea";
    public string DownloadDialogViewPage => "Jokoaren orria ikusi";
    public string DownloadDialogNoDescription => "Deskribapenik ez.";
    public string DownloadDialogKey => "Bertsio berezietarako gakoa (aukerakoa)";
    public string ShowKey => "Gakoa erakutsi";
    public string HideKey => "Gakoa ezkutatu";
    public string DownloadKeyInvalidMessage => "Gakoaren formatua ez da baliozkoa. Formatua XXXX-XXXX-XXXX-XXXX-XXXX izan behar da.";
    public string DownloadErrorTitle => "Deskargetak huts egin du";
    public string DownloadErrorMessage => "Deskargetak ezin izan du osatu. Mesedez, geroago saiatu. Arazoa jarraitzen badu, ireki issue bat launcher-aren GitHub biltegian.";
    public string InstallationErrorTitle => "Instalazioak huts egin du";
    public string InstallationErrorMessage => "Ezin izan da jokoa instalatu. Mesedez, saiatu berriro. Arazoa jarraitzen badu, ireki issue bat launcher-aren GitHub biltegian.";
    public string DownloadPermissionDeniedTitle => "Baimen nahikorik ez";
    public string DownloadPermissionDeniedMessage => "Launcher-ak ez du baimenik jokoa aukeratutako deskarga bidean instalatzeko. Saiatu Ezarpenetan beste bide bat aukeratzen.";
    public string BtnCancel => "Utzi";
    public string CancelDownloadConfirmTitle => "Deskarga utzi";
    public string CancelDownloadConfirmMessage => "Ziur zaude deskarga utzi nahi duzula? Partzialki deskargatutako fitxategiak ezabatuko dira.";
    public string StatusExtracting => "Deskonprimatzen...";
    public string StatusVerifying => "Osotasuna egiaztatzen...";
    public string StatusUninstalling => "Desinstalatzen...";
    public string GameExeNotFoundTitle => "Jokoa ez da aurkitu";
    public string GameExeNotFoundMessage => "Jokoaren exekutagarria ez da aurkitu. Saiatu berrinstalatzea.";
    public string HashMismatchTitle => "Osotasun errorea";
    public string HashMismatchMessage => "Deskargatutako fitxategia hondatuta edo aldatuta dago. Mesedez, saiatu berriro. Arazoa jarraitzen badu, ireki issue bat launcher-aren GitHub biltegian.";
    public string WelcomeDialogTitle => "Ongi etorri Lostie Launcher-era!";
    public string WelcomeDialogDescription => "Deskargatu, eguneratu eta jolastu zure joko gogokoak leku batean. Sinplea, azkarra eta konplikazio gabe.\n\nKonturik, analitikarik eta jarraipenik gabe. Launcher-a erabiltzean eskaerak egiten zaizkie gure zerbitzariei (bertsio berezi bat deskargatzean gakoa barne) eta Twitch-i kanala zuzenean dagoen egiaztatzeko, eta zerbitzu bakoitzak konexio-datu teknikoak jasotzen ditu, hala nola zure IP helbidea. Diagnostiko-erregistroak zure ordenagailuan soilik gordetzen dira gehienez 6 hilabetez.\n\nProiektu hau opensource. Zalantzak nola funtzionatzen duen jakin nahi? Bilatu iturburu kodea";
    public string WelcomeDialogContinue => "Jarraitu";
    public string RepositoryUrl => "https://github.com/jagobainda/LostieLauncher";
    public string SpecialVersionDialogTitle => "Bertsio berezira aldatu";
    public string SpecialVersionDialogDescription => "Bertsio berezi batera aldatzean ez da ezer galtzen, eguneraketa normal bat bezala funtzionatzen du.";
    public string SpecialVersionDialogKeyLabel => "Bertsio bereziaren gakoa";
    public string BtnConfirm => "Berretsi";
    public string DownloadKeyNotFoundTitle => "Gakoa ez da aurkitu";
    public string DownloadKeyNotFoundMessage => "Ez da gako honekin bertsio berezirik aurkitu. Egiaztatu gakoa eta saiatu berriro.";
    public string DownloadKeyMismatchTitle => "Gako okerra";
    public string DownloadKeyMismatchMessage => "Gakoa ez dator bat joko honekin.";
    public string TooltipSwitchSpecialVersion => "Bertsio berezira aldatu";
    public string SpecialVersionBusyMessage => "Ezin da bertsio berezira aldatu deskarga bat abian dagoen bitartean. Itxaron amaitu arte eta saiatu berriro.";
    public string ServerActionsUnavailableTitle => "Zerbitzaria mantentze-lanetan";
    public string ServerActionsUnavailableMessage => "Zerbitzaria mantentze-lanetan dago. Deskargak, eguneraketak eta bertsio bereziak amaitzean itzuliko dira.";
    public string OfflineModeLabel => "Offline modua";
    public string ServerMaintenanceNotificationTitle => "Zerbitzaria mantentze-lanetan";
    public string ServerMaintenanceNotificationMessage => "Launcher-a offline moduan dago. Instalatutako jokoak ikusten jarrai dezakezu; deskargak eta eguneraketak automatikoki berraktibatuko dira zerbitzua itzultzen denean.";
    public string HomeContentUnavailable => "Ezin izan da edukia kargatu";
    public string ContentOutOfDateLabel => "Eduki zaharkitua";
    public string ContentOutOfDateMessage => "Ezin izan da zerbitzariarekin konektatu. Ezagutzen den azken edukia erakusten da, eta zaharkituta egon daiteke.";
    public string SettingsGamesStoredIn => "Jokoak hemen gordetzen dira:";
    public string SettingsOneDriveWarning => "Karpeta hau OneDrivek sinkronizatzen du: jokoek zure hodeiko biltegia beteko dute eta baliteke konexiorik gabe ez irekitzea. Hobe da beste kokapen bat aukeratzea.";
    public string OneDriveWarningTitle => "OneDriverekin sinkronizatutako karpeta";
    public string OneDriveWarningMessage => "Karpeta hau OneDrivek sinkronizatzen du:\n\n{0}\n\nJoko bakoitzak hainbat giga hartzen ditu, beraz zure hodeiko biltegira igoko lirateke, sinkronizazioak instalazioekin lehiatuko luke eta fitxategiak sarean bakarrik gera litezke, konexiorik gabe ireki ezinik.\n\nHala ere erabili nahi duzu?";
    public string DownloadDirNotUsableTitle => "Deskarga-karpeta baliogabea";
    public string DownloadDirNotUsableMessage => "Launcher-ak ezin du karpeta hau erabili:\n\n{0}\n\nEgiaztapenak huts egin du {1}.\n\nAukeratu beste karpeta bat Ezarpenetan.";
    public string DownloadDirStepCreate => "karpeta sortzean";
    public string DownloadDirStepWrite => "proba-fitxategi bat idaztean";
    public string DownloadDirStepRename => "proba-fitxategi bat berrizendatzean (karpetak idaztea onartzen du, baina ez berrizendatzea edo ezabatzea)";
}

public class Gal : IStrings
{
    public string TitleHome => "Inicio";
    public string TitleGames => "Os meus xogos";
    public string TitleLibrary => "Biblioteca";
    public string TitleSettings => "Axustes";
    public string TitleFaqs => "Preguntas frecuentes";
    public string FaqsSearchPlaceholder => "Buscar nas preguntas e respostas...";
    public string FaqsNoResults => "Sen resultados para a túa busca";
    public string BtnOk => "Aceptar";
    public string BtnYes => "Si";
    public string BtnNo => "Non";
    public string BtnRetry => "Reintentar";
    public string BtnDownload => "Descargar";
    public string BtnDownloaded => "Descargado";
    public string BtnPause => "Pausar";
    public string BtnResume => "Retomar";
    public string BtnUpdate => "Actualizar";
    public string BtnPlay => "Xogar";
    public string TooltipOpenFolder => "Abrir cartafol do xogo";
    public string TooltipOpenHelp => "Abrir cartafol de axuda";
    public string TooltipUninstall => "Desinstalar xogo";
    public string TooltipRefresh => "Actualizar";
    public string TooltipMinimize => "Minimizar";
    public string TooltipClose => "Pechar";
    public string TooltipClearFaqSearch => "Borrar a busca";
    public string TooltipOpenSavedGames => "Abrir cartafol de partidas gardadas";
    public string FolderNotFoundTitle => "Cartafol non atopado";
    public string FolderNotFoundMessage => "O cartafol do xogo non foi atopado. Queres reinstalar os ficheiros?";
    public string UninstallConfirmTitle => "Desinstalar xogo";
    public string UninstallConfirmMessage => "Seguro que queres desinstalar {0}? As partidas gardadas e o rexistro de tempo xogado non se perderán.";
    public string UninstallNotFoundTitle => "Ficheiros non atopados";
    public string UninstallNotFoundMessage => "Non se atoparon os ficheiros do xogo, pero limpouse o rexistro da lista.";
    public string UninstallErrorTitle => "Erro ao desinstalar";
    public string UninstallErrorMessage => "Non se puideron borrar todos os ficheiros de {0}. O xogo quitouse da túa lista, pero queda isto no disco:\n\n{1}\n\nQueres abrir a súa localización para borralo a man?";
    public string UninstallErrorSeveralMessage => "Non se puideron borrar todos os ficheiros de {0}. O xogo quitouse da túa lista, pero quedan {2} elementos no disco, dentro de:\n\n{1}\n\nQueres abrir esa localización para borralos a man?";
    public string UninstallRegistryErrorMessage => "Non se puido actualizar o rexistro local para quitar {0} da túa lista. Comproba os permisos do cartafol de descargas e téntao de novo.";
    public string UninstallBlockedTitle => "Non se puido desinstalar";
    public string UninstallBlockedMessage => "Non se puido borrar ningún ficheiro de {0}, así que segue instalado e na túa lista. Algo o está bloqueando:\n\n{1}\n\nPecha os programas que poidan estar usándoo e téntao de novo. Queres abrir a súa localización?";
    public string UninstallGameRunningTitle => "O xogo está aberto";
    public string UninstallGameRunningMessage => "Pecha {0} antes de desinstalalo.";
    public string UninstallMaybeRunningMessage => "Parece que {0} está en uso por outro programa (o propio xogo, un antivirus ou o explorador de ficheiros). Se o desinstalas agora é posible que queden ficheiros sen borrar. Queres continuar de todos os xeitos?";
    public string UpdateGameRunningMessage => "Pecha {0} antes de actualizalo.";
    public string UpdateMaybeRunningMessage => "Parece que {0} está en uso por outro programa (o propio xogo, un antivirus ou o explorador de ficheiros). Se o actualizas agora, a instalación pode fallar. Queres continuar de todos os xeitos?";
    public string SwitchSpecialVersionGameRunningMessage => "Pecha {0} antes de cambiar a unha versión especial.";
    public string SwitchSpecialVersionMaybeRunningMessage => "Parece que {0} está en uso por outro programa (o propio xogo, un antivirus ou o explorador de ficheiros). Se cambias de versión agora, a instalación pode fallar. Queres continuar de todos os xeitos?";
    public string UpdateAvailableTitle => "Actualización dispoñible";
    public string UpdateAvailableMessage => "Nova versión {0} dispoñible. Reiniciar para actualizar?";
    public string UpdateRequiredMessage => "A versión {0} é obrigatoria para seguir usando o launcher. Instalarase e o launcher reiniciarase ao aceptar.";
    public string SettingsGeneral => "Xeral";
    public string SettingsAppearance => "Aparencia";
    public string SettingsStartWithWindows => "Iniciar con Windows";
    public string SettingsStartMinimized => "Iniciar minimizado";
    public string SettingsAutoUpdate => "Actualizacións automáticas";
    public string SettingsLanguage => "Idioma";
    public string SettingsDownloadDir => "Directorio de descargas";
    public string SettingsTheme => "Tema";
    public string BtnBrowse => "Examinar...";
    public string SettingsCheckForUpdates => "Buscar actualizacións do launcher";
    public string UpToDateTitle => "Sen actualizacións";
    public string UpToDateMessage => "Xa tes a última versión do launcher.";
    public string UpdateCheckBusyTitle => "Descarga en curso";
    public string UpdateCheckBusyMessage => "Non se poden buscar actualizacións mentres hai unha descarga en curso. Agarda a que remate e téntao de novo.";
    public string UpdateCheckFailedTitle => "Erro ao buscar actualizacións";
    public string UpdateCheckFailedMessage => "Non se puido comprobar se hai actualizacións. Revisa a túa conexión e téntao de novo máis tarde.";
    public string ChangeDownloadDirTitle => "Cambiar directorio de descargas";
    public string ChangeDownloadDirMessage => "Se tes xogos instalados, terás que movelos manualmente á nova ruta ou o launcher non os recoñecerá. Desexas continuar?";
    public string ChangeDownloadDirBusyMessage => "Non se pode cambiar o directorio de descargas mentres hai unha descarga en curso ou en pausa. Agarda a que remate ou cancélaa e téntao de novo.";
    public string TrayOpen => "Abrir";
    public string TrayExit => "Saír";
    public string ExitWarningTitle => "Saír do launcher";
    public string ExitWarningDownloadMessage => "Hai unha descarga en curso. Se saes agora deterase, pero poderás retomala a próxima vez que abras o launcher. Seguro que queres saír?";
    public string ExitWarningGameMessage => "Tes un xogo aberto. Se saes agora non se gardará o tempo xogado desta sesión. Seguro que queres saír?";
    public string ExitWarningBothMessage => "Hai unha descarga en curso e un xogo aberto. A descarga deterase (poderás retomala máis tarde) e non se gardará o tempo xogado desta sesión. Seguro que queres saír?";
    public string LibraryNoContent => "Non dispoñible";
    public string GamesNoContent => "Non tes ningún xogo instalado";
    public string GamesGoToLibrary => "Ir á biblioteca";
    public string HomeNews => "Novidades";
    public string HomeNotifications => "Notificacións";
    public string HomeNoContent => "Sen contido";
    public string DownloadDialogTitle => "Confirmar descarga";
    public string DownloadDialogPath => "Ruta de descarga";
    public string DownloadDialogGameSize => "Tamaño";
    public string DownloadDialogFreeSpace => "Espazo libre";
    public string DownloadDialogViewPage => "Ver páxina do xogo";
    public string DownloadDialogNoDescription => "Sen descrición dispoñible.";
    public string DownloadDialogKey => "Clave para versións especiais (opcional)";
    public string ShowKey => "Mostrar clave";
    public string HideKey => "Ocultar clave";
    public string DownloadKeyInvalidMessage => "O formato da clave non é válido. Debe ter o formato XXXX-XXXX-XXXX-XXXX-XXXX.";
    public string DownloadErrorTitle => "Erro na descarga";
    public string DownloadErrorMessage => "Non foi posible completar a descarga. Inténtao de novo máis tarde. Se o problema persiste, abre unha issue no repositorio de GitHub do launcher.";
    public string InstallationErrorTitle => "Erro na instalación";
    public string InstallationErrorMessage => "Non foi posible instalar o xogo. Por favor, téntao de novo. Se o problema persiste, abre unha issue no repositorio de GitHub do launcher.";
    public string DownloadPermissionDeniedTitle => "Permisos insuficientes";
    public string DownloadPermissionDeniedMessage => "O launcher non ten permisos para instalar o xogo na ruta de descarga elixida. Proba a cambiar a outra ruta en Axustes.";
    public string BtnCancel => "Cancelar";
    public string CancelDownloadConfirmTitle => "Cancelar descarga";
    public string CancelDownloadConfirmMessage => "Seguro que queres cancelar a descarga? Os ficheiros parcialmente descargados serán eliminados.";
    public string StatusExtracting => "Descomprimindo...";
    public string StatusVerifying => "Comprobando integridade...";
    public string StatusUninstalling => "Desinstalando...";
    public string GameExeNotFoundTitle => "Xogo non atopado";
    public string GameExeNotFoundMessage => "Non se atopou o executable do xogo. Intenta reinstalalo.";
    public string HashMismatchTitle => "Erro de integridade";
    public string HashMismatchMessage => "O ficheiro descargado está danado ou foi modificado. Por favor, téntao de novo. Se o problema persiste, abre unha issue no repositorio de GitHub do launcher.";
    public string WelcomeDialogTitle => "Benvido ao Lostie Launcher!";
    public string WelcomeDialogDescription => "Descarga, actualiza e xoga os teus xogos favoritos nun só lugar. Simple, rápido e sen complicacións.\n\nSen contas, analíticas nin rastrexo. Ao usar o lanzador realízanse peticións aos nosos servidores (incluíndo a clave se descargas unha versión especial) e a Twitch para comprobar se a canle está en directo, onde cada servizo recibe os datos técnicos de conexión como o teu enderezo IP. Os rexistros de diagnóstico gárdanse só no teu equipo durante un máximo de 6 meses.\n\nEste proxecto é opensource. Dúbidas sobre como funciona? Consulta o código fonte";
    public string WelcomeDialogContinue => "Continuar";
    public string RepositoryUrl => "https://github.com/jagobainda/LostieLauncher";
    public string SpecialVersionDialogTitle => "Cambiar a versión especial";
    public string SpecialVersionDialogDescription => "Ao cambiar a unha versión especial non se perde nada, funciona como unha actualización normal.";
    public string SpecialVersionDialogKeyLabel => "Clave de versión especial";
    public string BtnConfirm => "Confirmar";
    public string DownloadKeyNotFoundTitle => "Clave non atopada";
    public string DownloadKeyNotFoundMessage => "Non se atopou ningunha versión especial con esta clave. Comproba a clave e téntao de novo.";
    public string DownloadKeyMismatchTitle => "Clave incorrecta";
    public string DownloadKeyMismatchMessage => "A clave non corresponde a este xogo.";
    public string TooltipSwitchSpecialVersion => "Cambiar a versión especial";
    public string SpecialVersionBusyMessage => "Non se pode cambiar a unha versión especial mentres hai unha descarga en curso. Agarda a que remate e téntao de novo.";
    public string ServerActionsUnavailableTitle => "Servidor en mantemento";
    public string ServerActionsUnavailableMessage => "O servidor está en mantemento. As descargas, actualizacións e versións especiais volverán cando remate.";
    public string OfflineModeLabel => "Modo offline";
    public string ServerMaintenanceNotificationTitle => "Servidor en mantemento";
    public string ServerMaintenanceNotificationMessage => "O launcher está en modo offline. Podes seguir vendo os teus xogos instalados; as descargas e actualizacións reactivaranse automaticamente cando volva o servizo.";
    public string HomeContentUnavailable => "Non se puido cargar o contido";
    public string ContentOutOfDateLabel => "Contido desactualizado";
    public string ContentOutOfDateMessage => "Non se puido conectar co servidor. Amósase o último contido coñecido, que pode estar desactualizado.";
    public string SettingsGamesStoredIn => "Os xogos gárdanse en:";
    public string SettingsOneDriveWarning => "Esta carpeta sincronízaa OneDrive: os xogos ocuparán o teu almacenamento na nube e poden fallar ao abrirse sen conexión. É mellor escoller outra localización.";
    public string OneDriveWarningTitle => "Carpeta sincronizada con OneDrive";
    public string OneDriveWarningMessage => "Esta carpeta sincronízaa OneDrive:\n\n{0}\n\nCada xogo ocupa varios xigas, así que se subirían ao teu almacenamento na nube, a sincronización competiría coas instalacións e os ficheiros poderían quedar só en liña e non abrirse sen conexión.\n\nQueres usala de todos os xeitos?";
    public string DownloadDirNotUsableTitle => "Carpeta de descargas non válida";
    public string DownloadDirNotUsableMessage => "O launcher non pode usar esta carpeta:\n\n{0}\n\nA comprobación fallou ao {1}.\n\nEscolle outra carpeta en Axustes.";
    public string DownloadDirStepCreate => "crear a carpeta";
    public string DownloadDirStepWrite => "escribir un ficheiro de proba";
    public string DownloadDirStepRename => "renomear un ficheiro de proba (a carpeta permite escribir, pero non renomear nin borrar)";
}

public class Por : IStrings
{
    public string TitleHome => "Início";
    public string TitleGames => "Meus Jogos";
    public string TitleLibrary => "Biblioteca";
    public string TitleSettings => "Configurações";
    public string TitleFaqs => "Perguntas frequentes";
    public string FaqsSearchPlaceholder => "Pesquisar nas perguntas e respostas...";
    public string FaqsNoResults => "Sem resultados para sua pesquisa";
    public string BtnOk => "OK";
    public string BtnYes => "Sim";
    public string BtnNo => "Não";
    public string BtnRetry => "Tentar novamente";
    public string BtnDownload => "Baixar";
    public string BtnDownloaded => "Baixado";
    public string BtnPause => "Pausar";
    public string BtnResume => "Retomar";
    public string BtnUpdate => "Atualizar";
    public string BtnPlay => "Jogar";
    public string TooltipOpenFolder => "Abrir pasta do jogo";
    public string TooltipOpenHelp => "Abrir pasta de ajuda";
    public string TooltipUninstall => "Desinstalar jogo";
    public string TooltipRefresh => "Atualizar";
    public string TooltipMinimize => "Minimizar";
    public string TooltipClose => "Fechar";
    public string TooltipClearFaqSearch => "Limpar a pesquisa";
    public string TooltipOpenSavedGames => "Abrir pasta de jogos salvos";
    public string FolderNotFoundTitle => "Pasta não encontrada";
    public string FolderNotFoundMessage => "A pasta do jogo não foi encontrada. Deseja reinstalar os arquivos?";
    public string UninstallConfirmTitle => "Desinstalar jogo";
    public string UninstallConfirmMessage => "Tem certeza que deseja desinstalar {0}? Seus saves e o registro de tempo de jogo não serão perdidos.";
    public string UninstallNotFoundTitle => "Arquivos não encontrados";
    public string UninstallNotFoundMessage => "Os arquivos do jogo não foram encontrados, mas o registro foi limpo da lista.";
    public string UninstallErrorTitle => "Erro ao desinstalar";
    public string UninstallErrorMessage => "Não foi possível apagar todos os arquivos de {0}. O jogo foi removido da sua lista, mas isto ainda está no disco:\n\n{1}\n\nDeseja abrir a localização para apagá-lo manualmente?";
    public string UninstallErrorSeveralMessage => "Não foi possível apagar todos os arquivos de {0}. O jogo foi removido da sua lista, mas {2} itens ainda estão no disco, dentro de:\n\n{1}\n\nDeseja abrir essa localização para apagá-los manualmente?";
    public string UninstallRegistryErrorMessage => "Não foi possível atualizar o registro local para remover {0} da sua lista. Verifique as permissões da pasta de downloads e tente novamente.";
    public string UninstallBlockedTitle => "Não foi possível desinstalar";
    public string UninstallBlockedMessage => "Não foi possível apagar nenhum arquivo de {0}, portanto ele continua instalado e na sua lista. Algo o está bloqueando:\n\n{1}\n\nFeche os programas que possam estar usando-o e tente novamente. Deseja abrir a localização?";
    public string UninstallGameRunningTitle => "O jogo está aberto";
    public string UninstallGameRunningMessage => "Feche {0} antes de desinstalá-lo.";
    public string UninstallMaybeRunningMessage => "Parece que {0} está em uso por outro programa (o próprio jogo, um antivírus ou o explorador de arquivos). Se desinstalar agora, alguns arquivos podem não ser apagados. Deseja continuar mesmo assim?";
    public string UpdateGameRunningMessage => "Feche {0} antes de atualizá-lo.";
    public string UpdateMaybeRunningMessage => "Parece que {0} está em uso por outro programa (o próprio jogo, um antivírus ou o explorador de arquivos). Se atualizar agora, a instalação pode falhar. Deseja continuar mesmo assim?";
    public string SwitchSpecialVersionGameRunningMessage => "Feche {0} antes de mudar para uma versão especial.";
    public string SwitchSpecialVersionMaybeRunningMessage => "Parece que {0} está em uso por outro programa (o próprio jogo, um antivírus ou o explorador de arquivos). Se mudar de versão agora, a instalação pode falhar. Deseja continuar mesmo assim?";
    public string UpdateAvailableTitle => "Atualização disponível";
    public string UpdateAvailableMessage => "Nova versão {0} disponível. Reiniciar para atualizar?";
    public string UpdateRequiredMessage => "A versão {0} é obrigatória para continuar usando o launcher. Ela será instalada e o launcher será reiniciado ao confirmar.";
    public string SettingsGeneral => "Geral";
    public string SettingsAppearance => "Aparência";
    public string SettingsStartWithWindows => "Iniciar com o Windows";
    public string SettingsStartMinimized => "Iniciar minimizado";
    public string SettingsAutoUpdate => "Atualizações automáticas";
    public string SettingsLanguage => "Idioma";
    public string SettingsDownloadDir => "Diretório de downloads";
    public string SettingsTheme => "Tema";
    public string BtnBrowse => "Procurar...";
    public string SettingsCheckForUpdates => "Verificar atualizações do launcher";
    public string UpToDateTitle => "Sem atualizações";
    public string UpToDateMessage => "Você já tem a versão mais recente do launcher.";
    public string UpdateCheckBusyTitle => "Download em andamento";
    public string UpdateCheckBusyMessage => "Não é possível verificar atualizações enquanto há um download em andamento. Aguarde a conclusão e tente novamente.";
    public string UpdateCheckFailedTitle => "Falha ao verificar atualizações";
    public string UpdateCheckFailedMessage => "Não foi possível verificar atualizações. Verifique sua conexão e tente novamente mais tarde.";
    public string ChangeDownloadDirTitle => "Alterar diretório de downloads";
    public string ChangeDownloadDirMessage => "Se você tiver jogos instalados, precisará movê-los manualmente para o novo caminho ou o launcher não os reconhecerá. Deseja continuar?";
    public string ChangeDownloadDirBusyMessage => "Não é possível alterar o diretório de downloads enquanto há um download em andamento ou pausado. Aguarde a conclusão ou cancele-o e tente novamente.";
    public string TrayOpen => "Abrir";
    public string TrayExit => "Sair";
    public string ExitWarningTitle => "Sair do launcher";
    public string ExitWarningDownloadMessage => "Há um download em andamento. Se sair agora ele será interrompido, mas poderá retomá-lo na próxima vez que abrir o launcher. Tem certeza que deseja sair?";
    public string ExitWarningGameMessage => "Você tem um jogo aberto. Se sair agora o tempo jogado desta sessão não será salvo. Tem certeza que deseja sair?";
    public string ExitWarningBothMessage => "Há um download em andamento e um jogo aberto. O download será interrompido (poderá retomá-lo mais tarde) e o tempo jogado desta sessão não será salvo. Tem certeza que deseja sair?";
    public string LibraryNoContent => "Não disponível";
    public string GamesNoContent => "Nenhum jogo instalado";
    public string GamesGoToLibrary => "Ir à biblioteca";
    public string HomeNews => "Novidades";
    public string HomeNotifications => "Notificações";
    public string HomeNoContent => "Sem conteúdo";
    public string DownloadDialogTitle => "Confirmar download";
    public string DownloadDialogPath => "Caminho de download";
    public string DownloadDialogGameSize => "Tamanho";
    public string DownloadDialogFreeSpace => "Espaço livre";
    public string DownloadDialogViewPage => "Ver página do jogo";
    public string DownloadDialogNoDescription => "Sem descrição disponível.";
    public string DownloadDialogKey => "Chave para versões especiais (opcional)";
    public string ShowKey => "Mostrar chave";
    public string HideKey => "Ocultar chave";
    public string DownloadKeyInvalidMessage => "O formato da chave é inválido. Deve seguir o formato XXXX-XXXX-XXXX-XXXX-XXXX.";
    public string DownloadErrorTitle => "Falha no download";
    public string DownloadErrorMessage => "O download não pôde ser concluído. Por favor, tente mais tarde. Se o problema persistir, abra uma issue no repositório do launcher no GitHub.";
    public string InstallationErrorTitle => "Falha na instalação";
    public string InstallationErrorMessage => "Não foi possível instalar o jogo. Por favor, tente novamente. Se o problema persistir, abra uma issue no repositório do launcher no GitHub.";
    public string DownloadPermissionDeniedTitle => "Permissões insuficientes";
    public string DownloadPermissionDeniedMessage => "O launcher não tem permissão para instalar o jogo no caminho de download escolhido. Tente mudar para outro caminho em Configurações.";
    public string BtnCancel => "Cancelar";
    public string CancelDownloadConfirmTitle => "Cancelar download";
    public string CancelDownloadConfirmMessage => "Tem certeza que deseja cancelar o download? Os arquivos parcialmente baixados serão excluídos.";
    public string StatusExtracting => "Descomprimindo...";
    public string StatusVerifying => "Verificando integridade...";
    public string StatusUninstalling => "Desinstalando...";
    public string GameExeNotFoundTitle => "Jogo não encontrado";
    public string GameExeNotFoundMessage => "O executável do jogo não foi encontrado. Tente reinstalá-lo.";
    public string HashMismatchTitle => "Erro de integridade";
    public string HashMismatchMessage => "O arquivo baixado está corrompido ou foi modificado. Por favor, tente novamente. Se o problema persistir, abra uma issue no repositório do launcher no GitHub.";
    public string WelcomeDialogTitle => "Bem-vindo ao Lostie Launcher!";
    public string WelcomeDialogDescription => "Baixe, atualize e jogue seus jogos favoritos em um único lugar. Simples, rápido e sem complicações.\n\nSem contas, análises nem rastreamento. Ao usar o launcher, são feitas solicitações aos nossos servidores (incluindo a chave ao baixar uma versão especial) e à Twitch para verificar se o canal está ao vivo, onde cada serviço recebe os dados técnicos de conexão, como o seu endereço IP. Os registros de diagnóstico ficam salvos apenas no seu computador por no máximo 6 meses.\n\nEste projeto é open source. Dúvidas sobre como funciona? Consulte o código-fonte";
    public string WelcomeDialogContinue => "Continuar";
    public string RepositoryUrl => "https://github.com/jagobainda/LostieLauncher";
    public string SpecialVersionDialogTitle => "Mudar para versão especial";
    public string SpecialVersionDialogDescription => "Ao mudar para uma versão especial não se perde nada, funciona como uma atualização normal.";
    public string SpecialVersionDialogKeyLabel => "Chave de versão especial";
    public string BtnConfirm => "Confirmar";
    public string DownloadKeyNotFoundTitle => "Chave não encontrada";
    public string DownloadKeyNotFoundMessage => "Não foi encontrada nenhuma versão especial com esta chave. Verifique a chave e tente novamente.";
    public string DownloadKeyMismatchTitle => "Chave incorreta";
    public string DownloadKeyMismatchMessage => "A chave não corresponde a este jogo.";
    public string TooltipSwitchSpecialVersion => "Mudar para versão especial";
    public string SpecialVersionBusyMessage => "Não é possível mudar para uma versão especial enquanto há um download em andamento. Aguarde a conclusão e tente novamente.";
    public string ServerActionsUnavailableTitle => "Servidor em manutenção";
    public string ServerActionsUnavailableMessage => "O servidor está em manutenção. Downloads, atualizações e versões especiais voltarão assim que terminar.";
    public string OfflineModeLabel => "Modo offline";
    public string ServerMaintenanceNotificationTitle => "Servidor em manutenção";
    public string ServerMaintenanceNotificationMessage => "O launcher está em modo offline. Você pode continuar vendo seus jogos instalados; downloads e atualizações serão reativados automaticamente quando o serviço voltar.";
    public string HomeContentUnavailable => "Não foi possível carregar o conteúdo";
    public string ContentOutOfDateLabel => "Conteúdo desatualizado";
    public string ContentOutOfDateMessage => "Não foi possível ligar ao servidor. A mostrar o último conteúdo conhecido, que pode estar desatualizado.";
    public string SettingsGamesStoredIn => "Os jogos são guardados em:";
    public string SettingsOneDriveWarning => "Esta pasta é sincronizada pelo OneDrive: os jogos vão ocupar o teu armazenamento na nuvem e podem falhar ao abrir sem ligação. É melhor escolher outra localização.";
    public string OneDriveWarningTitle => "Pasta sincronizada com o OneDrive";
    public string OneDriveWarningMessage => "Esta pasta é sincronizada pelo OneDrive:\n\n{0}\n\nCada jogo ocupa vários gigabytes, por isso seriam enviados para o teu armazenamento na nuvem, a sincronização competiria com as instalações e os ficheiros podem ficar apenas online e não abrir sem ligação.\n\nQueres usá-la mesmo assim?";
    public string DownloadDirNotUsableTitle => "Pasta de downloads inválida";
    public string DownloadDirNotUsableMessage => "O launcher não pode usar esta pasta:\n\n{0}\n\nA verificação falhou ao {1}.\n\nEscolhe outra pasta em Configurações.";
    public string DownloadDirStepCreate => "criar a pasta";
    public string DownloadDirStepWrite => "escrever um ficheiro de teste";
    public string DownloadDirStepRename => "mudar o nome de um ficheiro de teste (a pasta permite escrever, mas não mudar o nome nem apagar)";
}

public class Val : IStrings
{
    public string TitleHome => "Inici";
    public string TitleGames => "Els meus jocs";
    public string TitleLibrary => "Biblioteca";
    public string TitleSettings => "Ajustos";
    public string TitleFaqs => "Preguntes freqüents";
    public string FaqsSearchPlaceholder => "Busca en les preguntes i respostes...";
    public string FaqsNoResults => "Sense resultats per a la teua cerca";
    public string BtnOk => "Acceptar";
    public string BtnYes => "Sí";
    public string BtnNo => "No";
    public string BtnRetry => "Reintentar";
    public string BtnDownload => "Descarregar";
    public string BtnDownloaded => "Descarregat";
    public string BtnPause => "Pausar";
    public string BtnResume => "Reprendre";
    public string BtnUpdate => "Actualitzar";
    public string BtnPlay => "Jugar";
    public string TooltipOpenFolder => "Obrir carpeta del joc";
    public string TooltipOpenHelp => "Obrir carpeta d'ajuda";
    public string TooltipUninstall => "Desinstal·lar joc";
    public string TooltipRefresh => "Actualitzar";
    public string TooltipMinimize => "Minimitzar";
    public string TooltipClose => "Tancar";
    public string TooltipClearFaqSearch => "Esborrar la busca";
    public string TooltipOpenSavedGames => "Obrir carpeta de partides guardades";
    public string FolderNotFoundTitle => "Carpeta no trobada";
    public string FolderNotFoundMessage => "La carpeta del joc no s'ha trobat. Vols reinstal·lar els fitxers?";
    public string UninstallConfirmTitle => "Desinstal·lar joc";
    public string UninstallConfirmMessage => "Estàs segur que vols desinstal·lar {0}? Les teues partides guardades i el registre de temps jugat no es perdran.";
    public string UninstallNotFoundTitle => "Fitxers no trobats";
    public string UninstallNotFoundMessage => "No s'han trobat els fitxers del joc, però s'ha netejat el registre de la llista.";
    public string UninstallErrorTitle => "Error en desinstal·lar";
    public string UninstallErrorMessage => "No s'han pogut esborrar tots els fitxers de {0}. El joc s'ha tret de la teua llista, però queda això en el disc:\n\n{1}\n\nVols obrir la seua ubicació per a esborrar-ho a mà?";
    public string UninstallErrorSeveralMessage => "No s'han pogut esborrar tots els fitxers de {0}. El joc s'ha tret de la teua llista, però queden {2} elements en el disc, dins de:\n\n{1}\n\nVols obrir eixa ubicació per a esborrar-los a mà?";
    public string UninstallRegistryErrorMessage => "No s'ha pogut actualitzar el registre local per a traure {0} de la teua llista. Comprova els permisos de la carpeta de descàrregues i torna-ho a provar.";
    public string UninstallBlockedTitle => "No s'ha pogut desinstal·lar";
    public string UninstallBlockedMessage => "No s'ha pogut esborrar cap fitxer de {0}, així que continua instal·lat i en la teua llista. Alguna cosa el bloqueja:\n\n{1}\n\nTanca els programes que el puguen estar utilitzant i torna-ho a provar. Vols obrir la seua ubicació?";
    public string UninstallGameRunningTitle => "El joc està obert";
    public string UninstallGameRunningMessage => "Tanca {0} abans de desinstal·lar-lo.";
    public string UninstallMaybeRunningMessage => "Pareix que {0} està en ús per un altre programa (el mateix joc, un antivirus o l'explorador de fitxers). Si el desinstal·les ara, pot ser que queden fitxers sense esborrar. Vols continuar igualment?";
    public string UpdateGameRunningMessage => "Tanca {0} abans d'actualitzar-lo.";
    public string UpdateMaybeRunningMessage => "Pareix que {0} està en ús per un altre programa (el mateix joc, un antivirus o l'explorador de fitxers). Si l'actualitzes ara, la instal·lació pot fallar. Vols continuar igualment?";
    public string SwitchSpecialVersionGameRunningMessage => "Tanca {0} abans de canviar a una versió especial.";
    public string SwitchSpecialVersionMaybeRunningMessage => "Pareix que {0} està en ús per un altre programa (el mateix joc, un antivirus o l'explorador de fitxers). Si canvies de versió ara, la instal·lació pot fallar. Vols continuar igualment?";
    public string UpdateAvailableTitle => "Actualització disponible";
    public string UpdateAvailableMessage => "Nova versió {0} disponible. Reiniciar per a actualitzar?";
    public string UpdateRequiredMessage => "La versió {0} és obligatòria per a continuar utilitzant el launcher. S'instal·larà i el launcher es reiniciarà en acceptar.";
    public string SettingsGeneral => "General";
    public string SettingsAppearance => "Aparença";
    public string SettingsStartWithWindows => "Iniciar amb Windows";
    public string SettingsStartMinimized => "Iniciar minimitzat";
    public string SettingsAutoUpdate => "Actualitzacions automàtiques";
    public string SettingsLanguage => "Idioma";
    public string SettingsDownloadDir => "Directori de descàrregues";
    public string SettingsTheme => "Tema";
    public string BtnBrowse => "Explorar...";
    public string SettingsCheckForUpdates => "Buscar actualitzacions del launcher";
    public string UpToDateTitle => "Sense actualitzacions";
    public string UpToDateMessage => "Ja tens l'última versió del launcher.";
    public string UpdateCheckBusyTitle => "Descàrrega en curs";
    public string UpdateCheckBusyMessage => "No es poden buscar actualitzacions mentre hi ha una descàrrega en curs. Espera que acabi i torna-ho a provar.";
    public string UpdateCheckFailedTitle => "Error en cercar actualitzacions";
    public string UpdateCheckFailedMessage => "No s'ha pogut comprovar si hi ha actualitzacions. Revisa la connexió i torna-ho a provar més tard.";
    public string ChangeDownloadDirTitle => "Canviar directori de descàrregues";
    public string ChangeDownloadDirMessage => "Si tens jocs instal·lats, hauràs de moure'ls manualment a la nova ruta o el launcher no els reconeixerà. Vols continuar?";
    public string ChangeDownloadDirBusyMessage => "No es pot canviar el directori de descàrregues mentre hi ha una descàrrega en curs o en pausa. Espera que acabe o cancel·la-la i torna-ho a provar.";
    public string TrayOpen => "Obrir";
    public string TrayExit => "Eixir";
    public string ExitWarningTitle => "Eixir del launcher";
    public string ExitWarningDownloadMessage => "Hi ha una descàrrega en curs. Si ixes ara s'aturarà, però la podràs reprendre la pròxima vegada que òbrigues el launcher. Estàs segur que vols eixir?";
    public string ExitWarningGameMessage => "Tens un joc obert. Si ixes ara no es guardarà el temps jugat d'esta sessió. Estàs segur que vols eixir?";
    public string ExitWarningBothMessage => "Hi ha una descàrrega en curs i un joc obert. La descàrrega s'aturarà (la podràs reprendre més tard) i no es guardarà el temps jugat d'esta sessió. Estàs segur que vols eixir?";
    public string LibraryNoContent => "No disponible";
    public string GamesNoContent => "No tens cap joc instal·lat";
    public string GamesGoToLibrary => "Anar a la biblioteca";
    public string HomeNews => "Novetats";
    public string HomeNotifications => "Notificacions";
    public string HomeNoContent => "Sense contingut";
    public string DownloadDialogTitle => "Confirmar descàrrega";
    public string DownloadDialogPath => "Ruta de descàrrega";
    public string DownloadDialogGameSize => "Grandària";
    public string DownloadDialogFreeSpace => "Espai lliure";
    public string DownloadDialogViewPage => "Veure pàgina del joc";
    public string DownloadDialogNoDescription => "Sense descripció disponible.";
    public string DownloadDialogKey => "Clau per a versions especials (opcional)";
    public string ShowKey => "Mostrar clau";
    public string HideKey => "Ocultar clau";
    public string DownloadKeyInvalidMessage => "El format de la clau no és vàlid. Ha de tindre el format XXXX-XXXX-XXXX-XXXX-XXXX.";
    public string DownloadErrorTitle => "Ha fallat la descàrrega";
    public string DownloadErrorMessage => "No s'ha pogut completar la descàrrega. Si us plau, intenta-ho més tard. Si el problema persisteix, obri un issue en el repositori de GitHub del launcher.";
    public string InstallationErrorTitle => "Ha fallat la instal·lació";
    public string InstallationErrorMessage => "No s'ha pogut instal·lar el joc. Si us plau, intenta-ho de nou. Si el problema persisteix, obri un issue en el repositori de GitHub del launcher.";
    public string DownloadPermissionDeniedTitle => "Permisos insuficients";
    public string DownloadPermissionDeniedMessage => "El launcher no té permisos per a instal·lar el joc en la ruta de descàrrega triada. Prova a canviar a una altra ruta en Ajustos.";
    public string BtnCancel => "Cancel·lar";
    public string CancelDownloadConfirmTitle => "Cancel·lar descàrrega";
    public string CancelDownloadConfirmMessage => "Estàs segur que vols cancel·lar la descàrrega? Els fitxers descarregats parcialment seran eliminats.";
    public string StatusExtracting => "Descomprimint...";
    public string StatusVerifying => "Comprovant integritat...";
    public string StatusUninstalling => "Desinstal·lant...";
    public string GameExeNotFoundTitle => "Joc no trobat";
    public string GameExeNotFoundMessage => "No s'ha trobat l'executable del joc. Prova a reinstal·lar-lo.";
    public string HashMismatchTitle => "Error d'integritat";
    public string HashMismatchMessage => "El fitxer descarregat està danyat o ha sigut modificat. Si us plau, intenta-ho de nou. Si el problema persisteix, obri un issue en el repositori de GitHub del launcher.";
    public string WelcomeDialogTitle => "Benvingut al Lostie Launcher!";
    public string WelcomeDialogDescription => "Descarrega, actualitza i juga els teus jocs favorits en un sol lloc. Simple, ràpid i sense complicacions.\n\nSense comptes, analítiques ni seguiment. En utilitzar el llançador es fan peticions als nostres servidors (incloent-hi la clau si descarregues una versió especial) i a Twitch per a comprovar si el canal està en directe, on cada servici rep les dades tècniques de connexió com la teua adreça IP. Els registres de diagnòstic es guarden només en el teu equip durant un màxim de 6 mesos.\n\nEst projecte és opensource. Dubtes sobre com funciona? Consulta el codi font";
    public string WelcomeDialogContinue => "Continuar";
    public string RepositoryUrl => "https://github.com/jagobainda/LostieLauncher";
    public string SpecialVersionDialogTitle => "Canviar a versió especial";
    public string SpecialVersionDialogDescription => "En canviar a una versió especial no es perd res, funciona com una actualització normal.";
    public string SpecialVersionDialogKeyLabel => "Clau de versió especial";
    public string BtnConfirm => "Confirmar";
    public string DownloadKeyNotFoundTitle => "Clau no trobada";
    public string DownloadKeyNotFoundMessage => "No s'ha trobat cap versió especial amb esta clau. Comprova la clau i torna-ho a intentar.";
    public string DownloadKeyMismatchTitle => "Clau incorrecta";
    public string DownloadKeyMismatchMessage => "La clau no correspon a este joc.";
    public string TooltipSwitchSpecialVersion => "Canviar a versió especial";
    public string SpecialVersionBusyMessage => "No es pot canviar a una versió especial mentre hi ha una descàrrega en curs. Espera que acabe i torna-ho a provar.";
    public string ServerActionsUnavailableTitle => "Servidor en manteniment";
    public string ServerActionsUnavailableMessage => "El servidor està en manteniment. Les descàrregues, actualitzacions i versions especials tornaran quan acabe.";
    public string OfflineModeLabel => "Mode offline";
    public string ServerMaintenanceNotificationTitle => "Servidor en manteniment";
    public string ServerMaintenanceNotificationMessage => "El launcher està en mode offline. Pots continuar veient els jocs instal·lats; les descàrregues i actualitzacions es reactivaran automàticament quan torne el servei.";
    public string HomeContentUnavailable => "No s'ha pogut carregar el contingut";
    public string ContentOutOfDateLabel => "Contingut desactualitzat";
    public string ContentOutOfDateMessage => "No s'ha pogut connectar amb el servidor. Es mostra l'últim contingut conegut, que pot estar desactualitzat.";
    public string SettingsGamesStoredIn => "Els jocs es guarden en:";
    public string SettingsOneDriveWarning => "Esta carpeta la sincronitza OneDrive: els jocs ocuparan el teu emmagatzematge en el núvol i poden fallar en obrir-se sense connexió. És millor triar una altra ubicació.";
    public string OneDriveWarningTitle => "Carpeta sincronitzada amb OneDrive";
    public string OneDriveWarningMessage => "Esta carpeta la sincronitza OneDrive:\n\n{0}\n\nCada joc ocupa diversos gigues, així que es pujarien al teu emmagatzematge en el núvol, la sincronització competiria amb les instal·lacions i els fitxers es podrien quedar només en línia i no obrir-se sense connexió.\n\nVols utilitzar-la igualment?";
    public string DownloadDirNotUsableTitle => "Carpeta de descàrregues no vàlida";
    public string DownloadDirNotUsableMessage => "El launcher no pot utilitzar esta carpeta:\n\n{0}\n\nLa comprovació ha fallat en {1}.\n\nTria una altra carpeta en Ajustos.";
    public string DownloadDirStepCreate => "crear la carpeta";
    public string DownloadDirStepWrite => "escriure un fitxer de prova";
    public string DownloadDirStepRename => "reanomenar un fitxer de prova (la carpeta permet escriure, però no reanomenar ni esborrar)";
}

public class Fra : IStrings
{
    public string TitleHome => "Accueil";
    public string TitleGames => "Mes jeux";
    public string TitleLibrary => "Bibliothèque";
    public string TitleSettings => "Paramètres";
    public string TitleFaqs => "Questions fréquentes";
    public string FaqsSearchPlaceholder => "Rechercher dans les questions et réponses...";
    public string FaqsNoResults => "Aucun résultat pour votre recherche";
    public string BtnOk => "OK";
    public string BtnYes => "Oui";
    public string BtnNo => "Non";
    public string BtnRetry => "Réessayer";
    public string BtnDownload => "Télécharger";
    public string BtnDownloaded => "Téléchargé";
    public string BtnPause => "Pause";
    public string BtnResume => "Reprendre";
    public string BtnUpdate => "Mettre à jour";
    public string BtnPlay => "Jouer";
    public string TooltipOpenFolder => "Ouvrir le dossier du jeu";
    public string TooltipOpenHelp => "Ouvrir le dossier d'aide";
    public string TooltipUninstall => "Désinstaller le jeu";
    public string TooltipRefresh => "Actualiser";
    public string TooltipMinimize => "Réduire";
    public string TooltipClose => "Fermer";
    public string TooltipClearFaqSearch => "Effacer la recherche";
    public string TooltipOpenSavedGames => "Ouvrir le dossier des sauvegardes";
    public string FolderNotFoundTitle => "Dossier non trouvé";
    public string FolderNotFoundMessage => "Le dossier du jeu n'a pas été trouvé. Voulez-vous réinstaller les fichiers ?";
    public string UninstallConfirmTitle => "Désinstaller le jeu";
    public string UninstallConfirmMessage => "Êtes-vous sûr de vouloir désinstaller {0} ? Vos sauvegardes et le registre de temps de jeu ne seront pas perdus.";
    public string UninstallNotFoundTitle => "Fichiers non trouvés";
    public string UninstallNotFoundMessage => "Les fichiers du jeu n'ont pas été trouvés, mais l'entrée a été supprimée de la liste.";
    public string UninstallErrorTitle => "Erreur de désinstallation";
    public string UninstallErrorMessage => "Certains fichiers de {0} n'ont pas pu être supprimés. Le jeu a été retiré de votre liste, mais ceci reste sur le disque :\n\n{1}\n\nVoulez-vous ouvrir son emplacement pour le supprimer manuellement ?";
    public string UninstallErrorSeveralMessage => "Certains fichiers de {0} n'ont pas pu être supprimés. Le jeu a été retiré de votre liste, mais {2} éléments restent sur le disque, dans :\n\n{1}\n\nVoulez-vous ouvrir cet emplacement pour les supprimer manuellement ?";
    public string UninstallRegistryErrorMessage => "Impossible de mettre à jour le registre local pour retirer {0} de votre liste. Vérifiez les permissions du dossier de téléchargement et réessayez.";
    public string UninstallBlockedTitle => "Impossible de désinstaller";
    public string UninstallBlockedMessage => "Aucun fichier de {0} n'a pu être supprimé, il est donc toujours installé et dans votre liste. Quelque chose le bloque :\n\n{1}\n\nFermez les programmes qui pourraient l'utiliser et réessayez. Voulez-vous ouvrir son emplacement ?";
    public string UninstallGameRunningTitle => "Le jeu est en cours d'exécution";
    public string UninstallGameRunningMessage => "Fermez {0} avant de le désinstaller.";
    public string UninstallMaybeRunningMessage => "{0} semble être utilisé par un autre programme (le jeu lui-même, un antivirus ou l'explorateur de fichiers). Si vous le désinstallez maintenant, des fichiers pourraient rester. Voulez-vous continuer quand même ?";
    public string UpdateGameRunningMessage => "Fermez {0} avant de le mettre à jour.";
    public string UpdateMaybeRunningMessage => "{0} semble être utilisé par un autre programme (le jeu lui-même, un antivirus ou l'explorateur de fichiers). Si vous le mettez à jour maintenant, l'installation risque d'échouer. Voulez-vous continuer quand même ?";
    public string SwitchSpecialVersionGameRunningMessage => "Fermez {0} avant de passer à une version spéciale.";
    public string SwitchSpecialVersionMaybeRunningMessage => "{0} semble être utilisé par un autre programme (le jeu lui-même, un antivirus ou l'explorateur de fichiers). Si vous changez de version maintenant, l'installation risque d'échouer. Voulez-vous continuer quand même ?";
    public string UpdateAvailableTitle => "Mise à jour disponible";
    public string UpdateAvailableMessage => "Nouvelle version {0} disponible. Redémarrer pour mettre à jour ?";
    public string UpdateRequiredMessage => "La version {0} est obligatoire pour continuer à utiliser le launcher. Elle sera installée et le launcher redémarrera après validation.";
    public string SettingsGeneral => "Général";
    public string SettingsAppearance => "Apparence";
    public string SettingsStartWithWindows => "Démarrer avec Windows";
    public string SettingsStartMinimized => "Démarrer minimisé";
    public string SettingsAutoUpdate => "Mises à jour automatiques";
    public string SettingsLanguage => "Langue";
    public string SettingsDownloadDir => "Répertoire de téléchargement";
    public string SettingsTheme => "Thème";
    public string BtnBrowse => "Parcourir...";
    public string SettingsCheckForUpdates => "Vérifier les mises à jour du launcher";
    public string UpToDateTitle => "Aucune mise à jour";
    public string UpToDateMessage => "Vous avez déjà la dernière version du lanceur.";
    public string UpdateCheckBusyTitle => "Téléchargement en cours";
    public string UpdateCheckBusyMessage => "Impossible de vérifier les mises à jour pendant un téléchargement. Attendez la fin et réessayez.";
    public string UpdateCheckFailedTitle => "Échec de la vérification des mises à jour";
    public string UpdateCheckFailedMessage => "Impossible de vérifier les mises à jour. Vérifiez votre connexion et réessayez plus tard.";
    public string ChangeDownloadDirTitle => "Modifier le répertoire de téléchargement";
    public string ChangeDownloadDirMessage => "Si vous avez des jeux installés, vous devrez les déplacer manuellement vers le nouveau chemin ou le lanceur ne les reconnaîtra pas. Voulez-vous continuer ?";
    public string ChangeDownloadDirBusyMessage => "Impossible de modifier le répertoire de téléchargement pendant qu'un téléchargement est en cours ou en pause. Attendez la fin ou annulez-le et réessayez.";
    public string TrayOpen => "Ouvrir";
    public string TrayExit => "Quitter";
    public string ExitWarningTitle => "Quitter le launcher";
    public string ExitWarningDownloadMessage => "Un téléchargement est en cours. Si vous quittez maintenant, il s'arrêtera, mais vous pourrez le reprendre à la prochaine ouverture du launcher. Êtes-vous sûr de vouloir quitter ?";
    public string ExitWarningGameMessage => "Vous avez un jeu ouvert. Si vous quittez maintenant, le temps de jeu de cette session ne sera pas enregistré. Êtes-vous sûr de vouloir quitter ?";
    public string ExitWarningBothMessage => "Un téléchargement est en cours et un jeu est ouvert. Le téléchargement s'arrêtera (vous pourrez le reprendre plus tard) et le temps de jeu de cette session ne sera pas enregistré. Êtes-vous sûr de vouloir quitter ?";
    public string LibraryNoContent => "Non disponible";
    public string GamesNoContent => "Aucun jeu installé";
    public string GamesGoToLibrary => "Aller à la bibliothèque";
    public string HomeNews => "Actualités";
    public string HomeNotifications => "Notifications";
    public string HomeNoContent => "Aucun contenu";
    public string DownloadDialogTitle => "Confirmer le téléchargement";
    public string DownloadDialogPath => "Chemin de téléchargement";
    public string DownloadDialogGameSize => "Taille";
    public string DownloadDialogFreeSpace => "Espace libre";
    public string DownloadDialogViewPage => "Voir la page du jeu";
    public string DownloadDialogNoDescription => "Aucune description disponible.";
    public string DownloadDialogKey => "Clé pour les versions spéciales (optionnel)";
    public string ShowKey => "Afficher la clé";
    public string HideKey => "Masquer la clé";
    public string DownloadKeyInvalidMessage => "Le format de la clé est invalide. Il doit suivre le format XXXX-XXXX-XXXX-XXXX-XXXX.";
    public string DownloadErrorTitle => "Échec du téléchargement";
    public string DownloadErrorMessage => "Le téléchargement n'a pas pu être complété. Veuillez réessayer plus tard. Si le problème persiste, ouvrez une issue sur le dépôt GitHub du launcher.";
    public string InstallationErrorTitle => "Échec de l'installation";
    public string InstallationErrorMessage => "Le jeu n'a pas pu être installé. Veuillez réessayer. Si le problème persiste, ouvrez une issue sur le dépôt GitHub du launcher.";
    public string DownloadPermissionDeniedTitle => "Permissions insuffisantes";
    public string DownloadPermissionDeniedMessage => "Le launcher n'a pas la permission d'installer le jeu dans le chemin de téléchargement choisi. Essayez de changer de chemin dans les Paramètres.";
    public string BtnCancel => "Annuler";
    public string CancelDownloadConfirmTitle => "Annuler le téléchargement";
    public string CancelDownloadConfirmMessage => "Êtes-vous sûr de vouloir annuler le téléchargement ? Les fichiers partiellement téléchargés seront supprimés.";
    public string StatusExtracting => "Extraction en cours...";
    public string StatusVerifying => "Vérification de l'intégrité...";
    public string StatusUninstalling => "Désinstallation en cours...";
    public string GameExeNotFoundTitle => "Jeu non trouvé";
    public string GameExeNotFoundMessage => "L'exécutable du jeu est introuvable. Essayez de le réinstaller.";
    public string HashMismatchTitle => "Erreur d'intégrité";
    public string HashMismatchMessage => "Le fichier téléchargé est corrompu ou a été modifié. Veuillez réessayer. Si le problème persiste, ouvrez une issue sur le dépôt GitHub du launcher.";
    public string WelcomeDialogTitle => "Bienvenue dans Lostie Launcher !";
    public string WelcomeDialogDescription => "Téléchargez, mettez à jour et jouez à vos jeux préférés en un seul endroit. Simple, rapide et sans tracas.\n\nSans compte, ni analyse, ni suivi. L'utilisation du launcher envoie des requêtes à nos serveurs (y compris la clé si vous téléchargez une version spéciale) et à Twitch pour vérifier si la chaîne est en direct, où chaque service reçoit les données techniques de connexion telles que votre adresse IP. Les journaux de diagnostic sont conservés uniquement sur votre ordinateur pendant 6 mois maximum.\n\nCe projet est open source. Des questions sur le fonctionnement ? Consultez le code source";
    public string WelcomeDialogContinue => "Continuer";
    public string RepositoryUrl => "https://github.com/jagobainda/LostieLauncher";
    public string SpecialVersionDialogTitle => "Passer à la version spéciale";
    public string SpecialVersionDialogDescription => "En passant à une version spéciale, vous ne perdez rien, cela fonctionne comme une mise à jour normale.";
    public string SpecialVersionDialogKeyLabel => "Clé de version spéciale";
    public string BtnConfirm => "Confirmer";
    public string DownloadKeyNotFoundTitle => "Clé non trouvée";
    public string DownloadKeyNotFoundMessage => "Aucune version spéciale n'a été trouvée avec cette clé. Vérifiez la clé et réessayez.";
    public string DownloadKeyMismatchTitle => "Clé incorrecte";
    public string DownloadKeyMismatchMessage => "La clé ne correspond pas à ce jeu.";
    public string TooltipSwitchSpecialVersion => "Passer à la version spéciale";
    public string SpecialVersionBusyMessage => "Impossible de passer à une version spéciale pendant un téléchargement. Attendez la fin et réessayez.";
    public string ServerActionsUnavailableTitle => "Serveur en maintenance";
    public string ServerActionsUnavailableMessage => "Le serveur est en maintenance. Les téléchargements, mises à jour et versions spéciales reviendront dès que ce sera terminé.";
    public string OfflineModeLabel => "Mode hors ligne";
    public string ServerMaintenanceNotificationTitle => "Serveur en maintenance";
    public string ServerMaintenanceNotificationMessage => "Le launcher est en mode hors ligne. Vous pouvez continuer à voir vos jeux installés ; les téléchargements et mises à jour se réactiveront automatiquement au retour du service.";
    public string HomeContentUnavailable => "Le contenu n'a pas pu être chargé";
    public string ContentOutOfDateLabel => "Contenu peut-être obsolète";
    public string ContentOutOfDateMessage => "Le serveur est injoignable. Le dernier contenu connu est affiché ; il peut être obsolète.";
    public string SettingsGamesStoredIn => "Les jeux sont stockés dans :";
    public string SettingsOneDriveWarning => "Ce dossier est synchronisé par OneDrive : les jeux occuperont votre stockage cloud et peuvent ne pas démarrer hors ligne. Il vaut mieux choisir un autre emplacement.";
    public string OneDriveWarningTitle => "Dossier synchronisé par OneDrive";
    public string OneDriveWarningMessage => "Ce dossier est synchronisé par OneDrive :\n\n{0}\n\nChaque jeu pèse plusieurs gigaoctets ; ils seraient donc envoyés vers votre stockage cloud, la synchronisation entrerait en concurrence avec les installations et les fichiers pourraient rester en ligne uniquement et ne pas démarrer hors ligne.\n\nVoulez-vous l'utiliser quand même ?";
    public string DownloadDirNotUsableTitle => "Dossier de téléchargement invalide";
    public string DownloadDirNotUsableMessage => "Le launcher ne peut pas utiliser ce dossier :\n\n{0}\n\nLa vérification a échoué lors de {1}.\n\nChoisissez un autre dossier dans les Paramètres.";
    public string DownloadDirStepCreate => "la création du dossier";
    public string DownloadDirStepWrite => "l'écriture d'un fichier de test";
    public string DownloadDirStepRename => "le renommage d'un fichier de test (le dossier autorise l'écriture, mais pas le renommage ni la suppression)";
}
