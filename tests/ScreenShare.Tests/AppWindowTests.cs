using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using SocScreenShare.App;
using SocScreenShare.App.Services;
using SocScreenShare.AutoRecord;
using SocScreenShare.Capture;
using SocScreenShare.Cli;
using SocScreenShare.Engine;
using SocScreenShare.Localization;
using SocScreenShare.Recording;
using SocScreenShare.Settings;
using WpfApplication = System.Windows.Application;

namespace SocScreenShare.Tests;

/// <summary>
/// La aplicación WPF dentro del banco (General 8.6): un hilo STA con su <see cref="App"/> en modo
/// aislado (ajustes y vídeos en una carpeta temporal, sin bandeja, atajos ni vigilancia). Las ventanas
/// se crean pero no se enseñan nunca: <see cref="Dialogs"/> contesta a las modales, así que no roban
/// el foco. Nada de lo que se prueba aquí graba: las grabaciones de verdad van en IntegrationTests.
/// </summary>
public sealed class WpfFixture : IDisposable
{
    private readonly Thread _thread;

    public Dispatcher Dispatcher { get; private set; } = null!;
    public string Folder { get; } = Path.Combine(Path.GetTempPath(), "scs-tests", "wpf-" + Guid.NewGuid().ToString("N"));
    public List<Window> Dialogs { get; } = [];
    public Dictionary<Window, bool?> Results { get; } = [];
    public Func<Window, bool?>? OnDialog { get; set; }

    public WpfFixture()
    {
        Directory.CreateDirectory(Folder);
        Environment.SetEnvironmentVariable(Sandbox.Variable, Folder);
        using var ready = new ManualResetEventSlim();
        Exception? failure = null;
        _thread = new Thread(() =>
        {
            try
            {
                // Los «pack://application:,,,/» tienen que ir a sOCScreenShare y no al testhost.
                if (WpfApplication.ResourceAssembly != typeof(App.App).Assembly)
                    typeof(WpfApplication).GetField("_resourceAssembly", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
                        .SetValue(null, typeof(App.App).Assembly);
                var app = new App.App();
                app.InitializeComponent();
                app.Prepare();
                ThemeManager.Apply();
                app.StartServices();
                SocScreenShare.App.Services.Dialogs.Show = w =>
                {
                    Dialogs.Add(w);
                    var r = OnDialog?.Invoke(w) ?? false;
                    Results.TryAdd(w, r);
                    return Results[w];
                };
                SocScreenShare.App.Services.Dialogs.Close = (w, r) => Results[w] = r;
                Dispatcher = Dispatcher.CurrentDispatcher;
            }
            catch (Exception ex)
            {
                failure = ex;
            }
            ready.Set();
            if (failure is null)
                Dispatcher.Run();
        })
        { IsBackground = true, Name = "WPF de las pruebas" };
        _thread.SetApartmentState(ApartmentState.STA);
        _thread.Start();
        ready.Wait();
        if (failure is not null)
            throw new InvalidOperationException("No arranca la aplicación WPF de las pruebas", failure);
    }

    /// <summary>Cada prueba empieza en español, con los ajustes de fábrica en la carpeta aislada.</summary>
    public void Run(Action action) => Dispatcher.Invoke(() =>
    {
        Loc.Use("es");
        Dialogs.Clear();
        Results.Clear();
        OnDialog = null;
        var s = App.App.Settings;
        var fresh = new RecorderSettings();
        s.Target = fresh.Target;
        s.OutputFolder = Path.Combine(Folder, "videos");
        Directory.CreateDirectory(s.OutputFolder);
        s.AutoRules = [];
        s.AutoRecordEnabled = false;
        s.StartHotkey = fresh.StartHotkey;
        s.StopHotkey = fresh.StopHotkey;
        s.Quality = fresh.Quality;
        s.CustomQuality = fresh.CustomQuality;
        s.MaxRecordingSeconds = 0;
        action();
    });

    public void Dispose()
    {
        try { Dispatcher.InvokeShutdown(); } catch (Exception) { }
        _thread.Join(5000);
        Environment.SetEnvironmentVariable(Sandbox.Variable, null);
        try { Directory.Delete(Folder, true); } catch (Exception) { }
    }

    // ------------------------------------------------------------------ utilidades (en el hilo de WPF)

    public static void PumpUntil(Func<bool> condition, int timeoutMs = 15000)
    {
        var clock = Stopwatch.StartNew();
        while (!condition() && clock.ElapsedMilliseconds < timeoutMs)
        {
            var frame = new DispatcherFrame();
            Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.Background, () => frame.Continue = false);
            Dispatcher.PushFrame(frame);
            Thread.Sleep(5);
        }
        Assert.True(condition(), "no termina a tiempo");
    }

    public static void Pump() => PumpUntil(() => true);

    public static T WithHandle<T>(T window) where T : Window
    {
        new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle();
        return window;
    }

