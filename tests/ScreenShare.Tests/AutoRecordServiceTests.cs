using System.Windows.Threading;
using SocScreenShare.App.Services;
using SocScreenShare.AutoRecord;
using SocScreenShare.Capture;
using SocScreenShare.Engine;
using SocScreenShare.Localization;
using SocScreenShare.Recording;
using SocScreenShare.Settings;
using SocScreenShare.Video;

namespace SocScreenShare.Tests;

/// <summary>
/// La grabación automática de la aplicación con un vigilante de ventanas falso y un grabador falso:
/// la decisión (empezar, pasar a otra ventana, parar, pausar detrás y seguir delante) sin grabar
/// nada ni mirar las ventanas de verdad (el modo aislado apaga el vigilante de Windows).
/// </summary>
[Collection("Wpf")]
public sealed class AutoRecordServiceTests(WpfFixture ui)
{
    private sealed class FakeWatcher : IWindowWatcher
    {
        public event Action<WindowEventKind, nint, WindowInfo?>? WindowEvent;
        public event Action? FocusChanged;
        public bool Disposed { get; private set; }
        public void Raise(WindowEventKind kind, nint hwnd, WindowInfo? info) => WindowEvent?.Invoke(kind, hwnd, info);
        public void Focus() => FocusChanged?.Invoke();
        public void Dispose() => Disposed = true;
    }

    private sealed class FakeTarget : IAutoRecordTarget
    {
        public RecordingStateMachine Machine { get; } = new();
        public bool IsAutomatic { get; private set; }
        public event Action? StateChanged;
        public event Action<nint>? AutoWindowClosed;
        public bool FailStart { get; set; }
        public bool ThrowStart { get; set; }
        public int FailSwitches { get; set; }
        public bool EmptyStop { get; set; }
        public List<string> Calls { get; } = [];

        public Task StartAsync(RecorderSettings settings, Selection selection, bool automatic = false)
        {
            Calls.Add($"start {selection.Window} {settings.Target} {automatic}");
            if (ThrowStart)
                throw new InvalidOperationException("falla al empezar");
            Machine.TryStart();
            if (FailStart)
                Machine.Failed();
            else
            {
                Machine.Started();
                IsAutomatic = automatic;
            }
            return Task.CompletedTask;
        }

        public Task<bool> SwitchWindowAsync(nint hwnd)
        {
            Calls.Add($"switch {hwnd}");
            if (FailSwitches > 0)
            {
                FailSwitches--;
                return Task.FromResult(false);
            }
            return Task.FromResult(true);
        }

        public Task<RecordingResult?> StopAsync()
        {
            Calls.Add("stop");
            Machine.TryStop();
            Machine.Stopped();
            IsAutomatic = false;
            StateChanged?.Invoke();
            return Task.FromResult(EmptyStop ? null : new RecordingResult(@"C:\videos\auto.mp4", TimeSpan.FromSeconds(3), 10, 90, 0, true, true, true, null!, null));
        }

        public bool Pause()
        {
            Calls.Add("pause");
            return Machine.TryPause();
        }

        public bool Resume()
        {
            Calls.Add("resume");
            return Machine.TryResume();
        }

        public void CloseWindow(nint hwnd) => AutoWindowClosed?.Invoke(hwnd);
        public void Changed() => StateChanged?.Invoke();
    }

    private static WindowInfo Window(nint hwnd, string title, bool owner = false) =>
        new(hwnd, title, 4242, "AppReunion", true, false, false, owner, false, new RectI(0, 0, 800, 600));

    private static (AutoRecordService Service, FakeTarget Target, List<FakeWatcher> Watchers, List<string> Toasts, RecorderSettings Settings)
        Make(Func<nint, bool?>? inFront = null, bool pauseInBackground = true)
    {
        var settings = new RecorderSettings
        {
            AutoRecordEnabled = true,
            AutoRules = [new AutoRecordRule { ProcessName = "AppReunion.exe", Title = "Reunión", PauseInBackground = pauseInBackground }],
        };
        var target = new FakeTarget();
        var watchers = new List<FakeWatcher>();
        var service = new AutoRecordService(target, () => settings, Dispatcher.CurrentDispatcher,
            () => { var w = new FakeWatcher(); watchers.Add(w); return w; }, inFront, TimeSpan.FromMilliseconds(1));
        var toasts = new List<string>();
        service.Toast += (title, text) => toasts.Add(title + ": " + text);
        return (service, target, watchers, toasts, settings);
    }

