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
    private int _syncCounter;
    private long _lastSvcRemaining = -1;
    private long _lastSvcSyncTick;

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

    private bool _lastKnownActive = true;

    private bool QueryIsLockActive()
    {
        var resp = IpcClient.Send("status", null, 800);
        if (resp is { Ok: true })
        {
            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(resp.JsonData);
                if (doc.RootElement.TryGetProperty("active", out var act))
                    _lastKnownActive = act.GetBoolean();
                if (doc.RootElement.TryGetProperty("remainingSeconds", out var r))
                {
                    _lastSvcRemaining = r.GetInt64();
                    _lastSvcSyncTick = Environment.TickCount64;
                }
                return _lastKnownActive;
            }
            catch { }
        }
        // Fallback when IPC is temporarily unreachable (reads payload even when .hmac_key is SYSTEM-only)
        var (st, _) = ConfigStore.LoadStateVerified();
        return st.Active;
    }

    private void OnClosingGuard(object? sender, CancelEventArgs e)
    {
        if (QueryIsLockActive()) e.Cancel = true;
    }

    private void UiTick(object? sender, EventArgs e)
    {
        if (!QueryIsLockActive())
        {
            _cts.Cancel();
            _uiTimer.Stop();
            Application.Current.Shutdown();
            return;
        }
        var (st, _) = ConfigStore.LoadStateVerified();

        if (st.TotalSeconds > 0)
        {
            long rem = ComputeMonotonicRemaining(st);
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

    private long ComputeMonotonicRemaining(LockState st)
    {
        // Sync authoritative monotonic remaining time from SYSTEM service every ~5s
        if (++_syncCounter % 6 == 1)
        {
            _ = Task.Run(() =>
            {
                var resp = IpcClient.Send("status", null, 800);
                if (resp is { Ok: true })
                {
                    try
                    {
                        using var doc = System.Text.Json.JsonDocument.Parse(resp.JsonData);
                        if (doc.RootElement.TryGetProperty("remainingSeconds", out var r))
                        {
                            _lastSvcRemaining = r.GetInt64();
                            _lastSvcSyncTick = Environment.TickCount64;
                        }
                    }
                    catch { }
                }
            });
        }

        long wallRem = st.EndsAtUtc.HasValue
            ? (long)Math.Max(0, (st.EndsAtUtc.Value - DateTimeOffset.UtcNow).TotalSeconds)
            : 0;

        long monoLocal = 0;
        if (st.LockedAtTick64 > 0 && Environment.TickCount64 >= st.LockedAtTick64)
        {
            long elapsed = (Environment.TickCount64 - st.LockedAtTick64) / 1000L;
            monoLocal = Math.Max(0, st.RemainingSecondsAtSnapshot - elapsed);
        }
        else if (st.LockedAtTick64 > 0)
        {
            monoLocal = st.RemainingSecondsAtSnapshot;
        }

        long svcRem = 0;
        if (_lastSvcRemaining >= 0 && _lastSvcSyncTick > 0 && Environment.TickCount64 >= _lastSvcSyncTick)
        {
            svcRem = Math.Max(0, _lastSvcRemaining - (Environment.TickCount64 - _lastSvcSyncTick) / 1000L);
        }

        // Take the MAX so moving Windows clock forward can NEVER make the HUD falsely display 00:00
        return Math.Max(wallRem, Math.Max(monoLocal, svcRem));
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

    private void OpenGemini_Click(object sender, RoutedEventArgs e)
    {
        if (File.Exists(ChromeExe))
        {
            LaunchUrl("https://gemini.google.com/app");
            return;
        }
        var geminiApp = _cfg.AllowedApps.FirstOrDefault(a => Path.GetFileName(a).Equals("Gemini.exe", StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(geminiApp) && File.Exists(geminiApp))
        {
            try { Process.Start(new ProcessStartInfo(geminiApp) { UseShellExecute = false }); }
            catch { }
        }
    }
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
