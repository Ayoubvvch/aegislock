using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using AegisLock.Core;
using Microsoft.Win32;

namespace AegisLock.Guard;

public partial class MainWindow : Window
{
    private const string ChromeExe = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
    private const string FoxitExe = @"C:\Program Files (x86)\Foxit Software\Foxit PDF Editor\FoxitPDFEditor.exe";

    private readonly WindowEnforcer _enforcer = new();
    private readonly DispatcherTimer _uiTimer;
    private readonly CancellationTokenSource _cts = new();
    private AegisConfig _cfg;
    private bool _collapsed;
    private UnlockWindow? _unlockWindow;

    public MainWindow()
    {
        InitializeComponent();
        _cfg = ConfigStore.LoadConfig();

        DragHandle.MouseLeftButtonDown += (_, e) =>
        {
            if (e.ButtonState == MouseButtonState.Pressed)
                DragMove();
        };

        Loaded += (_, _) => PositionTopCenter();
        Closing += OnClosingGuard;

        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(900) };
        _uiTimer.Tick += UiTick;
        _uiTimer.Start();

        Task.Run(() => EnforcerLoop(_cts.Token));
        AutoLaunchChromeIfMissing();
    }

    private void PositionTopCenter()
    {
        UpdateLayout();
        Left = Math.Max(0, (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2);
        Top = 2;
    }

    private void OnClosingGuard(object? sender, CancelEventArgs e)
    {
        var (st, _) = ConfigStore.LoadStateVerified();
        if (st.Active) e.Cancel = true;
    }

    private void UiTick(object? sender, EventArgs e)
    {
        var (st, _) = ConfigStore.LoadStateVerified();
        if (!st.Active)
        {
            _cts.Cancel();
            _uiTimer.Stop();
            Application.Current.Shutdown();
            return;
        }

        if (st.TotalSeconds > 0 && st.EndsAtUtc.HasValue)
        {
            long rem = Math.Max(0, (long)(st.EndsAtUtc.Value - DateTimeOffset.UtcNow).TotalSeconds);
            var ts = TimeSpan.FromSeconds(rem);
            TimerText.Text = ts.TotalHours >= 1
                ? $"{(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}"
                : $"{ts.Minutes:D2}:{ts.Seconds:D2}";
        }
        else
        {
            TimerText.Text = "OPEN";
        }

        Topmost = true;
    }

    private async Task EnforcerLoop(CancellationToken ct)
    {
        int ticks = 0;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                if (++ticks % 12 == 0) _cfg = ConfigStore.LoadConfig();
                _enforcer.ScanOnce(_cfg);
            }
            catch { }
            try { await Task.Delay(300, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    private static void AutoLaunchChromeIfMissing()
    {
        try
        {
            if (Process.GetProcessesByName("chrome").Length == 0 && File.Exists(ChromeExe))
                Process.Start(new ProcessStartInfo(ChromeExe, "https://gemini.google.com/app") { UseShellExecute = false });
        }
        catch { }
    }

    private static void LaunchUrl(string url)
    {
        try
        {
            if (File.Exists(ChromeExe))
                Process.Start(new ProcessStartInfo(ChromeExe, url) { UseShellExecute = false });
        }
        catch { }
    }

    private void OpenGemini_Click(object sender, RoutedEventArgs e) => LaunchUrl("https://gemini.google.com/app");
    private void OpenAiStudio_Click(object sender, RoutedEventArgs e) => LaunchUrl("https://aistudio.google.com/");
    private void OpenYouTube_Click(object sender, RoutedEventArgs e) => LaunchUrl("https://www.youtube.com/");

    private void OpenFoxit_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (File.Exists(FoxitExe))
                Process.Start(new ProcessStartInfo(FoxitExe) { UseShellExecute = false });
        }
        catch { }
    }

    private void PickPdf_Click(object sender, RoutedEventArgs e)
    {
        var dlg = new OpenFileDialog
        {
            Title = "Open PDF in Foxit",
            Filter = "PDF files (*.pdf)|*.pdf|All files (*.*)|*.*"
        };
        if (dlg.ShowDialog(this) == true && File.Exists(FoxitExe))
        {
            try { Process.Start(new ProcessStartInfo(FoxitExe, $"\"{dlg.FileName}\"") { UseShellExecute = false }); }
            catch { }
        }
    }

    private void OpenObsidian_Click(object sender, RoutedEventArgs e)
    {
        var candidate = _cfg.AllowedApps.FirstOrDefault(a => Path.GetFileName(a).Equals("Obsidian.exe", StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(candidate) && File.Exists(candidate))
        {
            try { Process.Start(new ProcessStartInfo(candidate) { UseShellExecute = false }); }
            catch { }
        }
    }

    private void ToggleCollapse_Click(object sender, RoutedEventArgs e)
    {
        _collapsed = !_collapsed;
        ToolsPanel.Visibility = _collapsed ? Visibility.Collapsed : Visibility.Visible;
        CollapseBtn.Content = _collapsed ? "+" : "−";
    }

    private void Unlock_Click(object sender, RoutedEventArgs e)
    {
        if (_unlockWindow is { IsVisible: true })
        {
            _unlockWindow.Activate();
            return;
        }
        _unlockWindow = new UnlockWindow();
        _unlockWindow.Owner = this;
        _unlockWindow.Closed += (_, _) => _unlockWindow = null;
        _unlockWindow.Show();
    }
}