    public static void Click(ButtonBase button) => button.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));

    public static IEnumerable<DependencyObject> All(DependencyObject root)
    {
        yield return root;
        foreach (var child in LogicalTreeHelper.GetChildren(root).OfType<DependencyObject>())
            foreach (var d in All(child))
                yield return d;
    }

    public static T ById<T>(DependencyObject root, string id) where T : DependencyObject =>
        All(root).OfType<T>().First(e => AutomationProperties.GetAutomationId(e) == id);

    public static string Text(DependencyObject root) => string.Join("\n", All(root).OfType<TextBlock>().Select(t => t.Text));

    /// <summary>Pulsa el botón de aceptar de un aviso o confirmación (o lo cancela).</summary>
    public static bool? Answer(Window prompt, bool ok)
    {
        if (!ok)
            return false;
        Click(ById<Button>(prompt, "OkButton"));
        return null;
    }

    public static void Key(UIElement target, System.Windows.Input.Key key, bool preview = false)
    {
        var window = Window.GetWindow(target)!;
        new System.Windows.Interop.WindowInteropHelper(window).EnsureHandle();
        var source = System.Windows.Interop.HwndSource.FromHwnd(new System.Windows.Interop.WindowInteropHelper(window).Handle);
        target.RaiseEvent(new System.Windows.Input.KeyEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, source, 0, key) { RoutedEvent = preview ? System.Windows.Input.Keyboard.PreviewKeyDownEvent : System.Windows.Input.Keyboard.KeyDownEvent });
    }

    /// <summary>Cierra la ventana principal sin salir de la aplicación (como al cambiar de idioma).</summary>
    public static void CloseMain(MainWindow w)
    {
        var rebuilding = typeof(App.App).GetProperty(nameof(App.App.Rebuilding))!;
        rebuilding.SetValue(null, true);
        try { w.Close(); }
        finally { rebuilding.SetValue(null, false); }
    }
}

[CollectionDefinition("Wpf")]
public sealed class WpfCollection : ICollectionFixture<WpfFixture>;

[Collection("Wpf")]
public sealed class AppWindowTests(WpfFixture ui)
{
    private static RecorderSettings S => App.App.Settings;

    [Fact]
    public void La_ventana_principal_enseña_lo_guardado_y_guarda_lo_que_se_cambia()
    {
        ui.Run(() =>
        {
            S.MaxRecordingSeconds = 5405;
            var w = WpfFixture.WithHandle(new MainWindow());
            w.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
            Assert.Contains("[SOC_SANDBOX]", w.Title);
            Assert.Equal(("01", "30", "05"), (w.LimitHours.Text, w.LimitMinutes.Text, w.LimitSeconds.Text));
            Assert.Equal(ScreenTexts.LimitHint(5405), w.LimitHint.Text);
            Assert.Equal(Visibility.Visible, w.MonitorPanel.Visibility);
            Assert.False(w.StartupCheck.IsEnabled);   // aislado: sin arranque con Windows
            Assert.NotEmpty(w.EstimateText.Text);
            Assert.True(w.RecordButton.IsEnabled);
            Assert.False(w.StopButton.IsEnabled);

            // Todas las pantallas y una ventana.
            w.AllTile.IsChecked = true;
            Assert.Equal(TargetKind.AllMonitors, S.Target);
            Assert.Equal(Visibility.Visible, w.AllLabel.Visibility);
            w.WindowTile.IsChecked = true;
            Assert.Equal(TargetKind.Window, S.Target);
            Assert.Equal(Visibility.Visible, w.WindowAudioPanel.Visibility);
            Assert.Equal(Loc.Get("EstimateNoWindow"), w.EstimateText.Text);
            WpfFixture.Click(w.RefreshWindowsButton);
            if (w.WindowList.Items.Count > 0)
            {
                w.WindowList.SelectedIndex = 0;
                Assert.NotEqual(0, App.App.SelectedWindow);
            }
            w.WindowAudioCheck.IsChecked = !w.WindowAudioCheck.IsChecked;
            Assert.Equal(w.WindowAudioCheck.IsChecked, S.WindowAudio);
            w.WindowVolumeSlider.Value = 40;
            Assert.Equal(40, S.WindowVolume);
            w.MonitorTile.IsChecked = true;
            Assert.Equal(TargetKind.Monitor, S.Target);
            var monitor = WpfFixture.All(w.MonitorMap).OfType<RadioButton>().FirstOrDefault();
            if (monitor is not null)
            {
                monitor.IsChecked = false;
                monitor.IsChecked = true;
                Assert.False(string.IsNullOrEmpty(S.MonitorId));
            }

            // Sonido del equipo: nada, todo o una aplicación.
            foreach (var mode in new[] { SystemAudioMode.App, SystemAudioMode.None, SystemAudioMode.All })
            {
                w.SystemAudioCombo.SelectedItem = ((Choice<SystemAudioMode>[])w.SystemAudioCombo.ItemsSource).First(c => c.Value == mode);
                Assert.Equal(mode, S.SystemAudio);
                Assert.Equal(mode == SystemAudioMode.App ? Visibility.Visible : Visibility.Collapsed, w.AppCombo.Visibility);
            }
            w.OutputDeviceCombo.SelectedIndex = w.OutputDeviceCombo.Items.Count - 1;
            w.OutputDeviceCombo.SelectedIndex = 0;
            Assert.Null(S.OutputDeviceId);
            w.MicCheck.IsChecked = true;
            Assert.True(S.MicEnabled);
            Assert.True(w.MicVolumeSlider.IsEnabled);
            w.MicDeviceCombo.SelectedIndex = 0;
            Assert.Null(S.MicDeviceId);
            w.MicVolumeSlider.Value = 55;
            Assert.Equal(55, S.MicVolume);
            w.SystemVolumeSlider.Value = 70;
            Assert.Equal(70, S.SystemVolume);
            Assert.Equal(Loc.Format("Percent", 70), w.SystemVolumeText.Text);
            w.MicCheck.IsChecked = false;
            if (w.AppCombo.Items.Count > 0)
            {
                w.AppCombo.SelectedIndex = 0;
                Assert.NotNull(S.AppProcessName);
            }

            // Opciones y límite.
            w.CursorCheck.IsChecked = !w.CursorCheck.IsChecked;
            Assert.Equal(w.CursorCheck.IsChecked, S.ShowCursor);
            w.LimitMinutes.Text = "02";
            Assert.Equal(3600 + 120 + 5, S.MaxRecordingSeconds);
            w.LimitHours.Text = "00";
            w.LimitSeconds.Text = "00";
            w.LimitSeconds.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            Assert.Equal(120, S.MaxRecordingSeconds);
            Assert.Equal("02", w.LimitMinutes.Text);
            WpfFixture.CloseMain(w);
            Assert.Equal(w.Width, S.WindowWidth);
        });
    }

