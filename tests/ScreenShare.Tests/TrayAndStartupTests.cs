using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Controls;
using System.Windows.Threading;
using Microsoft.Win32;
using SocScreenShare.App;
using SocScreenShare.App.Services;
using SocScreenShare.AutoRecord;
using SocScreenShare.Capture;
using SocScreenShare.Settings;
using SocScreenShare.Engine;
using SocScreenShare.Localization;

namespace SocScreenShare.Tests;

/// <summary>
/// El icono de la bandeja y «Arrancar con Windows» sin tocar los de verdad: la llamada a
/// Shell_NotifyIcon es falsa (no sale ningún icono), el menú no se abre (se lo queda la prueba) y la
/// clave Run es una propia de la prueba bajo HKCU\Software\sOCScreenShare-pruebas, que se borra.
/// </summary>
[Collection("Wpf")]
public sealed class TrayAndStartupTests(WpfFixture ui)
{
    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hwnd, uint message, IntPtr wParam, IntPtr lParam);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern uint RegisterWindowMessage(string message);

    [Fact]
    public void El_icono_de_la_bandeja_pone_el_aviso_el_punto_rojo_abre_y_saca_el_menu()
    {
        ui.Run(() =>
        {
            var calls = new List<(int Message, int Flags, string Tip, string Info)>();
            var accept = true;
            ContextMenu? menu = null;
            var opens = 0;
            var (oldNotify, oldOpen) = (TrayIcon.ShellNotify, TrayIcon.OpenMenu);
            TrayIcon.ShellNotify = (int message, ref TrayIcon.NotifyIconData data) =>
            {
                calls.Add((message, data.uFlags, data.szTip, data.szInfo));
                return accept;
            };
            TrayIcon.OpenMenu = m => menu = m;
            try
            {
                using (var tray = new TrayIcon(App.App.Instance.BuildTrayMenu, () => opens++))
                {
                    Assert.Equal((0, Loc.Get("AppTitle")), (calls[0].Message, calls[0].Tip));   // NIM_ADD
                    tray.SetTip(new string('x', 200));
                    Assert.Equal(127, calls[^1].Tip.Length);
                    tray.SetRecording(true);
                    Assert.Equal(0x2, calls[^1].Flags);   // NIF_ICON, con el punto rojo
                    var count = calls.Count;
                    tray.SetRecording(true);              // igual que estaba: nada
                    Assert.Equal(count, calls.Count);
                    tray.SetRecording(false);
                    tray.Notify("Aviso", new string('y', 300));
                    Assert.Equal(255, calls[^1].Info.Length);

                    SendMessage(tray.Handle, TrayIcon.TrayMessage, 0, 0x0202);   // clic izquierdo: abre
                    Assert.Equal(1, opens);
                    SendMessage(tray.Handle, TrayIcon.TrayMessage, 0, 0x0205);   // clic derecho: menú
                    Assert.NotNull(menu);
                    Assert.NotEmpty(menu!.Items);
                    SendMessage(tray.Handle, TrayIcon.TrayMessage, 0, 0x0200);   // pasar por encima: nada
                    count = calls.Count;
                    SendMessage(tray.Handle, RegisterWindowMessage("TaskbarCreated"), 0, 0);   // Explorer reiniciado: se vuelve a poner
                    Assert.Equal(0, calls[^1].Message);
                    Assert.Equal(count + 1, calls.Count);
                }
                Assert.Equal(2, calls[^1].Message);   // NIM_DELETE al cerrar

                // Si Windows no lo deja poner, lo demás no insiste.
                accept = false;
                calls.Clear();
                using (var tray = new TrayIcon(App.App.Instance.BuildTrayMenu, () => opens++))
                {
                    tray.SetTip("t");
                    tray.SetRecording(true);
                    tray.Notify("a", "b");
                }
                Assert.Single(calls);
                Assert.Equal("Salir", ((MenuItem)TrayIcon.Item("Salir", "\uE7E8", () => { }, enabled: false, danger: true)).Header);
            }
            finally
            {
                TrayIcon.ShellNotify = oldNotify;
                TrayIcon.OpenMenu = oldOpen;
            }
        });
    }

    [Fact]
    public void Arrancar_con_Windows_apunta_a_este_exe_con_tray_y_se_corrige_si_apuntaba_a_otro()
    {
        const string root = @"Software\sOCScreenShare-pruebas";
        var key = root + @"\" + Guid.NewGuid().ToString("N") + @"\Run";
        var oldKey = WindowsStartup.RunKey;
        WindowsStartup.RunKey = key;
        WindowsStartup.ForceAvailable = true;
        try
        {
            var expected = WindowsStartup.Command(Environment.ProcessPath!);
            Assert.EndsWith("\" --tray", expected);
            Assert.False(WindowsStartup.IsEnabled());
            WindowsStartup.Refresh();   // sin valor: no lo pone
            Assert.False(WindowsStartup.IsEnabled());
            Assert.True(WindowsStartup.Set(true));
            Assert.True(WindowsStartup.IsEnabled());
            using (var k = Registry.CurrentUser.OpenSubKey(key))
                Assert.Equal(expected, k!.GetValue("sOCScreenShare"));
            using (var k = Registry.CurrentUser.OpenSubKey(key, writable: true))
                k!.SetValue("sOCScreenShare", "\"C:\\copia vieja\\sOCScreenShare.exe\" --tray");
            WindowsStartup.Refresh();   // apuntaba a otro exe: vuelve a este
            using (var k = Registry.CurrentUser.OpenSubKey(key))
                Assert.Equal(expected, k!.GetValue("sOCScreenShare"));
            Assert.True(WindowsStartup.Set(false));
            Assert.False(WindowsStartup.IsEnabled());
            Assert.False(WindowsStartup.IsPackaged());

            // La casilla de la ventana principal.
            ui.Run(() =>
            {
                var w = WpfFixture.WithHandle(new MainWindow());
                Assert.True(w.StartupCheck.IsEnabled);
                w.StartupCheck.IsChecked = true;
                Assert.True(WindowsStartup.IsEnabled());
                w.StartupCheck.IsChecked = false;
                Assert.False(WindowsStartup.IsEnabled());
                WpfFixture.CloseMain(w);
            });

            WindowsStartup.ForceAvailable = false;
            Assert.False(WindowsStartup.Set(true));
            WindowsStartup.Refresh();
            WindowsStartup.ForceAvailable = true;
            WindowsStartup.RunKey = root + "\\" + new string('x', 300);   // nombre demasiado largo: falla sin romper nada
            Assert.False(WindowsStartup.Set(true));
            Assert.False(WindowsStartup.IsEnabled());
            WindowsStartup.Refresh();
        }
        finally
        {
            WindowsStartup.RunKey = oldKey;
            WindowsStartup.ForceAvailable = null;
            Registry.CurrentUser.DeleteSubKeyTree(root, throwOnMissingSubKey: false);
        }
    }

    [Fact]
    public void Los_atajos_globales_se_registran_avisan_y_dicen_cuando_otra_los_tiene()
    {
        // Ctrl+Alt+Mayús+F23 y F24: nadie los usa (ni el ScreenShare abierto de quien trabaja).
        ui.Run(() =>
        {
            var field = typeof(App.App).GetField("_messages", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            var s = App.App.Settings;
            s.StartHotkey = "Ctrl+Alt+Shift+F23";
            s.StopHotkey = "Ctrl+Alt+Shift+F24";
            using var mine = new MessageWindow();
            using var other = new MessageWindow();
            try
            {
                field.SetValue(App.App.Instance, mine);
                App.App.ApplyHotkeys();
                Assert.Null(App.App.HotkeyProblem);
                var pressed = new List<int>();
                mine.HotkeyPressed += pressed.Add;
                SendMessage(mine.Handle, 0x0312, MessageWindow.StopId, 0);   // WM_HOTKEY
                SendMessage(mine.Handle, 0x0312, 0x1234, 0);                  // de otro: no
                Assert.Equal([MessageWindow.StopId], pressed);
                App.App.Instance.OnHotkey(MessageWindow.StopId);              // sin grabar: nada

                // La otra ventana no puede: los tiene la primera.
                field.SetValue(App.App.Instance, other);
                App.App.ApplyHotkeys();
                Assert.Equal(Loc.Format("HotkeyTaken", "Ctrl+Mayús+Alt+F23, Ctrl+Mayús+Alt+F24"), App.App.HotkeyProblem);
                mine.Unregister();
                App.App.ApplyHotkeys();   // ahora sí (y suelta los de antes al volver a registrar)
                Assert.Null(App.App.HotkeyProblem);
            }
            finally
            {
                field.SetValue(App.App.Instance, null);
                App.App.ApplyHotkeys();
            }
        });
    }

    /// <summary>La grabación automática de la aplicación de punta a punta: vigilante y grabador de verdad.</summary>
    [IntegrationFact]
    public void La_grabacion_automatica_de_la_aplicacion_sigue_a_la_segunda_ventana_y_para_al_cerrarse()
    {
        var title = "SCS app " + Guid.NewGuid().ToString("N")[..6];
        ui.Run(() =>
        {
            var s = App.App.Settings;
            s.AutoRecordEnabled = true;
            s.WindowAudio = false;
            s.MicEnabled = false;
            s.AutoRules = [new AutoRecordRule { ProcessName = "sOCScreenShareToneApp.exe", Title = title, PauseInBackground = false }];
            var c = App.App.Controller;
            var toasts = new List<string>();
            using var auto = new AutoRecordService(c, () => s, Dispatcher.CurrentDispatcher, () => new WindowWatcher());
            auto.Toast += (t, _) => toasts.Add(t);
            auto.Refresh();
            Process? first = null, second = null;
            try
            {
                first = IntegrationTests.Tone($"--title \"{title} selector\" --freq 440 --seconds 25 --amp 0.03 --delay 0.2");
                WpfFixture.PumpUntil(() => c.Machine.CanStop && c.IsAutomatic, 20000);
                second = IntegrationTests.Tone($"--title \"{title} conexión\" --freq 660 --seconds 1 --amp 0.03 --delay 0.2");
                WpfFixture.PumpUntil(() => second.HasExited, 20000);
                // Vuelve al selector (aviso de ventana cerrada del motor); luego se cierra el selector.
                var until = DateTime.UtcNow.AddSeconds(1.5);
                WpfFixture.PumpUntil(() => DateTime.UtcNow > until);
                Assert.True(c.Machine.CanStop, "paró al cerrarse la segunda ventana en vez de volver a la primera");
                first.Refresh();
                first.CloseMainWindow();
                WpfFixture.PumpUntil(() => !c.Machine.IsBusy, 20000);
                WpfFixture.PumpUntil(() => toasts.Count == 2, 5000);
                Assert.True(File.Exists(c.LastResult!.Path));
            }
            finally
            {
                foreach (var p in new[] { first, second })
                {
                    try { if (p is { HasExited: false }) p.Kill(); } catch (Exception) { }
                    p?.Dispose();
                }
                s.AutoRules = [];
                s.AutoRecordEnabled = false;
                if (c.Machine.CanStop)
                    WpfFixture.PumpUntil(() => c.StopAsync().IsCompleted);
            }
        });
    }

    /// <summary>Grabando a mano una ventana: no se pasa a una ventana que no existe y se guarda al parar.</summary>
    [IntegrationFact]
    public void Grabando_una_ventana_no_se_pasa_a_una_que_no_existe()
    {
        var title = "SCS cierre " + Guid.NewGuid().ToString("N")[..6];
        using var tone = IntegrationTests.Tone($"--title \"{title}\" --freq 440 --seconds 60 --amp 0.03 --delay 0.2");
        WindowInfo? w = null;
        for (var i = 0; i < 100 && w is null; i++)
        {
            Thread.Sleep(100);
            w = Devices.RecordableWindows().FirstOrDefault(x => x.Title == title);
        }
        Assert.NotNull(w);
        ui.Run(() =>
        {
            var s = App.App.Settings;
            var old = (s.Target, s.WindowAudio, s.MicEnabled, s.SystemAudio);
            s.Target = TargetKind.Window;
            s.WindowAudio = false;
            s.MicEnabled = false;
            s.SystemAudio = SystemAudioMode.None;
            var c = App.App.Controller;
            var errors = new List<string>();
            Action<string, string> onError = (_, m) => errors.Add(m);
            c.Error += onError;
            try
            {
                var start = c.StartAsync(s, new Selection(w.Handle, title));
                WpfFixture.PumpUntil(() => start.IsCompleted, 60000);
                Assert.True(c.Machine.CanStop, "no empieza a grabar: " + string.Join(" | ", errors));
                // A una ventana que no existe no se pasa: sigue con la suya.
                var bad = c.SwitchWindowAsync(unchecked((nint)0x7FFF0001));
                WpfFixture.PumpUntil(() => bad.IsCompleted, 20000);
                Assert.False(bad.Result);
                Assert.True(c.Machine.CanStop);
                var stop = c.StopAsync();
                WpfFixture.PumpUntil(() => stop.IsCompleted, 30000);
                Assert.True(File.Exists(stop.Result!.Path));
            }
            finally
            {
                c.Error -= onError;
                if (c.Machine.CanStop)
                    WpfFixture.PumpUntil(() => c.StopAsync().IsCompleted);
                (s.Target, s.WindowAudio, s.MicEnabled, s.SystemAudio) = old;
            }
        });
    }
}

