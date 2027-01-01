using System.Globalization;
using SocScreenShare.AutoRecord;
using SocScreenShare.Capture;
using SocScreenShare.Input;
using SocScreenShare.Localization;
using SocScreenShare.Settings;

namespace SocScreenShare.Recording;

/// <summary>
/// Los textos de la ventana principal y de la bandeja, sin WPF: la estimación de lo elegido, la
/// última grabación, el resumen de las reglas, el estado y el contador.
/// </summary>
public static class ScreenTexts
{
    /// <summary>Un tiempo como contador (hh:mm:ss).</summary>
    public static string Clock(TimeSpan t) => t.ToString(@"hh\:mm\:ss", CultureInfo.InvariantCulture);

    public static string Monitor(MonitorInfo m) => Loc.Format(m.Primary ? "MonitorPrimary" : "MonitorItem", m.Number, m.SizeText);

    /// <summary>¿Lleva sonido lo elegido? En una ventana, el suyo; en una pantalla, el del equipo o de una aplicación; y el micrófono.</summary>
    public static bool HasAudio(RecorderSettings s) =>
        (s.Target == TargetKind.Window ? s.WindowAudio : s.SystemAudio != SystemAudioMode.None) || s.MicEnabled;

    /// <summary>
    /// Tamaño, imágenes por segundo, megas por minuto y códec de lo que se va a grabar con
    /// <paramref name="size"/> de origen (null si aún no se sabe: sin ventana o sin pantalla).
    /// </summary>
    public static string Estimate(RecorderSettings s, (int Width, int Height)? size, bool hevcAvailable)
    {
        if (size is not { } source)
            return Loc.Get(s.Target == TargetKind.Window ? "EstimateNoWindow" : "EstimateUnknown");
        var q = s.EffectiveQuality();
        q.Codec = q.EffectiveCodec(hevcAvailable);
        var plan = Presets.For(q, source.Width, source.Height);
        var mb = plan.BytesPerMinute(HasAudio(s)) / 1024.0 / 1024.0;
        return Loc.Format(q.RateControl == RateControl.Quality ? "EstimateFormatApprox" : "EstimateFormat",
            plan.Width, plan.Height, plan.Fps, mb.ToString("0", CultureInfo.CurrentCulture), plan.Codec == VideoCodec.Hevc ? "HEVC" : "H.264");
    }

    /// <summary>La línea de la última grabación: megas, duración, tamaño, imágenes por segundo y si lleva sonido.</summary>
    public static string LastInfo(long bytes, TimeSpan duration, EncodingPlan plan, bool hasAudio) =>
        Loc.Format("LastInfo", (bytes / 1024.0 / 1024.0).ToString("0.0", CultureInfo.CurrentCulture),
            Clock(duration), plan.Width, plan.Height, plan.Fps, Loc.Get(hasAudio ? "LastWithAudio" : "LastNoAudio"));

    /// <summary>Cuántas reglas de grabación automática valen y están encendidas.</summary>
    public static string AutoSummary(IReadOnlyCollection<AutoRecordRule> rules, bool sandbox)
    {
        if (rules.Count == 0)
            return Loc.Get("AutoNoRules");
        var active = rules.Count(r => r.Enabled && r.Validate() is null);
        return Loc.Format("AutoSummary", active, rules.Count) + (sandbox ? " · " + Loc.Get("ModeSandbox") : string.Empty);
    }

    /// <summary>La barra de estado según la grabación; en reposo se queda lo que hubiera (<paramref name="current"/>).</summary>
    public static string Status(RecordingState state, bool automatic, string current) => state switch
    {
        RecordingState.Starting => Loc.Get("StatusStarting"),
        RecordingState.Recording => Loc.Get(automatic ? "StatusRecordingAuto" : "StatusRecording"),
        RecordingState.Paused => Loc.Get("StatusPaused"),
        RecordingState.Stopping => Loc.Get("StatusStopping"),
        _ => current,
    };