    /// <summary>Deja correr lo que está en la cola del hilo de la interfaz (los avisos del vigilante).</summary>
    private static void DoEvents()
    {
        var frame = new DispatcherFrame();
        Dispatcher.CurrentDispatcher.BeginInvoke(DispatcherPriority.ContextIdle, () => frame.Continue = false);
        Dispatcher.PushFrame(frame);
    }

    private static void Settle(AutoRecordService service)
    {
        DoEvents();
        WpfFixture.PumpUntil(() => service.Pending.IsCompleted);
        DoEvents();
    }

    [Fact]
    public void Con_el_vigilante_falso_vigila_en_el_modo_aislado_y_se_apaga_sin_reglas()
    {
        ui.Run(() =>
        {
            var (service, _, watchers, _, settings) = Make();
            Assert.False(service.IsWatching);
            service.Refresh();
            Assert.True(service.IsWatching);
            service.Refresh();   // ya vigila: no crea otro
            Assert.Single(watchers);
            settings.AutoRecordEnabled = false;
            service.Refresh();
            Assert.False(service.IsWatching);
            Assert.True(watchers[0].Disposed);
            settings.AutoRecordEnabled = true;
            service.Refresh();
            service.Dispose();
            Assert.True(watchers[1].Disposed);
            Assert.False(service.IsWatching);
        });
    }

    [Fact]
    public void Un_error_al_empezar_se_apunta_y_no_tumba_la_vigilancia_y_sin_grabar_el_foco_no_hace_nada()
    {
        ui.Run(() =>
        {
            var (service, target, watchers, toasts, _) = Make(inFront: _ => false);
            using (service)
            {
                service.Refresh();
                var w = watchers[0];
                w.Focus();   // sin grabación automática: no pausa nada
                Settle(service);
                Assert.DoesNotContain("pause", target.Calls);
                target.ThrowStart = true;
                w.Raise(WindowEventKind.Shown, 11, Window(11, "Reunión semanal"));
                Settle(service);
                Assert.Contains(target.Calls, c => c.StartsWith("start 11"));
                Assert.True(service.IsWatching);
                Assert.Empty(toasts);
            }
        });
    }

    [Fact]
    public void Una_expresion_que_tarda_demasiado_no_cumple_la_regla()
    {
        var rule = new AutoRecordRule { ProcessName = "AppReunion", Title = "^(a+)+$", TitleMode = TitleMatch.Regex };
        Assert.False(AutoRecordMatcher.Matches(rule, Window(1, new string('a', 40) + "!")));
        Assert.True(AutoRecordMatcher.Matches(rule, Window(1, "aaa")));
    }

    [Fact]
    public void Sin_grabar_no_se_pasa_a_otra_ventana()
    {
        ui.Run(() => Assert.False(App.App.Controller.SwitchWindowAsync(1).Result));
    }

    [Fact]
    public void Sin_vigilante_falso_el_modo_aislado_no_vigila()
    {
        ui.Run(() =>
        {
            var settings = new RecorderSettings { AutoRecordEnabled = true, AutoRules = [new AutoRecordRule { ProcessName = "AppReunion" }] };
            using var service = new AutoRecordService(new FakeTarget(), () => settings, Dispatcher.CurrentDispatcher);
            service.Refresh();
            Assert.False(service.IsWatching);
        });
    }

    [Fact]
    public void Graba_la_ventana_de_la_regla_pasa_a_la_segunda_vuelve_y_para_al_cerrarse()
    {
        ui.Run(() =>
        {
            var (service, target, watchers, toasts, _) = Make();
            service.Refresh();
            var w = watchers[0];
            w.Raise(WindowEventKind.Shown, 10, Window(10, "Otra cosa"));   // no cumple la regla
            Settle(service);
            Assert.Empty(target.Calls);

            w.Raise(WindowEventKind.Shown, 11, Window(11, "Reunión semanal"));
            Settle(service);
            Assert.Equal(["start 11 Window True"], target.Calls);
            Assert.Equal([Loc.Get("AutoStartedTitle") + ": " + Loc.Format("AutoStartedText", "Reunión semanal")], toasts);

            w.Raise(WindowEventKind.Shown, 12, Window(12, "Reunión: conexión"));
            Settle(service);
            Assert.Equal("switch 12", target.Calls[^1]);

            target.CloseWindow(12);   // el motor avisa de que se cerró la que grababa: vuelve a la primera
            Settle(service);
            Assert.Equal("switch 11", target.Calls[^1]);

            w.Raise(WindowEventKind.Destroyed, 11, null);
            Settle(service);
            Assert.Equal("stop", target.Calls[^1]);
            Assert.Equal(Loc.Get("AutoStoppedTitle") + ": " + Loc.Format("AutoStoppedText", "auto.mp4"), toasts[^1]);
            service.Dispose();
        });
    }