    [Fact]
    public void La_carpeta_se_comprueba_al_salir_de_la_casilla()
    {
        ui.Run(() =>
        {
            var w = WpfFixture.WithHandle(new MainWindow());
            ui.OnDialog = d => WpfFixture.Answer(d, ok: true);
            var good = Path.Combine(ui.Folder, "otra");
            Directory.CreateDirectory(good);
            w.FolderBox.Text = good;
            w.FolderBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
            Assert.Equal(good, S.OutputFolder);
            Assert.Equal(Loc.Get("FolderSaved"), w.StatusText.Text);
            w.FolderBox.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));   // igual: nada
            Assert.Empty(ui.Dialogs);

            w.FolderBox.Text = "no es una ruta";
            WpfFixture.Key(w.FolderBox, System.Windows.Input.Key.Enter);
            Assert.IsType<PromptWindow>(ui.Dialogs.Single());
            Assert.Equal(good, w.FolderBox.Text);   // vuelve a la que valía
            WpfFixture.Key(w.FolderBox, System.Windows.Input.Key.A);

            // Abrir una carpeta que ya no vale lo dice.
            S.OutputFolder = "no es una ruta";
            WpfFixture.Click(w.OpenFolderButton);
            Assert.Equal(2, ui.Dialogs.Count);
            WpfFixture.CloseMain(w);
        });
    }

    [Fact]
    public void Calidad_personalizada_abre_sus_opciones_y_las_guarda()
    {
        ui.Run(() =>
        {
            var w = WpfFixture.WithHandle(new MainWindow());
            ui.OnDialog = d =>
            {
                if (d is PromptWindow p)
                    return WpfFixture.Answer(p, ok: true);
                var q = (QualityWindow)d;
                var preset = WpfFixture.ById<ComboBox>(q, "QualityPresetCombo");
                preset.SelectedIndex = 1;            // alta
                var fps = WpfFixture.ById<ComboBox>(q, "FpsCombo");
                fps.SelectedIndex = 0;               // 15: ya no es un atajo
                var auto = WpfFixture.ById<CheckBox>(q, "AutoBitrateCheck");
                auto.IsChecked = false;
                auto.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                var mbps = WpfFixture.ById<TextBox>(q, "MbpsBox");
                mbps.Text = "abc";
                mbps.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));   // no vale: vuelve
                mbps.Text = "6,5";
                WpfFixture.Key(mbps, System.Windows.Input.Key.Enter);
                WpfFixture.ById<Slider>(q, "QualityLevelSlider").Value = 50;
                WpfFixture.ById<ComboBox>(q, "RateCombo").SelectedIndex = 0;
                Assert.NotEmpty(WpfFixture.ById<TextBlock>(q, "QualityEstimateText").Text);
                WpfFixture.Click(WpfFixture.ById<Button>(q, "SaveButton"));
                return ui.Results[q];
            };
            w.QualityCombo.SelectedItem = ((Choice<QualityPreset>[])w.QualityCombo.ItemsSource).First(c => c.Value == QualityPreset.Custom);
            Assert.Single(ui.Dialogs.OfType<QualityWindow>());
            Assert.Single(ui.Dialogs.OfType<PromptWindow>());   // «abc» no es un número
            Assert.Equal(15, S.CustomQuality.Fps);
            Assert.Equal(6.5, S.CustomQuality.VideoMbps);
            Assert.False(S.CustomQuality.AutoBitrate);
            Assert.Equal(QualityPreset.Custom, S.Quality);

            // Cancelar no cambia nada; volver a «compartir» rellena sus opciones.
            ui.OnDialog = _ => false;
            WpfFixture.Click(w.QualityButton);
            Assert.Equal(15, S.CustomQuality.Fps);
            w.QualityCombo.SelectedItem = ((Choice<QualityPreset>[])w.QualityCombo.ItemsSource).First(c => c.Value == QualityPreset.Share);
            Assert.Equal(QualityPreset.Share, S.Quality);
            Assert.Equal(QualityOptions.ForPreset(QualityPreset.Share).Fps, S.CustomQuality.Fps);
            WpfFixture.CloseMain(w);
        });
    }

    [Fact]
    public void Los_atajos_se_cambian_pulsandolos_y_se_vuelven_a_los_de_fabrica()
    {
        ui.Run(() =>
        {
            var w = WpfFixture.WithHandle(new MainWindow());
            WpfFixture.Key(w.StartHotkeyBox, System.Windows.Input.Key.F8, preview: true);
            if (System.Windows.Input.Keyboard.Modifiers == System.Windows.Input.ModifierKeys.None)
            {
                Assert.True("F8" == S.StartHotkey, $"{S.StartHotkey} / {w.HotkeyHint.Text}");
                Assert.Equal(Loc.Get("HotkeySaved"), w.HotkeyHint.Text);
                // El mismo para parar no vale.
                WpfFixture.Key(w.StopHotkeyBox, System.Windows.Input.Key.F8, preview: true);
                Assert.Equal(Loc.Get("ErrHotkeySame"), w.HotkeyHint.Text);
            }
            WpfFixture.Key(w.StartHotkeyBox, System.Windows.Input.Key.LeftCtrl, preview: true);    // solo un modificador: se espera
            WpfFixture.Key(w.StartHotkeyBox, System.Windows.Input.Key.Escape, preview: true);      // deja el que había
            WpfFixture.Key(w.StartHotkeyBox, System.Windows.Input.Key.Tab, preview: true);
            WpfFixture.Click(w.ResetHotkeysButton);
            Assert.Equal(SocScreenShare.Input.Hotkey.DefaultStart, S.StartHotkey);
            Assert.Equal(SocScreenShare.Input.Hotkey.DefaultStop, S.StopHotkey);
            WpfFixture.CloseMain(w);
        });
    }

    [Fact]
    public void Grabacion_automatica_y_sus_reglas()
    {
        ui.Run(() =>
        {
            var w = WpfFixture.WithHandle(new MainWindow());
            Assert.Equal(Loc.Get("AutoNoRules"), w.AutoSummaryText.Text);
            ui.OnDialog = d =>
            {
                if (d is PromptWindow p)
                    return WpfFixture.Answer(p, ok: true);
                var r = (AutoRulesWindow)d;
                var add = WpfFixture.ById<Button>(r, "AddRuleButton");
                WpfFixture.Click(add);
                // Sin aplicación no se puede guardar.
                WpfFixture.Click(WpfFixture.ById<Button>(r, "SaveButton"));
                Assert.False(ui.Results.ContainsKey(r));
                var app = WpfFixture.ById<TextBox>(r, "RuleAppBox");
                app.Text = @"C:\apps\Reunion.exe";
                app.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                var title = WpfFixture.ById<TextBox>(r, "RuleTitleBox");
                title.Text = "Sala";
                title.RaiseEvent(new RoutedEventArgs(UIElement.LostFocusEvent));
                WpfFixture.ById<ComboBox>(r, "RuleModeCombo").SelectedIndex = 1;
                var stop = WpfFixture.ById<CheckBox>(r, "RuleStopOnCloseCheck");
                stop.IsChecked = !stop.IsChecked;
                stop.RaiseEvent(new RoutedEventArgs(ButtonBase.ClickEvent));
                // Una segunda regla, que se borra.
                WpfFixture.Click(add);
                WpfFixture.Click(WpfFixture.ById<Button>(r, "DeleteRuleButton"));
                var list = WpfFixture.ById<ListBox>(r, "RuleList");
                Assert.Single(list.Items);
                list.SelectedIndex = 0;
                WpfFixture.Click(WpfFixture.ById<Button>(r, "SaveButton"));
                return ui.Results[r];
            };
            w.AutoRecordCheck.IsChecked = true;           // sin reglas: se abren
            Assert.True(S.AutoRecordEnabled);
            var rule = Assert.Single(S.AutoRules);
            Assert.Equal("Reunion", rule.ProcessName);
            Assert.Equal("Sala", rule.Title);
            Assert.Equal(TitleMatch.Regex, rule.TitleMode);
            Assert.Equal(Loc.Format("AutoSummary", 1, 1) + " · " + Loc.Get("ModeSandbox"), w.AutoSummaryText.Text);
            Assert.False(App.App.Auto.IsWatching);       // aislado: sin vigilancia
            w.AutoRecordCheck.IsChecked = false;
            Assert.False(S.AutoRecordEnabled);
            WpfFixture.CloseMain(w);
        });
    }

    [Fact]
    public void Grabar_sin_ventana_elegida_o_sin_carpeta_avisa_y_no_graba()
    {
        ui.Run(() =>
        {
            var w = WpfFixture.WithHandle(new MainWindow());
            ui.OnDialog = d => WpfFixture.Answer(d, ok: true);
            S.OutputFolder = "no es una ruta";
            WpfFixture.Click(w.RecordButton);
            WpfFixture.PumpUntil(() => ui.Dialogs.Count == 1);
            Assert.Contains(Loc.Get("ErrorTitle"), ui.Dialogs[0].Title);
            Assert.False(App.App.Controller.Machine.IsBusy);
            WpfFixture.Click(w.PauseButton);
            WpfFixture.Click(w.StopButton);
            WpfFixture.Click(w.CopyFileButton);    // sin grabación: nada
            WpfFixture.Click(w.PlayButton);
            WpfFixture.Click(w.ShowInFolderButton);
            WpfFixture.Pump();
            Assert.Single(ui.Dialogs);
            WpfFixture.CloseMain(w);
        });
    }

    [Fact]
    public void La_ultima_grabacion_se_enseña_y_el_contador_avanza()
    {
        ui.Run(() =>
        {
            var w = WpfFixture.WithHandle(new MainWindow());
            var plan = new EncodingPlan(1280, 720, 30, 4_000_000, 128_000);
            var r = new RecordingResult(Path.Combine(ui.Folder, "v.mp4"), TimeSpan.FromSeconds(3), 2_000_000, 90, 0, true, true, true, plan, null);
            w.ShowResult(r);
            Assert.Equal(Visibility.Visible, w.LastCard.Visibility);
            Assert.Equal("v.mp4", w.LastNameText.Text);
            Assert.Equal(ScreenTexts.LastInfo(r.Bytes, r.Duration, plan, true), w.LastInfoText.Text);
            Assert.Equal("00:00:03", w.TimerText.Text);
            w.ShowStatus("hola");
            Assert.Equal("hola", w.StatusText.Text);
            WpfFixture.CloseMain(w);
        });
    }

    [Fact]
    public void Los_botones_de_la_cabecera_abren_sus_ventanas()
    {
        ui.Run(() =>
        {
            var w = WpfFixture.WithHandle(new MainWindow());
            WpfFixture.Click(w.GuideButton);
            Assert.IsType<GuideWindow>(ui.Dialogs[^1]);
            WpfFixture.Click(w.NewsButton);
            Assert.IsType<WhatsNewWindow>(ui.Dialogs[^1]);
            WpfFixture.Click(w.AboutButton);
            Assert.IsType<AboutWindow>(ui.Dialogs[^1]);
            WpfFixture.Click(w.AutoRulesButton);
            Assert.IsType<AutoRulesWindow>(ui.Dialogs[^1]);
            // El botón del idioma abre los cinco; cerrarlo sin elegir no cambia nada.
            WpfFixture.Click(w.LanguageButton);
            Assert.IsType<LanguageWindow>(ui.Dialogs[^1]);
            Assert.Equal("es", Loc.Language);
            ui.OnDialog = d => { WpfFixture.Click(WpfFixture.ById<Button>(d, "FrenchButton")); return null; };
            WpfFixture.Click(w.LanguageButton);
            Assert.Equal("fr", Loc.Language);
            WpfFixture.CloseMain(w);
        });
    }

    [Fact]
    public void La_guia_avanza_retrocede_y_su_ultimo_paso_avisa_sin_arranque_con_Windows()
    {
        ui.Run(() =>
        {
            ui.OnDialog = d => WpfFixture.Answer(d, ok: true);
            var g = WpfFixture.WithHandle(new GuideWindow());
            var next = WpfFixture.ById<Button>(g, "GuideNextButton");
            var back = WpfFixture.ById<Button>(g, "GuideBackButton");
            Assert.False(back.IsEnabled);
            Assert.Contains(Loc.Get("GuideDone"), WpfFixture.Text(g));   // la carpeta vale
            WpfFixture.Click(next);
            WpfFixture.Click(next);
            S.MicEnabled = true;
            WpfFixture.Click(back);
            WpfFixture.Click(next);
            WpfFixture.Click(next);
            WpfFixture.Click(WpfFixture.ById<Button>(g, "GuideActionButton"));
            Assert.Contains(Loc.Get("StartupUnavailable"), WpfFixture.Text(ui.Dialogs.Single()));
            WpfFixture.Click(next);   // terminar cierra
            S.MicEnabled = false;
            _ = GuideWindow.MicrophoneAllowed();
        });
    }

    [Fact]
    public void El_selector_ensena_los_cinco_idiomas()
    {
        ui.Run(() =>
        {
            // Los cinco, en su orden, con su bandera y su nombre; el activo va relleno de marca.
            var picker = new LanguagePicker();
            var buttons = picker.Children.OfType<Button>().ToList();
            Assert.Equal(Loc.Languages, buttons.Select(b => (string)b.Tag));
            Assert.Equal(["Español", "English", "Français", "Italiano", "Português (Brasil)"],
                buttons.Select(b => ((StackPanel)b.Content).Children.OfType<TextBlock>().Single().Text));
            Assert.All(buttons, b => Assert.NotNull(((StackPanel)b.Content).Children.OfType<Image>().Single().Source));
            Assert.Same(picker.FindResource("Primary"), picker["es"].Background);
            Assert.All(buttons.Skip(1), b => Assert.NotSame(picker.FindResource("Primary"), b.Background));
            // Cabe entero en el sitio que tiene en el diálogo (340 menos márgenes): no se corta.
            picker.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Assert.InRange(picker.DesiredSize.Width, 150, 256);
        });
    }

    [Theory]
    [InlineData("fr")]
    [InlineData("it")]
    [InlineData("pt-BR")]
    public void Las_ventanas_se_abren_en_los_idiomas_nuevos(string language)
    {
        ui.Run(() =>
        {
            Loc.Use(language);
            var main = WpfFixture.WithHandle(new MainWindow());
            Assert.Contains(Loc.Table(language)["TargetTitle"], WpfFixture.Text(main));
            WpfFixture.CloseMain(main);
            Assert.Contains(Loc.Table(language)["LegalText1"], WpfFixture.Text(new AboutWindow()));
            Assert.Contains(Loc.Table(language)["GuideFolderTitle"], WpfFixture.Text(new GuideWindow()));
            Assert.NotEmpty(WpfFixture.Text(new WhatsNewWindow()));
            Loc.Use("es");
        });
    }

    [Fact]
    public void Novedades_acerca_de_y_avisos()
    {
        ui.Run(() =>
        {
            var news = new WhatsNewWindow();
            Assert.NotEmpty(WpfFixture.Text(news));
            WpfFixture.Click(WpfFixture.ById<Button>(news, "CloseButton"));
            var about = WpfFixture.WithHandle(new AboutWindow());
            WpfFixture.Click(about.NewsButton);
            Assert.IsType<WhatsNewWindow>(ui.Dialogs[^1]);
            WpfFixture.Click(about.Languages["es"]);   // ya está en español
            WpfFixture.Pump();
            Assert.Equal("es", Loc.Language);
            WpfFixture.Click(about.Languages["en"]);
            WpfFixture.PumpUntil(() => ui.Dialogs[^1] is AboutWindow);
            Assert.Equal("en", Loc.Language);
            WpfFixture.Click(((AboutWindow)ui.Dialogs[^1]).CloseButton);

            ui.OnDialog = d => WpfFixture.Answer(d, ok: true);
            PromptWindow.Alert(null, "t", "aviso");
            Assert.True(PromptWindow.Confirm(null, "t", "¿seguro?", danger: true));
            ui.OnDialog = d => WpfFixture.Answer(d, ok: false);
            Assert.False(PromptWindow.Confirm(about, "t", "¿seguro?", danger: false));
        });
    }

    // ------------------------------------------------------------------ la aplicación

    [Fact]
    public void Menu_de_la_bandeja_y_sus_acciones_sin_grabar()
    {
        ui.Run(() =>
        {
            var app = (App.App)WpfApplication.Current;
            ui.OnDialog = d => WpfFixture.Answer(d, ok: true);
            var menu = app.BuildTrayMenu();
            Assert.Equal(6, menu.Items.Count);
            Assert.IsType<Separator>(menu.Items[1]);
            app.Execute(TrayCommand.Pause);    // sin grabación: nada
            app.Execute(TrayCommand.Resume);
            app.Execute(TrayCommand.Stop);
            app.Execute(TrayCommand.ToggleAuto);
            Assert.True(S.AutoRecordEnabled);
            app.Execute(TrayCommand.ToggleAuto);
            Assert.False(S.AutoRecordEnabled);
            // Grabar con una carpeta que no vale: avisa y no graba.
            S.OutputFolder = "no es una ruta";
            ((MenuItem)menu.Items[0]).RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            WpfFixture.PumpUntil(() => ui.Dialogs.Count == 1);
            app.OnHotkey(MessageWindow.StartId);
            WpfFixture.PumpUntil(() => ui.Dialogs.Count == 2);
            app.OnHotkey(MessageWindow.StopId);
            Assert.False(App.App.Controller.Machine.IsBusy);
            Assert.False(app.KeepsRunningInTray);
            app.NotifyStillInTray();
            app.UpdateTray();
            App.App.ApplyHotkeys();
            Assert.Null(App.App.HotkeyProblem);
        });
    }

    [Fact]
    public void Arranque_la_guia_la_primera_vez_y_las_novedades_al_cambiar_de_version()
    {
        ui.Run(() =>
        {
            var app = (App.App)WpfApplication.Current;
            S.GuideShown = false;
            app.ShowFirstRunWindows();
            Assert.IsType<GuideWindow>(ui.Dialogs[^1]);
            S.LastSeenVersion = "2000.1.1.0";
            app.ShowFirstRunWindows();
            Assert.IsType<WhatsNewWindow>(ui.Dialogs[^1]);
            var count = ui.Dialogs.Count;
            app.ShowFirstRunWindows();
            Assert.Equal(count, ui.Dialogs.Count);
            Loc.Use("en");
            app.OnLanguageChanged();
            Assert.Equal("en", S.Language);
            S.Language = "es";

            // Un error inesperado se avisa; si el aviso falla, se apunta.
            app.GuardAgainstCrashes();
            app.Alert("t", "x");
            Assert.IsType<PromptWindow>(ui.Dialogs[^1]);
            ui.OnDialog = _ => throw new InvalidOperationException("aviso roto");
            app.Alert("t", "x");
            Assert.Contains("aviso roto", File.ReadAllText(AppLog.FilePath));
        });
    }

    [Fact]
    public void Tema_claro_y_oscuro_y_piezas_de_la_interfaz()
    {
        ui.Run(() =>
        {
            var r = WpfApplication.Current.Resources;
            ThemeManager.Apply(true);
            var dark = ((System.Windows.Media.SolidColorBrush)r["PageBackground"]).Color;
            ThemeManager.Apply(false);
            Assert.NotEqual(dark, ((System.Windows.Media.SolidColorBrush)r["PageBackground"]).Color);
            ThemeManager.Apply();
            var w = WpfFixture.WithHandle(new Window());
            ThemeManager.ApplyToWindow(w);
            ThemeManager.ApplyToWindow(new Window());
            ThemeManager.ExcludeAllFromCapture(false);
            w.Close();
            Assert.Equal(Loc.Get("AppTitle"), new TExtension("AppTitle").ProvideValue(null!));
            Assert.Equal(string.Empty, new TExtension().Key);
            var clicked = false;
            var item = TrayIcon.Item("t", "\uE710", () => clicked = true, enabled: true, danger: true);
            item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Assert.True(clicked);
            Assert.NotNull(TrayIcon.Separator().Style);
            Assert.False(WindowsStartup.IsAvailable);
            Assert.False(WindowsStartup.Set(true));
            Assert.Equal("\"C:\\a.exe\" --tray", WindowsStartup.Command(@"C:\a.exe"));
            Assert.True(Sandbox.IsOn);
            Assert.Equal(ui.Folder, Sandbox.Folder);
        });
    }
}

