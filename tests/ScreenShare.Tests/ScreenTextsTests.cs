using System.Globalization;
using SocScreenShare.AutoRecord;
using SocScreenShare.Capture;
using SocScreenShare.Input;
using SocScreenShare.Localization;
using SocScreenShare.Recording;
using SocScreenShare.Settings;
using SocScreenShare.Video;

// El idioma, los ajustes y la aplicación WPF de AppWindowTests son estáticos: de una en una.
[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace SocScreenShare.Tests;

/// <summary>Los textos de la ventana principal y de la bandeja, sacados de WPF (<see cref="ScreenTexts"/>).</summary>
public sealed class ScreenTextsTests : IDisposable
{
    private readonly string _language = Loc.Language;
    private readonly CultureInfo _culture = CultureInfo.CurrentCulture;

    public ScreenTextsTests()
    {
        Loc.Use("en");
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
    }

    public void Dispose()
    {
        Loc.Use(_language);
        CultureInfo.CurrentCulture = _culture;
    }

    [Fact]
    public void Sin_origen_dice_que_falta_la_ventana_o_la_pantalla()
    {
        var s = new RecorderSettings { Target = TargetKind.Window };
        Assert.Equal(Loc.Get("EstimateNoWindow"), ScreenTexts.Estimate(s, null, true));
        s.Target = TargetKind.Monitor;
        Assert.Equal(Loc.Get("EstimateUnknown"), ScreenTexts.Estimate(s, null, true));
    }

    [Fact]
    public void La_estimacion_dice_tamaño_imagenes_megas_y_codec()
    {
        var s = new RecorderSettings { Target = TargetKind.Monitor, Quality = QualityPreset.Share, SystemAudio = SystemAudioMode.All };
        var plan = Presets.For(s.EffectiveQuality(), 2560, 1440);
        var mb = (plan.BytesPerMinute(true) / 1024.0 / 1024.0).ToString("0", CultureInfo.InvariantCulture);
        Assert.Equal(Loc.Format("EstimateFormat", plan.Width, plan.Height, plan.Fps, mb, "H.264"), ScreenTexts.Estimate(s, (2560, 1440), true));

        // HEVC solo si el equipo lo tiene; si no, H.264.
        s.Quality = QualityPreset.Custom;
        s.CustomQuality = new QualityOptions { Codec = VideoCodec.Hevc };
        Assert.Contains("HEVC", ScreenTexts.Estimate(s, (1920, 1080), hevcAvailable: true));
        Assert.DoesNotContain("HEVC", ScreenTexts.Estimate(s, (1920, 1080), hevcAvailable: false));

        // Calidad constante: el tamaño es aproximado.
        s.CustomQuality = new QualityOptions { RateControl = RateControl.Quality };
        var approx = Presets.For(s.EffectiveQuality(), 1920, 1080);
        Assert.Equal(Loc.Format("EstimateFormatApprox", approx.Width, approx.Height, approx.Fps,
            (approx.BytesPerMinute(true) / 1024.0 / 1024.0).ToString("0", CultureInfo.InvariantCulture), "H.264"), ScreenTexts.Estimate(s, (1920, 1080), false));
    }

    [Theory]
    [InlineData(TargetKind.Window, true, SystemAudioMode.None, false, true)]
    [InlineData(TargetKind.Window, false, SystemAudioMode.All, false, false)]
    [InlineData(TargetKind.Window, false, SystemAudioMode.None, true, true)]
    [InlineData(TargetKind.Monitor, true, SystemAudioMode.None, false, false)]
    [InlineData(TargetKind.Monitor, false, SystemAudioMode.App, false, true)]
    [InlineData(TargetKind.AllMonitors, false, SystemAudioMode.None, true, true)]
    public void Lleva_sonido_segun_lo_elegido(TargetKind target, bool windowAudio, SystemAudioMode system, bool mic, bool expected) =>
        Assert.Equal(expected, ScreenTexts.HasAudio(new RecorderSettings { Target = target, WindowAudio = windowAudio, SystemAudio = system, MicEnabled = mic }));

    [Fact]
    public void Ultima_grabacion_contador_y_pantalla()
    {
        var plan = new EncodingPlan(1280, 720, 30, 4_000_000, 128_000);
        Assert.Equal(Loc.Format("LastInfo", "1.5", "00:01:05", 1280, 720, 30, Loc.Get("LastWithAudio")),
            ScreenTexts.LastInfo(1_572_864, TimeSpan.FromSeconds(65), plan, hasAudio: true));
        Assert.EndsWith(Loc.Get("LastNoAudio"), ScreenTexts.LastInfo(0, TimeSpan.Zero, plan, hasAudio: false));
        Assert.Equal("01:02:03", ScreenTexts.Clock(new TimeSpan(1, 2, 3)));
        var primary = new MonitorInfo("a", 1, new RectI(0, 0, 1920, 1080), Primary: true);
        var other = primary with { Number = 2, Primary = false };
        Assert.Equal(Loc.Format("MonitorPrimary", 1, "1920×1080"), ScreenTexts.Monitor(primary));
        Assert.Equal(Loc.Format("MonitorItem", 2, "1920×1080"), ScreenTexts.Monitor(other));
    }

    [Fact]
    public void Resumen_de_las_reglas()
    {
        Assert.Equal(Loc.Get("AutoNoRules"), ScreenTexts.AutoSummary([], sandbox: false));
        var rules = new List<AutoRecordRule>
        {
            new() { ProcessName = "uno" },
            new() { ProcessName = "dos", Enabled = false },
            new() { ProcessName = string.Empty },   // no vale
        };
        Assert.Equal(Loc.Format("AutoSummary", 1, 3), ScreenTexts.AutoSummary(rules, sandbox: false));
        Assert.Equal(Loc.Format("AutoSummary", 1, 3) + " · " + Loc.Get("ModeSandbox"), ScreenTexts.AutoSummary(rules, sandbox: true));
    }

    [Theory]
    [InlineData(RecordingState.Starting, false, "StatusStarting")]
    [InlineData(RecordingState.Recording, false, "StatusRecording")]
    [InlineData(RecordingState.Recording, true, "StatusRecordingAuto")]
    [InlineData(RecordingState.Paused, false, "StatusPaused")]
    [InlineData(RecordingState.Stopping, false, "StatusStopping")]
    public void Estado_de_la_grabacion(RecordingState state, bool automatic, string key) =>
        Assert.Equal(Loc.Get(key), ScreenTexts.Status(state, automatic, "antes"));

    [Fact]
    public void En_reposo_el_estado_se_queda_como_estaba() =>
        Assert.Equal("antes", ScreenTexts.Status(RecordingState.Idle, false, "antes"));

    [Fact]
    public void Lo_que_dice_el_icono()
    {
        var t = TimeSpan.FromSeconds(75);
        Assert.Equal(Loc.Format("TrayRecording", "00:01:15"), ScreenTexts.TrayTip(RecordingState.Recording, t, false));
        Assert.Equal(Loc.Format("TrayPaused", "00:01:15"), ScreenTexts.TrayTip(RecordingState.Paused, t, false));
        Assert.Equal(Loc.Get("TrayWatching"), ScreenTexts.TrayTip(RecordingState.Idle, t, true));
        Assert.Equal(Loc.Get("AppTitle"), ScreenTexts.TrayTip(RecordingState.Starting, t, false));
    }

    [Fact]
    public void Limite_de_duracion()
    {
        Assert.Equal(Loc.Get("LimitNone"), ScreenTexts.LimitHint(0));
        Assert.Equal(Loc.Format("LimitHint", "01:30:05"), ScreenTexts.LimitHint(5405));
        Assert.Equal(("01", "30", "05"), ScreenTexts.LimitBoxes(5405));
        Assert.Equal(("00", "00", "00"), ScreenTexts.LimitBoxes(0));
    }

    [Fact]
    public void Cambiar_un_atajo_comprueba_la_pareja()
    {
        var f8 = Hotkey.TryCreate(HotkeyModifiers.Control | HotkeyModifiers.Shift, 0x77);
        Assert.Equal(("Ctrl+Shift+F8", Hotkey.DefaultStop, null), HotkeyEdit.Apply(true, f8, Hotkey.DefaultStart, Hotkey.DefaultStop));
        Assert.Equal((Hotkey.DefaultStart, "Ctrl+Shift+F8", null), HotkeyEdit.Apply(false, f8, Hotkey.DefaultStart, Hotkey.DefaultStop));
        // El mismo para los dos, uno de Windows o una tecla que no vale: se queda como estaba.
        var stop = Hotkey.Parse(Hotkey.DefaultStop);
        Assert.Equal((Hotkey.DefaultStart, Hotkey.DefaultStop, "ErrHotkeySame"), HotkeyEdit.Apply(true, stop, Hotkey.DefaultStart, Hotkey.DefaultStop));
        Assert.Equal("ErrHotkeyReserved", HotkeyEdit.Apply(true, Hotkey.TryCreate(HotkeyModifiers.Alt, 0x73), Hotkey.DefaultStart, Hotkey.DefaultStop).Error);
        Assert.Equal("ErrHotkeyInvalid", HotkeyEdit.Apply(false, null, Hotkey.DefaultStart, Hotkey.DefaultStop).Error);
    }

    [Fact]
    public void Menu_de_la_bandeja_en_reposo()
    {
        var m = new RecordingStateMachine();
        var s = new RecorderSettings();
        var menu = TrayMenu.Build(m, s, spanish: false);
        Assert.Equal([TrayCommand.Record, TrayCommand.ToggleAuto, TrayCommand.Open, TrayCommand.Exit], menu.Where(e => !e.IsSeparator).Select(e => e.Command));
        Assert.Equal(6, menu.Count);
        Assert.True(menu[0].Danger);
        Assert.Contains(Hotkey.Parse(s.StartHotkey)!.Format(false), menu[0].Text);
        Assert.True(menu[1].IsSeparator);
        Assert.Equal(Loc.Get("TrayAutoOn"), menu[2].Text);
        s.AutoRecordEnabled = true;
        var on = TrayMenu.Build(m, s, spanish: true)[2];
        Assert.Equal(Loc.Get("TrayAutoOff"), on.Text);
        Assert.NotEqual(menu[2].Glyph, on.Glyph);
    }

    [Fact]
    public void Menu_de_la_bandeja_grabando_y_en_pausa()
    {
        var m = new RecordingStateMachine();
        var s = new RecorderSettings();
        m.TryStart();
        var starting = TrayMenu.Build(m, s, false);
        Assert.Equal(TrayCommand.Pause, starting[0].Command);
        Assert.False(starting[0].Enabled);
        Assert.False(starting[1].Enabled);
        m.Started();
        var recording = TrayMenu.Build(m, s, false);
        Assert.True(recording[0].Enabled);
        Assert.Equal(TrayCommand.Stop, recording[1].Command);
        Assert.True(recording[1].Enabled);
        Assert.Contains(Hotkey.Parse(s.StopHotkey)!.Format(false), recording[1].Text);
        m.TryPause();
        var paused = TrayMenu.Build(m, s, false);
        Assert.Equal(TrayCommand.Resume, paused[0].Command);
        Assert.Equal(Loc.Get("ActionResume"), paused[0].Text);
    }
}