    [Fact]
    public void Si_no_puede_pasar_a_la_otra_ventana_sigue_con_la_de_antes_y_si_no_empieza_olvida()
    {
        ui.Run(() =>
        {
            var (service, target, watchers, toasts, _) = Make();
            service.Refresh();
            var w = watchers[0];
            w.Raise(WindowEventKind.Shown, 21, Window(21, "Reunión"));
            Settle(service);
            target.FailSwitches = 1;
            w.Raise(WindowEventKind.Shown, 22, Window(22, "Reunión 2"));
            Settle(service);
            // Falla el paso a la 22: la decisión es volver a la 21, que sí va.
            Assert.Equal(["start 21 Window True", "switch 22", "switch 21"], target.Calls);

            target.EmptyStop = true;   // al parar no queda fichero: sin aviso
            w.Raise(WindowEventKind.Destroyed, 21, null);
            Settle(service);
            Assert.Equal("stop", target.Calls[^1]);
            Assert.Single(toasts);

            target.FailStart = true;   // no llega a empezar: ni aviso ni se queda con la ventana
            w.Raise(WindowEventKind.Shown, 23, Window(23, "Reunión"));
            Settle(service);
            Assert.Equal("start 23 Window True", target.Calls[^1]);
            Assert.Single(toasts);
            target.FailStart = false;
            target.Changed();
            w.Raise(WindowEventKind.Shown, 24, Window(24, "Reunión"));
            Settle(service);
            Assert.Equal("start 24 Window True", target.Calls[^1]);
            service.Dispose();
        });
    }

    [Fact]
    public void Pausa_cuando_la_aplicacion_queda_detras_y_sigue_cuando_vuelve()
    {
        ui.Run(() =>
        {
            bool? front = true;
            var (service, target, watchers, _, _) = Make(_ => front);
            service.Refresh();
            var w = watchers[0];
            w.Focus();   // sin grabación automática: nada
            Thread.Sleep(20);
            DoEvents();
            w.Raise(WindowEventKind.Shown, 31, Window(31, "Reunión"));
            Settle(service);

            front = false;
            w.Focus();
            WpfFixture.PumpUntil(() => target.Calls[^1] == "pause");
            Assert.Equal(RecordingState.Paused, target.Machine.State);

            front = null;   // no se sabe (el primer plano es nuestro): no toca nada
            w.Focus();
            Thread.Sleep(20);
            DoEvents();
            Assert.Equal(RecordingState.Paused, target.Machine.State);

            front = true;
            w.Focus();
            WpfFixture.PumpUntil(() => target.Calls[^1] == "resume");
            Assert.Equal(RecordingState.Recording, target.Machine.State);
            service.Dispose();
        });
    }

    [Fact]
    public void Una_pausa_a_mano_no_se_quita_sola_y_un_fallo_al_mirar_no_rompe_nada()
    {
        ui.Run(() =>
        {
            var calls = 0;
            var (service, target, watchers, _, _) = Make(_ => ++calls == 1 ? throw new InvalidOperationException("prueba") : true, pauseInBackground: false);
            service.Refresh();
            var w = watchers[0];
            w.Raise(WindowEventKind.Shown, 41, Window(41, "Reunión"));
            Settle(service);
            w.Focus();   // el primero lanza: se apunta y sigue
            WpfFixture.PumpUntil(() => calls == 1);
            target.Pause();   // a mano
            w.Focus();
            WpfFixture.PumpUntil(() => calls == 2);
            Thread.Sleep(20);
            DoEvents();
            Assert.Equal(RecordingState.Paused, target.Machine.State);
            Assert.True(AutoRecordService.WindowInFront(0) is null);
            service.Dispose();
        });
    }
}