/// <summary>La línea de órdenes sin grabar: versión, ayuda, comprobar un MP4 y los errores previsibles.</summary>
public sealed class ConsoleModeTests : IDisposable
{
    private readonly string _language = Loc.Language;
    private readonly StringWriter _out = new();
    private readonly StringWriter _err = new();
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "scs-tests", "cli-" + Guid.NewGuid().ToString("N"));

    public ConsoleModeTests()
    {
        Loc.Use("en");
        Directory.CreateDirectory(_folder);
    }

    public void Dispose()
    {
        Loc.Use(_language);
        try { Directory.Delete(_folder, true); } catch (Exception) { }
    }

    private int Run(params string[] args) => Run(new RecorderSettings { OutputFolder = _folder }, args);

    private int Run(RecorderSettings s, params string[] args) =>
        ConsoleMode.RunAsync(CommandLine.Parse(args), s, _out, _err).GetAwaiter().GetResult();

    [Fact]
    public void Version_y_ayuda()
    {
        Assert.Equal(0, Run("--version"));
        Assert.Contains(WhatsNew.CurrentVersion(), _out.ToString());
        Assert.Equal(0, Run("--help"));
        Assert.Contains(Loc.Get("CliHelp"), _out.ToString());
        Assert.Equal(2, Run("--record", "abc"));
        Assert.NotEmpty(_err.ToString());
        // La entrada de verdad (la del exe): se engancha a la consola de quien la lanza.
        Assert.Equal(0, ConsoleMode.Run(["--version"], new RecorderSettings { OutputFolder = _folder }));
    }

    [Fact]
    public void Comprobar_un_fichero_que_no_existe_o_que_no_es_un_MP4()
    {
        Assert.Equal(1, Run("--probe", Path.Combine(_folder, "no.mp4")));
        Assert.Contains(Loc.Format("CliFileNotFound", Path.Combine(_folder, "no.mp4")), _err.ToString());
        var bad = Path.Combine(_folder, "malo.mp4");
        File.WriteAllText(bad, "no es un vídeo");
        Assert.NotEqual(0, Run("--probe", bad));
    }

    [Fact]
    public void Grabar_sin_lo_necesario_falla_antes_de_empezar()
    {
        Assert.Equal(2, Run("--record", "1", "--target", "window", "--window", "ninguna ventana se llama así " + Guid.NewGuid()));
        Assert.Equal(2, Run("--record", "1", "--monitor", "99"));
        Assert.Equal(1, Run(new RecorderSettings { OutputFolder = "no es una ruta" }, "--record", "1"));
        Assert.Contains(Loc.Format("ErrFolderNotAbsolute", "no es una ruta"), _err.ToString());
    }

    [Fact]
    public void Automatica_con_una_regla_que_no_vale_o_sin_ventana_a_tiempo()
    {
        Assert.Equal(2, Run("--auto", ""));
        Assert.Equal(2, Run("--auto", "programa", "--title", "(", "--regex"));   // la expresión no vale
        Assert.Equal(1, Run("--auto", "programa-que-no-existe-" + Guid.NewGuid().ToString("N")[..8], "--timeout", "1"));
        Assert.Contains(Loc.Format("CliAutoTimeout", 1), _err.ToString());
    }

    [Fact]
    public void La_peticion_del_motor_sale_de_los_ajustes()
    {
        var s = new RecorderSettings { OutputFolder = _folder, Target = TargetKind.Monitor, SystemAudio = SystemAudioMode.All, SystemVolume = 50, MicEnabled = true };
        var request = RecordingController.BuildRequest(s, new Selection(0, null), new DateTime(2026, 11, 27, 10, 0, 0));
        Assert.StartsWith(_folder, request.OutputPath);
        Assert.Equal(SystemAudioMode.All, request.Audio.SystemMode);
        Assert.Equal(0.5f, request.Audio.SystemGain);
        s.Target = TargetKind.Window;
        var ex = Assert.Throws<RecorderException>(() => RecordingController.BuildRequest(s, new Selection(0, null)));
        Assert.Equal("ErrNoWindowChosen", ex.Key);
        s.OutputFolder = "no es una ruta";
        Assert.Throws<RecorderException>(() => RecordingController.BuildRequest(s, new Selection(0, null)));
        s.OutputFolder = _folder;
        s.Target = TargetKind.Monitor;
        s.SystemAudio = SystemAudioMode.App;
        s.AppProcessName = "programa-que-no-existe";
        Assert.Null(RecordingController.BuildRequest(s, new Selection(0, null)).Audio.AppProcessId);
        Assert.Equal(Loc.Format("CliFileNotFound", "y"), RecordingController.Text("CliFileNotFound", "y"));
    }
}

