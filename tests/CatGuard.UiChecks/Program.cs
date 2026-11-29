using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CatGuard;
using CatGuard.Core;

namespace CatGuard.UiChecks;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length != 1) return 2;
        Directory.CreateDirectory(args[0]);
        var report = Path.Combine(args[0], "ui-check.txt");
        try
        {
            var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            using var hook = new KeyboardHook();
            var options = new UserSettings();
            var window = new GuardWindow(hook, options, persist: false);
            app.MainWindow = window;
            window.Loaded += async (_, _) =>
            {
                try
                {
                    await Task.Delay(500);
                    Check(window.CurrentLanguage == "zh-CN" && window.VisibleStatus == "正在安静守护", "Chinese status");
                    Check(window.VisibleSettingsTitle == "防护设置", "Chinese settings");
                    Capture(window, Path.Combine(args[0], "WindowsCatGuard-中文.png"));
                    CheckLayout(window, 530);
                    var chineseHeight = window.ActualHeight;
                    window.SwitchLanguage("en", false);
                    await Task.Delay(200);
                    Check(window.CurrentLanguage == "en" && window.VisibleStatus == "Quietly watching", "English status");
                    Check(window.VisibleSettingsTitle == "Protection settings", "English settings");
                    Check(window.ViewState == (GuardState.Watching, true), "language switch preserves protection");
                    CheckLayout(window, 530);
                    var englishHeight = window.ActualHeight;
                    Capture(window, Path.Combine(args[0], "WindowsCatGuard-English.png"));
                    ((System.Windows.Controls.Expander)window.FindName("AdvancedBox")).IsExpanded = true;
                    ((System.Windows.Controls.Expander)window.FindName("DiagnosticsBox")).IsExpanded = true;
                    CheckLayout(window, 690);
                    var expandedHeight = window.ActualHeight;
                    window.SwitchLanguage("zh-CN", false);
                    CheckLayout(window, 690);
                    Check(window.Icon is not null, "paw window icon");
                    File.WriteAllText(report, $"PASS; automatic protection on; no scrolling; default height EN={englishHeight:0}, ZH={chineseHeight:0}; expanded height EN={expandedHeight:0}, ZH={window.ActualHeight:0}; paw icon loaded; HookInstalled={hook.Snapshot.HookInstalled}");
                }
                catch (Exception ex) { File.WriteAllText(report, "FAIL: " + ex); }
                finally { window.ExitApp(); }
            };
            window.Show();
            app.Run();
            return File.ReadAllText(report).StartsWith("PASS") ? 0 : 1;
        }
        catch (Exception ex) { File.WriteAllText(report, "FAIL: " + ex); return 1; }
    }

    private static void Check(bool condition, string name)
    {
        if (!condition) throw new InvalidOperationException(name);
    }

    private static void CheckLayout(Window window, double maxHeight)
    {
        window.UpdateLayout();
        var content = (FrameworkElement)window.Content;
        var footer = (FrameworkElement)window.FindName("ExitButton");
        var footerBottom = footer.TranslatePoint(new Point(0, footer.ActualHeight), content).Y;
        Check(window.ActualWidth <= 480 && window.ActualHeight <= maxHeight,
            $"compact window size: {window.ActualWidth:0} × {window.ActualHeight:0}, expected at most 480 × {maxHeight}");
        Check(footerBottom <= content.ActualHeight + 0.5,
            $"footer fits without scrolling: footer ends at {footerBottom:0}, content height is {content.ActualHeight:0}");
    }
    private static void Capture(Window window, string path)
    {
        window.UpdateLayout();
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(window.ActualWidth), (int)Math.Ceiling(window.ActualHeight), 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(window);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));
        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
