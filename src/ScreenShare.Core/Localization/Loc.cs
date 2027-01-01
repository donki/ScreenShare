using System.Globalization;

namespace SocScreenShare.Localization;

/// <summary>
/// Textos en los cinco idiomas del catálogo: español, inglés, francés, italiano y portugués de Brasil
/// (constitución §7); los tres últimos van en Loc.French.cs, Loc.Italian.cs y Loc.Portuguese.cs.
/// Ningún texto visible va en el código ni en el
/// XAML: todo pasa por aquí. Si falta una clave en el idioma activo se usa el inglés, y nunca se
/// enseña la clave.
/// </summary>
public static partial class Loc
{
    /// <summary>Los idiomas de la interfaz, en el orden del selector.</summary>
    public static IReadOnlyList<string> Languages { get; } = ["es", "en", "fr", "it", "pt-BR"];

    /// <summary>El idioma de Windows si es uno de los cinco; si no, inglés.</summary>
    public static string SystemLanguage => Match(CultureInfo.CurrentUICulture.Name);

    public static string Language { get; private set; } = SystemLanguage;

    public static event Action? LanguageChanged;

    public static void Use(string language)
    {
        var lang = Match(language);
        if (lang == Language)
            return;
        Language = lang;
        LanguageChanged?.Invoke();
    }

    /// <summary>El idioma de la aplicación para un código de cultura: fr-CA es fr, cualquier pt es pt-BR y lo demás, inglés.</summary>
    public static string Match(string? culture) => culture?.Split('-', '_')[0].ToLowerInvariant() switch
    {
        "es" => "es",
        "fr" => "fr",
        "it" => "it",
        "pt" => "pt-BR",
        _ => "en",
    };

    public static bool IsSupported(string? language) => language is not null && Languages.Contains(language);

    public static string Get(string key) => Get(key, Language);

    /// <summary>El texto en un idioma concreto; si falta, en inglés, y nunca la clave.</summary>
    public static string Get(string key, string language)
    {
        var table = Table(language);
        return table.TryGetValue(key, out var value) ? value
            : English.TryGetValue(key, out var fallback) ? fallback
            : string.Empty;
    }

    public static string Format(string key, params object?[] args)
    {
        var text = Get(key);
        try
        {
            return string.Format(CultureInfo.CurrentCulture, text, args);
        }
        catch (FormatException)
        {
            return text;
        }
    }

    internal static IReadOnlyDictionary<string, string> Table(string language) => language switch
    {
        "es" => Spanish,
        "fr" => French,
        "it" => Italian,
        "pt-BR" => Portuguese,
        _ => English,
    };

    internal static IReadOnlyDictionary<string, string> EnglishTable => English;
    internal static IReadOnlyDictionary<string, string> SpanishTable => Spanish;