/// <summary>
/// Las ventanas y el menú de la bandeja en claro y en oscuro, dibujados fuera de pantalla para
/// mirarlos a ojo sin cambiar el tema de Windows ni enseñar nada (solo con <c>SOC_THEME_SHOTS=carpeta</c>).
/// </summary>
[Collection("Wpf")]
public sealed class ThemeShotsTests(WpfFixture ui)
{
    [Fact]
    public void Ventanas_en_claro_y_oscuro()
    {
        if (Environment.GetEnvironmentVariable("SOC_THEME_SHOTS") is not { Length: > 0 } folder)
            return;
        Directory.CreateDirectory(folder);
        ui.Run(() =>
        {
            var dark = ThemeManager.IsDark;
            try
            {
                foreach (var isDark in new[] { false, true })
                {
                    ThemeManager.Apply(isDark);
                    var name = isDark ? "oscuro" : "claro";
                    var main = new MainWindow();
                    Shot(main, Path.Combine(folder, $"principal-{name}.png"));
                    WpfFixture.CloseMain(main);
                    Shot(new QualityWindow(App.App.Settings.EffectiveQuality(), () => (1920, 1080)), Path.Combine(folder, $"calidad-{name}.png"));
                    Shot(new AutoRulesWindow(), Path.Combine(folder, $"reglas-{name}.png"));
                    Shot(new GuideWindow(), Path.Combine(folder, $"guia-{name}.png"));
                    var tray = App.App.Instance.BuildTrayMenu();
                    tray.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));
                    tray.Arrange(new System.Windows.Rect(tray.DesiredSize));
                    Save(tray, tray.ActualWidth, tray.ActualHeight, Path.Combine(folder, $"bandeja-{name}.png"));
                }
            }
            finally
            {
                ThemeManager.Apply(dark);
            }
        });
    }

    private static void Shot(System.Windows.Window w, string file)
    {
        WpfFixture.WithHandle(w);
        var content = (System.Windows.FrameworkElement)w.Content;
        var width = double.IsNaN(w.Width) ? 760 : w.Width;
        var height = double.IsNaN(w.Height) ? 700 : w.Height;
        content.Measure(new System.Windows.Size(width, height));
        content.Arrange(new System.Windows.Rect(0, 0, width, height));
        content.UpdateLayout();
        WpfFixture.Pump();
        var host = new System.Windows.Controls.Border { Background = (System.Windows.Media.Brush)System.Windows.Application.Current.Resources["PageBackground"] };
        Save(content, width, height, file, (System.Windows.Media.Brush)System.Windows.Application.Current.Resources["PageBackground"]);
        if (w is not MainWindow)
            w.Close();
    }

    private static void Save(System.Windows.Media.Visual visual, double width, double height, string file, System.Windows.Media.Brush? background = null)
    {
        var bmp = new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(width), (int)Math.Ceiling(height), 96, 96, System.Windows.Media.PixelFormats.Pbgra32);
        if (background is not null)
        {
            var bg = new System.Windows.Media.DrawingVisual();
            using (var dc = bg.RenderOpen())
                dc.DrawRectangle(background, null, new System.Windows.Rect(0, 0, width, height));
            bmp.Render(bg);
        }
        bmp.Render(visual);
        var png = new System.Windows.Media.Imaging.PngBitmapEncoder();
        png.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bmp));
        using var f = File.Create(file);
        png.Save(f);
    }
}