/// <summary>El menú común de los cuadros de texto (General 6.14).</summary>
[Collection("Wpf")]
public sealed class TextMenuTests(WpfFixture ui)
{
    [Fact]
    public void Los_cuadros_de_texto_llevan_cortar_copiar_pegar_y_seleccionar_todo_en_su_idioma()
    {
        ui.Run(() =>
        {
            TextMenu.Install(Loc.Get);
            var box = new System.Windows.Controls.TextBox { Text = "hola" };
            TextMenu.Attach(box);
            var menu = box.ContextMenu!;
            var items = menu.Items.OfType<System.Windows.Controls.MenuItem>().ToList();
            Assert.Equal(["Cortar", "Copiar", "Pegar", "Seleccionar todo"], items.Select(i => (string)i.Header));
            Assert.Equal([System.Windows.Input.ApplicationCommands.Cut, System.Windows.Input.ApplicationCommands.Copy,
                System.Windows.Input.ApplicationCommands.Paste, System.Windows.Input.ApplicationCommands.SelectAll], items.Select(i => i.Command));
            Assert.All(items, i => Assert.Same(box, i.CommandTarget));
            Assert.Equal([TextMenu.GlyphCut, TextMenu.GlyphCopy, TextMenu.GlyphPaste, TextMenu.GlyphSelectAll],
                items.Select(i => ((System.Windows.Controls.TextBlock)i.Icon).Text));
            Assert.Single(menu.Items.OfType<System.Windows.Controls.Separator>());
            Loc.Use("en");
            TextMenu.Refresh(menu);
            Assert.Equal(["Cut", "Copy", "Paste", "Select all"], items.Select(i => (string)i.Header));
            TextMenu.Attach(box);   // ya tiene menú: no lo cambia
            Assert.Same(menu, box.ContextMenu);

            // Al cargarse, cualquier cuadro lo recibe solo (también las contraseñas).
            var password = new System.Windows.Controls.PasswordBox();
            password.RaiseEvent(new System.Windows.RoutedEventArgs(System.Windows.FrameworkElement.LoadedEvent));
            Assert.Equal("Cut", (string)((System.Windows.Controls.MenuItem)password.ContextMenu!.Items[0]).Header);

            Loc.Use("es");
            MenuShots.Save("ScreenShare", () =>
            {
                var sample = new System.Windows.Controls.TextBox { Text = "Texto de ejemplo" };
                sample.SelectAll();
                return TextMenu.Build(sample);
            });
        });
    }
}

/// <summary>
/// Capturas del menú de los cuadros de texto en claro y oscuro, dibujadas fuera de pantalla (sin abrir
/// ningún menú de verdad ni tocar el foco): solo con <c>SOC_MENU_SHOTS=carpeta</c>.
/// </summary>
internal static class MenuShots
{
    private static readonly (string Key, string Light, string Dark)[] Palette =
    [
        ("CardBackground", "#FFFFFF", "#201F27"),
        ("Separator", "#C7C4D8", "#48454F"),
        ("TextPrimary", "#191C1D", "#E6E1E9"),
        ("SelectionSurface", "#E4E1FF", "#2E2A55"),
        ("PrimaryText", "#3525CD", "#A9A3FF"),
    ];

    public static void Save(string app, Func<System.Windows.Controls.ContextMenu> make)
    {
        if (Environment.GetEnvironmentVariable("SOC_MENU_SHOTS") is not { Length: > 0 } folder)
            return;
        Directory.CreateDirectory(folder);
        var resources = System.Windows.Application.Current.Resources;
        var saved = Palette.ToDictionary(p => p.Key, p => resources[p.Key]);
        try
        {
            foreach (var dark in new[] { false, true })
            {
                foreach (var p in Palette)
                    resources[p.Key] = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(dark ? p.Dark : p.Light));
                var menu = make();
                menu.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
                menu.Arrange(new System.Windows.Rect(menu.DesiredSize));
                menu.UpdateLayout();
                // El segundo elemento, resaltado como si pasara el ratón.
                var items = menu.Items.OfType<System.Windows.Controls.MenuItem>().ToList();
                typeof(System.Windows.Controls.MenuItem).GetProperty("IsHighlighted")!.SetValue(items[1], true);
                menu.UpdateLayout();
                var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(menu.ActualWidth * 1.5), (int)Math.Ceiling(menu.ActualHeight * 1.5), 144, 144, System.Windows.Media.PixelFormats.Pbgra32);
                bmp.Render(menu);
                var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
                png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
                using var file = File.Create(Path.Combine(folder, $"{app}-{(dark ? "oscuro" : "claro")}.png"));
                png.Save(file);
            }
        }
        finally
        {
            foreach (var (key, value) in saved)
                resources[key] = value;
        }
    }
}