    private static readonly Dictionary<string, string> English = new()
    {
        ["AppTitle"] = "sOC ScreenShare",
        ["FilePrefix"] = "Recording",
        ["ModShift"] = "Shift",
        ["AboutDescription"] = "Records a screen, all of them or a window, with its sound, to an MP4 that is ready to share.",
        ["Publisher"] = "Socratic",
        ["Contact"] = "Contact",
        ["WriteAuthor"] = "Report an issue or an idea",
        ["ContactHint"] = "Suggestions, bugs and ideas: all of it gets read.",
        ["LanguageTitle"] = "Language",
        ["LanguageHint"] = "The language applies right away.",
        ["LanguageTooltip"] = "Change the language",
        ["Privacy"] = "Privacy",
        ["PrivacyText"] = "Everything stays on this PC: recordings go only to the folder you choose and the app keeps its settings in your user profile. It connects to nothing and uploads nothing. No account, no ads, no trackers, no analytics.",
        ["License"] = "License",
        ["LicenseText"] = "Free software under the MIT licence. It uses Windows itself, .NET, and two MIT libraries (NAudio and Vortice); see THIRD-PARTY-NOTICES.md.",
        ["LicenseLine"] = "MIT License · Copyright © 2026 Socratic",
        ["LegalTitle"] = "Legal notice",
        ["LegalText1"] = "This software is provided \"as is\", without warranty of any kind, express or implied.",
        ["LegalText2"] = "In no event shall the authors be liable for any claim, damages or other liability arising from the use of this software.",
        ["WarningText"] = "Record only what you are allowed to: other people's voices and screens may need their consent.",
        ["Close"] = "Close",
        ["Cancel"] = "Cancel",
        ["Save"] = "Save",
        ["Ok"] = "OK",
        ["Delete"] = "Remove",
        ["ErrorTitle"] = "It could not be done",
        ["ConfirmTitle"] = "Confirm",
        ["UnexpectedErrorTitle"] = "Something went wrong",
        ["UnexpectedErrorText"] = "Something unexpected happened, but the app is still open. The details are in {0}; send them with the report if it happens again.",
        ["ModeSandbox"] = "isolated test mode",

        // ventana principal
        ["ActionGuide"] = "Setup guide",
        ["ActionWhatsNew"] = "What's new",
        ["ActionAbout"] = "About",
        ["ActionRecord"] = "Record",
        ["ActionRecordTip"] = "Record ({0})",
        ["ActionPause"] = "Pause",
        ["ActionResume"] = "Resume",
        ["ActionStop"] = "Stop and save",
        ["ActionStopTip"] = "Stop and save ({0})",
        ["ActionPlay"] = "Play",
        ["ActionShowInFolder"] = "Show in its folder",
        ["ActionCopyFile"] = "Copy the file (to paste it in a chat, an email or a folder)",
        ["ActionRefresh"] = "Refresh the list",
        ["TargetTitle"] = "What to record",
        ["TargetMonitor"] = "One screen",
        ["TargetAll"] = "All screens",
        ["TargetWindow"] = "A window",
        ["MonitorPick"] = "Tap the screen to record:",
        ["MonitorItem"] = "Screen {0} · {1}",
        ["MonitorPrimary"] = "Screen {0} (main) · {1}",
        ["AllLabel"] = "The {0} screens side by side, as they are arranged: {1}.",
        ["WindowPick"] = "Choose the window:",
        ["WindowMinimized"] = "{0} · minimized (restore it to record it)",
        ["SoundTitle"] = "Sound",
        ["SystemAudioLabel"] = "Sound from this computer",
        ["AudioNone"] = "None",
        ["AudioAll"] = "Everything that plays on…",
        ["AudioApp"] = "Only one app",
        ["DeviceDefault"] = "Windows default",
        ["SystemVolume"] = "Volume of this sound",
        ["AppAudioUnsupported"] = "This version of Windows cannot record one app on its own (it needs Windows 11 or Windows 10 build 20348). Nothing else will be recorded instead: choose «Everything that plays on…» if you want the computer's sound.",
        ["WindowAudio"] = "Sound of the window (only its own)",
        ["WindowAudioHint"] = "Only what that app plays, including its helper processes (browsers play from them); not the rest of the computer.",
        ["MicLabel"] = "Microphone",
        ["MicVolume"] = "Microphone volume",
        ["Percent"] = "{0} %",
        ["SaveTitle"] = "Save",
        ["FolderLabel"] = "Folder for the videos",
        ["BrowseFolder"] = "Choose the folder",
        ["OpenFolder"] = "Open the folder",
        ["FolderSaved"] = "Folder saved.",
        ["QualityLabel"] = "Quality",
        ["QualityShare"] = "Best for sharing (light: up to 1080p, 30 fps, H.264)",
        ["QualityHigh"] = "High quality (up to 4K, 60 fps, larger file)",
        ["EstimateFormat"] = "{4} · {0}×{1} · {2} fps · about {3} MB per minute",
        ["EstimateNoWindow"] = "Choose a window to see its size.",
        ["EstimateUnknown"] = "No screen found.",
        ["ShowCursor"] = "Record the mouse pointer",
        ["LimitLabel"] = "Recording length (hours, minutes and seconds)",
        ["LimitNone"] = "No limit: it records until you stop it.",
        ["LimitHint"] = "It stops and saves by itself at {0}. Pauses do not count.",
        ["LimitHours"] = "Hours",
        ["LimitMinutes"] = "Minutes",
        ["LimitSeconds"] = "Seconds",
        ["NoticeLimitReached"] = "The chosen length has been reached: the recording has been stopped and saved.",
        ["HideWhileRecording"] = "Hide this window while recording (it stays next to the clock)",
        ["ShortcutsTitle"] = "Shortcuts and automatic recording",
        ["HotkeyStartLabel"] = "Start recording",
        ["HotkeyStopLabel"] = "Stop and save",
        ["HotkeyReset"] = "Back to the default shortcuts",
        ["HotkeyHint"] = "They work from anywhere, even with this window hidden. Click a box and press the new combination.",
        ["HotkeySaved"] = "Shortcuts saved.",
        ["HotkeyTaken"] = "Another app is already using {0}: choose another combination (the buttons and the icon next to the clock still work).",
        ["AutoRecordLabel"] = "Automatic recording",
        ["AutoRulesEdit"] = "Edit the automatic recording rules",
        ["AutoNoRules"] = "No rules yet: add the app (and, if you want, the window title) that should start a recording.",
        ["AutoSummary"] = "{0} of {1} rules active. When a matching window opens, it is recorded with its sound until it closes.",
        ["StartupLabel"] = "Start with Windows (next to the clock)",
        ["StartupHint"] = "So that the shortcuts and the automatic recording work from the start.",
        ["StartupUnavailable"] = "Only in the published version (a test build is never set to start with Windows).",
        ["StartupFailed"] = "Starting with Windows could not be changed.",
        ["LastTitle"] = "Last recording",
        ["LastInfo"] = "{0} MB · {1} · {2}×{3} · {4} fps · {5}",
        ["LastWithAudio"] = "with sound",
        ["LastNoAudio"] = "no sound",
        ["CopiedFile"] = "File copied: paste it wherever you want.",
        ["StatusStarting"] = "Starting…",
        ["StatusRecording"] = "Recording",
        ["StatusRecordingAuto"] = "Recording (automatic)",
        ["StatusPaused"] = "Paused",
        ["StatusStopping"] = "Saving the file…",
        ["StatusSaved"] = "Saved.",

        // reglas de grabación automática
        ["AutoRulesTitle"] = "Automatic recording",
        ["AutoRulesHint"] = "When a window of one of these apps opens, it is recorded. If the app opens another window while recording (a remote control program: from the list to the connection), the recording moves to it, in the same video.",
        ["RuleAdd"] = "Add a rule",
        ["RuleDelete"] = "Remove the rule",
        ["RuleDeleteConfirm"] = "Remove this rule?",
        ["RuleApp"] = "App (name of its program, without .exe)",
        ["RulePickApp"] = "Choose from the open apps",
        ["RuleBrowseExe"] = "Choose the program (.exe)",
        ["ExeFilter"] = "Programs",
        ["RuleTitle"] = "Window title (optional)",
        ["RuleTitleHint"] = "Empty: any window of the app. Use it to record only one screen of the app, such as a meeting window.",
        ["RuleContains"] = "contains",
        ["RuleRegex"] = "matches (regular expression)",
        ["RuleEnabled"] = "Active",
        ["RuleStopOnClose"] = "Stop and save when the window closes",
        ["RulePauseInBackground"] = "Pause while the app is minimized or behind another, and carry on when it comes back",
        ["RuleNoApp"] = "(no app)",
        ["RuleNoOpenApps"] = "No open windows",
        ["ErrRuleNoApp"] = "A rule has no app. Choose one from the open apps or its program (.exe).",
        ["ErrRuleBadRegex"] = "The title filter is not a valid regular expression. Fix it or choose «contains».",
        ["AutoStartedTitle"] = "Recording started",
        ["AutoStartedText"] = "Recording «{0}» automatically. It stops when the window closes.",
        ["AutoStoppedTitle"] = "Recording saved",
        ["AutoStoppedText"] = "{0} is in the folder for the videos.",

        // bandeja
        ["TrayRecording"] = "sOC ScreenShare · recording {0}",
        ["TrayPaused"] = "sOC ScreenShare · paused {0}",
        ["TrayWatching"] = "sOC ScreenShare · automatic recording on",
        ["TrayOpen"] = "Open",
        ["TrayExit"] = "Exit",
        ["TextCut"] = "Cut",
        ["TextCopy"] = "Copy",
        ["TextPaste"] = "Paste",
        ["TextSelectAll"] = "Select all",
        ["TrayAutoOn"] = "Turn on automatic recording",
        ["TrayAutoOff"] = "Turn off automatic recording",
        ["TrayStillRecording"] = "Still recording: stop it from here or with the shortcut.",
        ["TrayStillWatching"] = "Still here, waiting for the windows of the automatic recording. Exit from this icon.",

        // errores y avisos
        ["ErrFolderEmpty"] = "Choose a folder for the videos.",
        ["ErrFolderNotAbsolute"] = "«{0}» is not a full folder path (for example C:\\Users\\you\\Videos).",
        ["ErrFolderNotWritable"] = "The videos cannot be saved in «{0}»: it cannot be created or there is no permission to write. Choose another folder.",
        ["ErrNoWindowChosen"] = "Choose the window to record in the list (and make sure it is still open).",
        ["ErrWindowGone"] = "That window has closed. Choose another one.",
        ["ErrWindowMinimized"] = "The window is minimized: restore it and try again.",
        ["ErrWindowNotCapturable"] = "Windows does not allow recording that window. Record its screen instead.",
        ["ErrNoMonitor"] = "No screen found.",
        ["ErrTooLarge"] = "The screens together are too large to record as one. Record them one by one.",
        ["ErrCaptureUnsupported"] = "This version of Windows cannot record the screen (it needs Windows 10 version 2004 or later).",
        ["ErrNoEncoder"] = "This computer has no video encoder available (H.264). Install the media features of Windows (Windows N editions) and try again.",
        ["ErrStartFailed"] = "Recording could not start. The details are in {0}.",
        ["ErrFinalize"] = "The video file could not be closed properly. The details are in {0}.",
        ["ErrNothingRecorded"] = "Nothing was recorded (no picture arrived). Check that what you chose is visible and try again.",
        ["ErrOpen"] = "«{0}» could not be opened.",
        ["ErrCopy"] = "The file could not be copied: another app is using the clipboard. Try again.",
        ["ErrSaveSettings"] = "The settings could not be saved. The details are in {0}.",
        ["ErrHotkeyInvalid"] = "That combination cannot be used: use Ctrl, Alt or Shift with a letter, a number or F1-F24.",
        ["ErrHotkeyReserved"] = "Windows already uses that combination. Choose another one.",
        ["ErrHotkeySame"] = "Starting and stopping need different shortcuts.",
        ["NoticeSystemAudioFailed"] = "The computer's sound could not be recorded (the output device is not available): recording without it.",
        ["NoticeAppAudioFailed"] = "The sound of that app could not be recorded: recording without it.",
        ["NoticeAppAudioUnsupported"] = "This version of Windows cannot record one app on its own: recording without the computer's sound (nothing else is recorded instead).",
        ["NoticeAppNotRunning"] = "That app is not open: recording without its sound.",
        ["NoticeMicFailed"] = "The microphone could not be used (check it is connected and allowed in Settings → Privacy → Microphone): recording without it.",
        ["NoticeMicLost"] = "The microphone has been disconnected: the rest goes on recording.",
        ["NoticeSystemAudioLost"] = "The sound device has been disconnected: the rest goes on recording.",
        ["NoticeWindowClosed"] = "The window being recorded has closed: the recording has been saved.",
        ["NoticeMonitorGone"] = "The screen being recorded has been disconnected: the recording has been saved.",
        ["NoticeDiskFull"] = "The disk is full: the recording has been stopped and saved up to here.",
        ["NoticeRecordingFailed"] = "Something failed while recording: it has been stopped and saved up to here.",
        ["EncoderHardware"] = "graphics card encoder",
        ["EncoderSoftware"] = "Windows software encoder",

        // novedades, guía
        ["WhatsNewCurrent"] = "{0} (this version)",
        ["WhatsNewEmpty"] = "No notes for this version.",
        ["GuideTitle"] = "Setup guide",
        ["GuideStep"] = "Step {0} of {1}",
        ["GuideBack"] = "Back",
        ["GuideNext"] = "Next",
        ["GuideFinish"] = "Done",
        ["GuideDone"] = "Done",
        ["GuidePending"] = "Pending",
        ["GuideOptional"] = "Optional",
        ["GuideFolderTitle"] = "Where the videos go",
        ["GuideFolderText"] = "Each recording is saved as an MP4 named with the date and time in this folder. By default it is Videos\\ScreenShare.",
        ["GuideSoundTitle"] = "Sound of the computer",
        ["GuideSoundText"] = "To record what you hear, choose «Everything that plays on…» and the device (speakers, headphones or a screen with speakers), or «Only one app». When you record a window, only its own sound is recorded. Here you can check your sound devices in Windows.",
        ["GuideSoundAction"] = "Open sound settings",
        ["GuideMicTitle"] = "Microphone",
        ["GuideMicText"] = "To record your voice, turn on the microphone in the app. Windows must let desktop apps use it (Settings → Privacy → Microphone).",
        ["GuideMicAction"] = "Open microphone privacy",
        ["GuideAutoTitle"] = "Shortcuts and automatic recording",
        ["GuideAutoText"] = "Ctrl+Shift+F9 starts recording and Ctrl+Shift+F10 stops it, from anywhere (you can change them). With automatic recording, a window of the app you choose starts a recording by itself and saves it when it closes. For both to be always ready, start the app with Windows.",
        ["GuideAutoAction"] = "Start with Windows (on/off)",

        // línea de órdenes
        ["CliHelp"] =
            "sOC ScreenShare - records the screen to MP4 (H.264 + AAC).\n\n" +
            "Usage: sOCScreenShare.exe [options]\n\n" +
            "  --record <seconds>           record now, with the saved settings unless told otherwise\n" +
            "  --out <file.mp4>             where to save it (default: the saved folder, named with date and time)\n" +
            "  --target monitor|all|window  what to record   --monitor <n>   --window <part of the title>\n" +
            "  --quality share|high         --system-audio | --no-system-audio | --app <program> | --no-audio\n" +
            "  --resolution original|2160|1440|1080|720|480   --fps 15|24|30|60   --mbps <n>   --codec h264|hevc\n" +
            "  --rate cbr|vbr|quality   --quality-level 0-100   --audio-kbps 96|128|160|192   --audio-rate 44100|48000\n" +
            "  --channels mono|stereo       (any of these makes the quality custom)\n" +
            "  --mic | --no-mic\n" +
            "  --auto <program> [--title <text>] [--regex] [--timeout <s>]   wait for a window of that program, record it\n" +
            "                               with its own sound and stop when it closes\n" +
            "  --probe <file.mp4>           say what is inside an MP4 (and check it can be decoded)\n" +
            "  --tray                       start next to the clock, without the window\n" +
            "  --version | --help\n\n" +
            "Exit codes: 0 ok, 1 error, 2 invalid command.",
        ["CliBadSeconds"] = "--record needs the seconds to record (more than 0, up to 4 hours), for example --record 10.",
        ["CliBadValue"] = "Invalid value for {0}.",
        ["CliMissingValue"] = "{0} needs a value.",
        ["CliUnknownOption"] = "Unknown option: {0}.",
        ["CliWindowNotFound"] = "No open window has «{0}» in its title.",
        ["CliMonitorNotFound"] = "There is no screen {0}.",
        ["CliFileNotFound"] = "{0} does not exist.",
        ["CliRecording"] = "Recording {1} s to {0} ({2}, {3} fps, {4})…",
        ["CliDone"] = "Saved {0}: {1} MB, {2} s, {3} frames ({4} skipped).",
        ["CliProbeOk"] = "The MP4 is valid.",
        ["CliProbeBad"] = "The MP4 cannot be read properly.",
        ["CliAutoWaiting"] = "Waiting for a window of {0} with title {1}…",
        ["CliAutoStarted"] = "Recording «{0}» to {1}…",
        ["CliAutoTimeout"] = "No matching window opened in {0} s.",

        // calidad
        ["QualityCustom"] = "Custom",
        ["QualityEdit"] = "Quality settings (video and audio)",
        ["QualityTitle"] = "Quality",
        ["QualityPresetLabel"] = "Preset",
        ["QualityPresetHint"] = "The two presets fill in the options below; changing any of them makes it «Custom».",
        ["QualityVideo"] = "Video",
        ["QualityAudio"] = "Audio",
        ["ResolutionLabel"] = "Maximum resolution (never enlarged)",
        ["ResOriginal"] = "Original (as recorded)",
        ["FpsLabel"] = "Frames per second",
        ["FpsItem"] = "{0} fps",
        ["CodecLabel"] = "Codec",
        ["CodecH264"] = "H.264 (plays everywhere)",
        ["CodecHevc"] = "H.265/HEVC (half the size, not every device plays it)",
        ["CodecHevcMissing"] = "H.265/HEVC (not available on this computer)",
        ["CodecHevcHint"] = "This computer has no HEVC encoder (it comes with some graphics cards or with the HEVC extensions of Windows).",
        ["RateLabel"] = "Bitrate control",
        ["RateVbr"] = "Variable (VBR): best picture for the size",
        ["RateCbr"] = "Constant (CBR): size known in advance",
        ["RateQuality"] = "Constant quality: the size depends on what is recorded",
        ["RateHint"] = "If the encoder does not accept it, it records with its own and you are told.",
        ["BitrateAuto"] = "Automatic bitrate (from resolution and frames per second)",
        ["BitrateMbps"] = "Video bitrate (Mbit/s)",
        ["QualityLevelLabel"] = "Quality (0-100, constant quality only)",
        ["AudioKbpsLabel"] = "AAC bitrate",
        ["KbpsItem"] = "{0} kbit/s",
        ["KbpsUnsupported"] = "{0} kbit/s (not supported by the Windows AAC encoder)",
        ["AudioKbpsHint"] = "The Windows AAC encoder only accepts 96, 128, 160 and 192 kbit/s.",
        ["SampleRateLabel"] = "Sample rate",
        ["ChannelsLabel"] = "Channels",
        ["ChannelsMono"] = "Mono",
        ["ChannelsStereo"] = "Stereo",
        ["QualityEstimate"] = "{0}×{1} · {2} fps · {3} Mbit/s · about {4} MB per minute",
        ["QualityEstimateApprox"] = "{0}×{1} · {2} fps · about {4} MB per minute (approximate: it depends on what is recorded)",
        ["EstimateFormatApprox"] = "{5} · {0}×{1} · {2} fps · approximately {3} MB per minute (depends on what is recorded)",
        ["ErrMbps"] = "The video bitrate must be a number between {0} and {1} Mbit/s.",
        ["NoticeHevcUnavailable"] = "This computer has no HEVC encoder: recording in H.264.",
        ["NoticeHevcFailed"] = "The HEVC encoder did not accept these settings: recording in H.264.",
        ["NoticeRateControlIgnored"] = "The encoder does not accept the chosen bitrate control: it uses its own.",
        ["CliBadAudioKbps"] = "--audio-kbps: the Windows AAC encoder only accepts 96, 128, 160 or 192.",
    };