/// <summary>
/// Grabar de verdad desde la aplicación (solo con <c>SOC_SCS_INTEGRATION=1</c>): la ventana sigue a la
/// grabación (botones, contador, última grabación) y la línea de órdenes graba y comprueba el MP4.
/// Sin sonido: aquí no suena nada.
/// </summary>
[Collection("Wpf")]
public sealed class AppRecordingTests(WpfFixture ui)
{
    [IntegrationFact]
    public void La_ventana_sigue_a_una_grabacion_con_pausa_y_limite()
    {
        ui.Run(() =>
        {
            var s = App.App.Settings;
            s.Target = TargetKind.Monitor;
            s.SystemAudio = SystemAudioMode.None;
            s.MicEnabled = false;
            s.MaxRecordingSeconds = 2;   // para sola al llegar
            var w = WpfFixture.WithHandle(new MainWindow());
            var c = App.App.Controller;
            var start = c.StartAsync(s, new Selection(0, null));
            WpfFixture.PumpUntil(() => start.IsCompleted);
            Assert.True(c.Machine.CanStop, "no empieza a grabar");
            WpfFixture.PumpUntil(() => !w.RecordButton.IsEnabled && w.StopButton.IsEnabled);
            c.SetSystemGain(50);
            c.SetMicGain(50);
            WpfFixture.Click(w.PauseButton);
            WpfFixture.PumpUntil(() => c.Machine.State == RecordingState.Paused);
            Assert.False(c.Pause());
            Assert.True(c.Resume());
            Assert.False(c.Resume());
            Assert.True(c.Pause());
            WpfFixture.Click(w.PauseButton);
            WpfFixture.PumpUntil(() => c.Machine.State == RecordingState.Recording);
            WpfFixture.PumpUntil(() => w.TimerText.Text != "00:00:00");
            WpfFixture.PumpUntil(() => !c.Machine.IsBusy && c.LastResult is not null, 20000);
            var r = c.LastResult!;
            Assert.True(File.Exists(r.Path));
            Assert.Equal(Visibility.Visible, w.LastCard.Visibility);
            Assert.Equal(Path.GetFileName(r.Path), w.LastNameText.Text);
            Assert.True(w.RecordButton.IsEnabled);
            Assert.Null(c.StopAsync().Result);   // ya parada
            WpfFixture.CloseMain(w);
            s.MaxRecordingSeconds = 0;
        });
    }

    [IntegrationFact]
    public void La_linea_de_ordenes_graba_un_segundo_y_comprueba_el_MP4()
    {
        var folder = Path.Combine(ui.Folder, "cli");
        Directory.CreateDirectory(folder);
        var output = new StringWriter();
        var error = new StringWriter();
        var code = ConsoleMode.RunAsync(CommandLine.Parse(["--record", "1", "--no-audio", "--monitor", "1", "--fps", "30", "--out", Path.Combine(folder, "cli")]),
            new RecorderSettings { OutputFolder = folder }, output, error).GetAwaiter().GetResult();
        Assert.True(code == 0, error.ToString());
        Assert.True(File.Exists(Path.Combine(folder, "cli.mp4")));
        Assert.Contains(Loc.Get("CliProbeOk"), output.ToString());
    }
}