    /// <summary>Lo que dice el icono de la bandeja al pasar el ratón.</summary>
    public static string TrayTip(RecordingState state, TimeSpan elapsed, bool autoRecord) => state switch
    {
        RecordingState.Recording => Loc.Format("TrayRecording", elapsed.ToString(@"hh\:mm\:ss")),
        RecordingState.Paused => Loc.Format("TrayPaused", elapsed.ToString(@"hh\:mm\:ss")),
        _ => autoRecord ? Loc.Get("TrayWatching") : Loc.Get("AppTitle"),
    };

    /// <summary>El límite de duración, dicho (o que no hay).</summary>
    public static string LimitHint(int maxSeconds) => maxSeconds == 0
        ? Loc.Get("LimitNone")
        : Loc.Format("LimitHint", RecordingLimit.Format(maxSeconds));

    /// <summary>Horas, minutos y segundos del límite en sus tres casillas.</summary>
    public static (string Hours, string Minutes, string Seconds) LimitBoxes(int maxSeconds)
    {
        var (h, m, s) = RecordingLimit.Split(maxSeconds);
        return (h.ToString("00", CultureInfo.InvariantCulture), m.ToString("00", CultureInfo.InvariantCulture), s.ToString("00", CultureInfo.InvariantCulture));
    }
}

/// <summary>
/// Cambiar un atajo desde su casilla: la combinación pulsada para empezar o para parar, comprobada
/// junto a la otra. Devuelve los dos atajos que quedan o el motivo por el que no vale.
/// </summary>
public static class HotkeyEdit
{
    public static (string Start, string Stop, string? Error) Apply(bool isStart, Hotkey? pressed, string start, string stop)
    {
        var (a, b) = isStart ? (pressed?.ToString(), stop) : (start, pressed?.ToString());
        if (Hotkey.ValidatePair(a, b) is { } error)
            return (start, stop, error);
        return (a!, b!, null);
    }
}

/// <summary>Lo que hace un elemento del menú de la bandeja.</summary>
public enum TrayCommand
{
    Record,
    Pause,
    Resume,
    Stop,
    ToggleAuto,
    Open,
    Exit,
}

/// <summary>Un elemento del menú de la bandeja (un separador si no tiene texto).</summary>
public sealed record TrayEntry(string Text, string Glyph, TrayCommand Command, bool Enabled = true, bool Danger = false)
{
    public bool IsSeparator => Text.Length == 0;

    public static TrayEntry Separator { get; } = new(string.Empty, string.Empty, TrayCommand.Open);
}

/// <summary>El menú de la bandeja según la grabación, sin WPF.</summary>
public static class TrayMenu
{
    public static IReadOnlyList<TrayEntry> Build(RecordingStateMachine m, RecorderSettings s, string language)
    {
        var menu = new List<TrayEntry>();
        if (m.IsBusy)
        {
            menu.Add(m.CanResume
                ? new TrayEntry(Loc.Get("ActionResume"), "", TrayCommand.Resume)
                : new TrayEntry(Loc.Get("ActionPause"), "", TrayCommand.Pause, m.CanPause));
            menu.Add(new TrayEntry(Loc.Get("ActionStop") + "  " + Hotkey.Parse(s.StopHotkey)?.Format(language), "", TrayCommand.Stop, m.CanStop));
        }
        else
        {
            menu.Add(new TrayEntry(Loc.Get("ActionRecord") + "  " + Hotkey.Parse(s.StartHotkey)?.Format(language), "", TrayCommand.Record, Danger: true));
        }
        menu.Add(TrayEntry.Separator);
        menu.Add(new TrayEntry(Loc.Get(s.AutoRecordEnabled ? "TrayAutoOff" : "TrayAutoOn"), s.AutoRecordEnabled ? "" : "", TrayCommand.ToggleAuto));
        menu.Add(new TrayEntry(Loc.Get("TrayOpen"), "", TrayCommand.Open));
        menu.Add(TrayEntry.Separator);
        menu.Add(new TrayEntry(Loc.Get("TrayExit"), "", TrayCommand.Exit));
        return menu;
    }
}