    private static readonly Dictionary<string, string> Spanish = new()
    {
        ["AppTitle"] = "sOC ScreenShare",
        ["FilePrefix"] = "Grabación",
        ["ModShift"] = "Mayús",
        ["AboutDescription"] = "Graba una pantalla, todas o una ventana, con su sonido, en un MP4 listo para compartir.",
        ["Publisher"] = "Socratic",
        ["Contact"] = "Contacto",
        ["WriteAuthor"] = "Cuéntanos un fallo o una idea",
        ["ContactHint"] = "Sugerencias, fallos e ideas: se lee todo.",
        ["LanguageTitle"] = "Idioma",
        ["LanguageHint"] = "El idioma se aplica al momento.",
        ["LanguageTooltip"] = "Cambiar el idioma",
        ["Privacy"] = "Privacidad",
        ["PrivacyText"] = "Todo se queda en este PC: las grabaciones van solo a la carpeta que elijas y la aplicación guarda sus ajustes en tu perfil. No se conecta a nada ni sube nada. Sin cuenta, sin anuncios, sin rastreadores, sin analítica.",
        ["License"] = "Licencia",
        ["LicenseText"] = "Software libre bajo licencia MIT. Usa el propio Windows, .NET y dos bibliotecas MIT (NAudio y Vortice); ver THIRD-PARTY-NOTICES.md.",
        ["LicenseLine"] = "Licencia MIT · Copyright © 2026 Socratic",
        ["LegalTitle"] = "Aviso legal",
        ["LegalText1"] = "Este software se proporciona «tal cual», sin garantía de ningún tipo, expresa ni implícita.",
        ["LegalText2"] = "En ningún caso los autores serán responsables de reclamaciones, daños u otras responsabilidades derivadas del uso de este software.",
        ["WarningText"] = "Graba solo lo que puedas grabar: la voz y la pantalla de otras personas pueden necesitar su permiso.",
        ["Close"] = "Cerrar",
        ["Cancel"] = "Cancelar",
        ["Save"] = "Guardar",
        ["Ok"] = "Aceptar",
        ["Delete"] = "Quitar",
        ["ErrorTitle"] = "No se ha podido hacer",
        ["ConfirmTitle"] = "Confirmar",
        ["UnexpectedErrorTitle"] = "Algo ha fallado",
        ["UnexpectedErrorText"] = "Ha pasado algo inesperado, pero la aplicación sigue abierta. Los detalles están en {0}; mándalos con el aviso si vuelve a pasar.",
        ["ModeSandbox"] = "modo de pruebas aislado",

        ["ActionGuide"] = "Guía de configuración",
        ["ActionWhatsNew"] = "Novedades",
        ["ActionAbout"] = "Acerca de",
        ["ActionRecord"] = "Grabar",
        ["ActionRecordTip"] = "Grabar ({0})",
        ["ActionPause"] = "Pausar",
        ["ActionResume"] = "Seguir",
        ["ActionStop"] = "Parar y guardar",
        ["ActionStopTip"] = "Parar y guardar ({0})",
        ["ActionPlay"] = "Reproducir",
        ["ActionShowInFolder"] = "Enseñar en su carpeta",
        ["ActionCopyFile"] = "Copiar el fichero (para pegarlo en una conversación, un correo o una carpeta)",
        ["ActionRefresh"] = "Actualizar la lista",
        ["TargetTitle"] = "Qué grabar",
        ["TargetMonitor"] = "Una pantalla",
        ["TargetAll"] = "Todas las pantallas",
        ["TargetWindow"] = "Una ventana",
        ["MonitorPick"] = "Pulsa la pantalla que quieres grabar:",
        ["MonitorItem"] = "Pantalla {0} · {1}",
        ["MonitorPrimary"] = "Pantalla {0} (principal) · {1}",
        ["AllLabel"] = "Las {0} pantallas juntas, tal como están colocadas: {1}.",
        ["WindowPick"] = "Elige la ventana:",
        ["WindowMinimized"] = "{0} · minimizada (restáurala para grabarla)",
        ["SoundTitle"] = "Sonido",
        ["SystemAudioLabel"] = "Sonido del equipo",
        ["AudioNone"] = "Ninguno",
        ["AudioAll"] = "Todo lo que suena por…",
        ["AudioApp"] = "Solo una aplicación",
        ["DeviceDefault"] = "El predeterminado de Windows",
        ["SystemVolume"] = "Volumen de este sonido",
        ["AppAudioUnsupported"] = "Esta versión de Windows no sabe grabar una aplicación por separado (hace falta Windows 11 o Windows 10 compilación 20348). No se grabará otro sonido en su lugar: elige «Todo lo que suena por…» si quieres el sonido del equipo.",
        ["WindowAudio"] = "Sonido de la ventana (solo el suyo)",
        ["WindowAudioHint"] = "Solo lo que suena desde esa aplicación, también desde sus procesos auxiliares (los navegadores suenan desde ellos); no el resto del equipo.",
        ["MicLabel"] = "Micrófono",
        ["MicVolume"] = "Volumen del micrófono",
        ["Percent"] = "{0} %",
        ["SaveTitle"] = "Guardar",
        ["FolderLabel"] = "Carpeta de los vídeos",
        ["BrowseFolder"] = "Elegir la carpeta",
        ["OpenFolder"] = "Abrir la carpeta",
        ["FolderSaved"] = "Carpeta guardada.",
        ["QualityLabel"] = "Calidad",
        ["QualityShare"] = "Óptima para compartir (ligera: hasta 1080p, 30 imágenes/s, H.264)",
        ["QualityHigh"] = "Calidad alta (hasta 4K, 60 imágenes/s, fichero mayor)",
        ["EstimateFormat"] = "{4} · {0}×{1} · {2} imágenes/s · unos {3} MB por minuto",
        ["EstimateNoWindow"] = "Elige una ventana para ver su tamaño.",
        ["EstimateUnknown"] = "No se encuentra ninguna pantalla.",
        ["ShowCursor"] = "Grabar el puntero del ratón",
        ["LimitLabel"] = "Duración de la grabación (horas, minutos y segundos)",
        ["LimitNone"] = "Sin límite: graba hasta que la pares.",
        ["LimitHint"] = "Se para y se guarda sola a las {0}. Las pausas no cuentan.",
        ["LimitHours"] = "Horas",
        ["LimitMinutes"] = "Minutos",
        ["LimitSeconds"] = "Segundos",
        ["NoticeLimitReached"] = "Se ha llegado a la duración elegida: la grabación se ha parado y guardado.",
        ["HideWhileRecording"] = "Esconder esta ventana mientras graba (queda junto al reloj)",
        ["ShortcutsTitle"] = "Atajos y grabación automática",
        ["HotkeyStartLabel"] = "Empezar a grabar",
        ["HotkeyStopLabel"] = "Parar y guardar",
        ["HotkeyReset"] = "Volver a los atajos de siempre",
        ["HotkeyHint"] = "Funcionan desde cualquier sitio, también con esta ventana escondida. Pulsa en una casilla y luego la combinación nueva.",
        ["HotkeySaved"] = "Atajos guardados.",
        ["HotkeyTaken"] = "Otra aplicación ya usa {0}: elige otra combinación (los botones y el icono junto al reloj siguen funcionando).",
        ["AutoRecordLabel"] = "Grabación automática",
        ["AutoRulesEdit"] = "Editar las reglas de la grabación automática",
        ["AutoNoRules"] = "Aún no hay reglas: añade la aplicación (y, si quieres, el título de la ventana) que debe empezar una grabación.",
        ["AutoSummary"] = "{0} de {1} reglas activas. Cuando se abre una ventana que cumple una, se graba con su sonido hasta que se cierra.",
        ["StartupLabel"] = "Arrancar con Windows (junto al reloj)",
        ["StartupHint"] = "Para que los atajos y la grabación automática funcionen desde el principio.",
        ["StartupUnavailable"] = "Solo en la versión publicada (una versión de pruebas nunca se pone a arrancar con Windows).",
        ["StartupFailed"] = "No se ha podido cambiar el arranque con Windows.",
        ["LastTitle"] = "Última grabación",
        ["LastInfo"] = "{0} MB · {1} · {2}×{3} · {4} imágenes/s · {5}",
        ["LastWithAudio"] = "con sonido",
        ["LastNoAudio"] = "sin sonido",
        ["CopiedFile"] = "Fichero copiado: pégalo donde quieras.",
        ["StatusStarting"] = "Empezando…",
        ["StatusRecording"] = "Grabando",
        ["StatusRecordingAuto"] = "Grabando (automática)",
        ["StatusPaused"] = "En pausa",
        ["StatusStopping"] = "Guardando el fichero…",
        ["StatusSaved"] = "Guardada.",

        ["AutoRulesTitle"] = "Grabación automática",
        ["AutoRulesHint"] = "Cuando se abre una ventana de una de estas aplicaciones, se graba. Si la aplicación abre otra ventana mientras graba (un programa de control remoto: de la lista a la conexión), la grabación se pasa a ella, en el mismo vídeo.",
        ["RuleAdd"] = "Añadir una regla",
        ["RuleDelete"] = "Quitar la regla",
        ["RuleDeleteConfirm"] = "¿Quitar esta regla?",
        ["RuleApp"] = "Aplicación (nombre de su programa, sin .exe)",
        ["RulePickApp"] = "Elegir de las aplicaciones abiertas",
        ["RuleBrowseExe"] = "Elegir el programa (.exe)",
        ["ExeFilter"] = "Programas",
        ["RuleTitle"] = "Título de la ventana (opcional)",
        ["RuleTitleHint"] = "Vacío: cualquier ventana de la aplicación. Sirve para grabar solo una pantalla de la aplicación, como la ventana de una reunión.",
        ["RuleContains"] = "contiene",
        ["RuleRegex"] = "cumple (expresión regular)",
        ["RuleEnabled"] = "Activa",
        ["RuleStopOnClose"] = "Parar y guardar al cerrarse la ventana",
        ["RulePauseInBackground"] = "Pausar mientras la aplicación está minimizada o detrás de otra, y seguir al volver",
        ["RuleNoApp"] = "(sin aplicación)",
        ["RuleNoOpenApps"] = "No hay ventanas abiertas",
        ["ErrRuleNoApp"] = "Una regla no tiene aplicación. Elígela de las abiertas o su programa (.exe).",
        ["ErrRuleBadRegex"] = "El filtro del título no es una expresión regular válida. Corrígelo o elige «contiene».",
        ["AutoStartedTitle"] = "Grabación empezada",
        ["AutoStartedText"] = "Grabando «{0}» automáticamente. Se para al cerrarse la ventana.",
        ["AutoStoppedTitle"] = "Grabación guardada",
        ["AutoStoppedText"] = "{0} está en la carpeta de los vídeos.",

        ["TrayRecording"] = "sOC ScreenShare · grabando {0}",
        ["TrayPaused"] = "sOC ScreenShare · en pausa {0}",
        ["TrayWatching"] = "sOC ScreenShare · grabación automática encendida",
        ["TrayOpen"] = "Abrir",
        ["TrayExit"] = "Salir",
        ["TextCut"] = "Cortar",
        ["TextCopy"] = "Copiar",
        ["TextPaste"] = "Pegar",
        ["TextSelectAll"] = "Seleccionar todo",
        ["TrayAutoOn"] = "Encender la grabación automática",
        ["TrayAutoOff"] = "Apagar la grabación automática",
        ["TrayStillRecording"] = "Sigue grabando: párala desde aquí o con el atajo.",
        ["TrayStillWatching"] = "Sigo aquí, esperando las ventanas de la grabación automática. Para salir, desde este icono.",

        ["ErrFolderEmpty"] = "Elige una carpeta para los vídeos.",
        ["ErrFolderNotAbsolute"] = "«{0}» no es la ruta completa de una carpeta (por ejemplo C:\\Users\\tú\\Videos).",
        ["ErrFolderNotWritable"] = "No se pueden guardar los vídeos en «{0}»: no se puede crear o no hay permiso para escribir. Elige otra carpeta.",
        ["ErrNoWindowChosen"] = "Elige en la lista la ventana que quieres grabar (y comprueba que sigue abierta).",
        ["ErrWindowGone"] = "Esa ventana se ha cerrado. Elige otra.",
        ["ErrWindowMinimized"] = "La ventana está minimizada: restáurala y vuelve a probar.",
        ["ErrWindowNotCapturable"] = "Windows no deja grabar esa ventana. Graba su pantalla en su lugar.",
        ["ErrNoMonitor"] = "No se encuentra ninguna pantalla.",
        ["ErrTooLarge"] = "Las pantallas juntas son demasiado grandes para grabarlas como una. Grábalas de una en una.",
        ["ErrCaptureUnsupported"] = "Esta versión de Windows no sabe grabar la pantalla (hace falta Windows 10 versión 2004 o posterior).",
        ["ErrNoEncoder"] = "Este equipo no tiene codificador de vídeo (H.264) disponible. Instala las funciones multimedia de Windows (ediciones N de Windows) y vuelve a probar.",
        ["ErrStartFailed"] = "No se ha podido empezar a grabar. Los detalles están en {0}.",
        ["ErrFinalize"] = "No se ha podido cerrar bien el fichero de vídeo. Los detalles están en {0}.",
        ["ErrNothingRecorded"] = "No se ha grabado nada (no llegó ninguna imagen). Comprueba que lo elegido se ve y vuelve a probar.",
        ["ErrOpen"] = "No se ha podido abrir «{0}».",
        ["ErrCopy"] = "No se ha podido copiar el fichero: otra aplicación está usando el portapapeles. Vuelve a probar.",
        ["ErrSaveSettings"] = "No se han podido guardar los ajustes. Los detalles están en {0}.",
        ["ErrHotkeyInvalid"] = "Esa combinación no vale: usa Ctrl, Alt o Mayús con una letra, un número o F1-F24.",
        ["ErrHotkeyReserved"] = "Esa combinación ya la usa Windows. Elige otra.",
        ["ErrHotkeySame"] = "Empezar y parar necesitan atajos distintos.",
        ["NoticeSystemAudioFailed"] = "No se ha podido grabar el sonido del equipo (el dispositivo de salida no está disponible): se graba sin él.",
        ["NoticeAppAudioFailed"] = "No se ha podido grabar el sonido de esa aplicación: se graba sin él.",
        ["NoticeAppAudioUnsupported"] = "Esta versión de Windows no sabe grabar una aplicación por separado: se graba sin el sonido del equipo (no se graba otro en su lugar).",
        ["NoticeAppNotRunning"] = "Esa aplicación no está abierta: se graba sin su sonido.",
        ["NoticeMicFailed"] = "No se ha podido usar el micrófono (comprueba que está conectado y permitido en Configuración → Privacidad → Micrófono): se graba sin él.",
        ["NoticeMicLost"] = "El micrófono se ha desconectado: lo demás se sigue grabando.",
        ["NoticeSystemAudioLost"] = "El dispositivo de sonido se ha desconectado: lo demás se sigue grabando.",
        ["NoticeWindowClosed"] = "La ventana que se grababa se ha cerrado: la grabación se ha guardado.",
        ["NoticeMonitorGone"] = "La pantalla que se grababa se ha desconectado: la grabación se ha guardado.",
        ["NoticeDiskFull"] = "El disco está lleno: la grabación se ha parado y guardado hasta aquí.",
        ["NoticeRecordingFailed"] = "Algo ha fallado mientras grababa: se ha parado y guardado hasta aquí.",
        ["EncoderHardware"] = "codificador de la tarjeta gráfica",
        ["EncoderSoftware"] = "codificador de software de Windows",

        ["WhatsNewCurrent"] = "{0} (esta versión)",
        ["WhatsNewEmpty"] = "No hay notas de esta versión.",
        ["GuideTitle"] = "Guía de configuración",
        ["GuideStep"] = "Paso {0} de {1}",
        ["GuideBack"] = "Atrás",
        ["GuideNext"] = "Siguiente",
        ["GuideFinish"] = "Terminar",
        ["GuideDone"] = "Hecho",
        ["GuidePending"] = "Pendiente",
        ["GuideOptional"] = "Opcional",
        ["GuideFolderTitle"] = "Dónde van los vídeos",
        ["GuideFolderText"] = "Cada grabación se guarda como un MP4 con la fecha y la hora en el nombre, en esta carpeta. Por defecto es Vídeos\\ScreenShare.",
        ["GuideSoundTitle"] = "Sonido del equipo",
        ["GuideSoundText"] = "Para grabar lo que oyes, elige «Todo lo que suena por…» y el dispositivo (altavoces, auriculares o una pantalla con altavoces), o «Solo una aplicación». Al grabar una ventana se graba solo su sonido. Aquí puedes revisar los dispositivos de sonido de Windows.",
        ["GuideSoundAction"] = "Abrir la configuración de sonido",
        ["GuideMicTitle"] = "Micrófono",
        ["GuideMicText"] = "Para grabar tu voz, activa el micrófono en la aplicación. Windows tiene que dejar que las aplicaciones de escritorio lo usen (Configuración → Privacidad → Micrófono).",
        ["GuideMicAction"] = "Abrir la privacidad del micrófono",
        ["GuideAutoTitle"] = "Atajos y grabación automática",
        ["GuideAutoText"] = "Ctrl+Mayús+F9 empieza a grabar y Ctrl+Mayús+F10 para, desde cualquier sitio (se pueden cambiar). Con la grabación automática, una ventana de la aplicación que elijas empieza sola una grabación y la guarda al cerrarse. Para que las dos cosas estén siempre listas, arranca la aplicación con Windows.",
        ["GuideAutoAction"] = "Arrancar con Windows (sí/no)",

        ["CliHelp"] =
            "sOC ScreenShare - graba la pantalla en MP4 (H.264 + AAC).\n\n" +
            "Uso: sOCScreenShare.exe [opciones]\n\n" +
            "  --record <segundos>          grabar ya, con los ajustes guardados salvo lo que se indique\n" +
            "  --out <fichero.mp4>          dónde guardarlo (por defecto: la carpeta guardada, con fecha y hora)\n" +
            "  --target monitor|all|window  qué grabar   --monitor <n>   --window <parte del título>\n" +
            "  --quality share|high         --system-audio | --no-system-audio | --app <programa> | --no-audio\n" +
            "  --resolution original|2160|1440|1080|720|480   --fps 15|24|30|60   --mbps <n>   --codec h264|hevc\n" +
            "  --rate cbr|vbr|quality   --quality-level 0-100   --audio-kbps 96|128|160|192   --audio-rate 44100|48000\n" +
            "  --channels mono|stereo       (cualquiera de estas deja la calidad en personalizada)\n" +
            "  --mic | --no-mic\n" +
            "  --auto <programa> [--title <texto>] [--regex] [--timeout <s>]   esperar una ventana de ese programa, grabarla\n" +
            "                               con su sonido y parar al cerrarse\n" +
            "  --probe <fichero.mp4>        decir qué hay en un MP4 (y comprobar que se decodifica)\n" +
            "  --tray                       arrancar junto al reloj, sin la ventana\n" +
            "  --version | --help\n\n" +
            "Códigos de salida: 0 bien, 1 error, 2 orden no válida.",
        ["CliBadSeconds"] = "--record necesita los segundos que grabar (más de 0 y hasta 4 horas), por ejemplo --record 10.",
        ["CliBadValue"] = "Valor no válido para {0}.",
        ["CliMissingValue"] = "{0} necesita un valor.",
        ["CliUnknownOption"] = "Opción desconocida: {0}.",
        ["CliWindowNotFound"] = "Ninguna ventana abierta tiene «{0}» en el título.",
        ["CliMonitorNotFound"] = "No hay pantalla {0}.",
        ["CliFileNotFound"] = "{0} no existe.",
        ["CliRecording"] = "Grabando {1} s en {0} ({2}, {3} imágenes/s, {4})…",
        ["CliDone"] = "Guardado {0}: {1} MB, {2} s, {3} imágenes ({4} saltadas).",
        ["CliProbeOk"] = "El MP4 es válido.",
        ["CliProbeBad"] = "El MP4 no se puede leer bien.",
        ["CliAutoWaiting"] = "Esperando una ventana de {0} con título {1}…",
        ["CliAutoStarted"] = "Grabando «{0}» en {1}…",
        ["CliAutoTimeout"] = "No se ha abierto ninguna ventana que cumpla la regla en {0} s.",

        ["QualityCustom"] = "Personalizada",
        ["QualityEdit"] = "Ajustes de calidad (vídeo y audio)",
        ["QualityTitle"] = "Calidad",
        ["QualityPresetLabel"] = "Atajo",
        ["QualityPresetHint"] = "Los dos atajos rellenan las opciones de abajo; cambiar cualquiera la deja en «Personalizada».",
        ["QualityVideo"] = "Vídeo",
        ["QualityAudio"] = "Audio",
        ["ResolutionLabel"] = "Resolución máxima (nunca se agranda)",
        ["ResOriginal"] = "Original (la de lo que se graba)",
        ["FpsLabel"] = "Imágenes por segundo",
        ["FpsItem"] = "{0} imágenes/s",
        ["CodecLabel"] = "Códec",
        ["CodecH264"] = "H.264 (se ve en todas partes)",
        ["CodecHevc"] = "H.265/HEVC (la mitad de tamaño, no todos los dispositivos lo ven)",
        ["CodecHevcMissing"] = "H.265/HEVC (no disponible en este equipo)",
        ["CodecHevcHint"] = "Este equipo no tiene codificador HEVC (lo traen algunas tarjetas gráficas o las extensiones HEVC de Windows).",
        ["RateLabel"] = "Control de la tasa de bits",
        ["RateVbr"] = "Variable (VBR): mejor imagen para el tamaño",
        ["RateCbr"] = "Constante (CBR): tamaño sabido de antemano",
        ["RateQuality"] = "Calidad constante: el tamaño depende de lo que se grabe",
        ["RateHint"] = "Si el codificador no lo admite, graba con el suyo y se avisa.",
        ["BitrateAuto"] = "Tasa de bits automática (según resolución e imágenes por segundo)",
        ["BitrateMbps"] = "Tasa de bits del vídeo (Mbit/s)",
        ["QualityLevelLabel"] = "Calidad (0-100, solo con calidad constante)",
        ["AudioKbpsLabel"] = "Tasa de bits AAC",
        ["KbpsItem"] = "{0} kbit/s",
        ["KbpsUnsupported"] = "{0} kbit/s (el codificador AAC de Windows no lo admite)",
        ["AudioKbpsHint"] = "El codificador AAC de Windows solo admite 96, 128, 160 y 192 kbit/s.",
        ["SampleRateLabel"] = "Frecuencia de muestreo",
        ["ChannelsLabel"] = "Canales",
        ["ChannelsMono"] = "Mono",
        ["ChannelsStereo"] = "Estéreo",
        ["QualityEstimate"] = "{0}×{1} · {2} imágenes/s · {3} Mbit/s · unos {4} MB por minuto",
        ["QualityEstimateApprox"] = "{0}×{1} · {2} imágenes/s · unos {4} MB por minuto (aproximado: depende de lo que se grabe)",
        ["EstimateFormatApprox"] = "{5} · {0}×{1} · {2} imágenes/s · unos {3} MB por minuto, aproximado (depende de lo que se grabe)",
        ["ErrMbps"] = "La tasa de bits del vídeo tiene que ser un número entre {0} y {1} Mbit/s.",
        ["NoticeHevcUnavailable"] = "Este equipo no tiene codificador HEVC: se graba en H.264.",
        ["NoticeHevcFailed"] = "El codificador HEVC no ha aceptado estos ajustes: se graba en H.264.",
        ["NoticeRateControlIgnored"] = "El codificador no admite el control de tasa elegido: usa el suyo.",
        ["CliBadAudioKbps"] = "--audio-kbps: el codificador AAC de Windows solo admite 96, 128, 160 o 192.",
    };
}
