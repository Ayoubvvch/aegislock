using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using AegisLock.Core;

namespace AegisLock.Guard;

public partial class UnlockWindow : Window
{
    private ChallengePayload? _challenge;
    private readonly DispatcherTimer _cdTimer;
    private int _cooldownRem;

    public UnlockWindow()
    {
        InitializeComponent();
        CommandManager.AddPreviewExecutedHandler(AnswerBox, (_, e) =>
        {
            if (_challenge?.Mode == "typing" && e.Command == ApplicationCommands.Paste)
                e.Handled = true;
        });

        _cdTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _cdTimer.Tick += (_, _) =>
        {
            if (_cooldownRem > 0)
            {
                _cooldownRem--;
                if (_cooldownRem > 0)
                {
                    VerifyBtn.IsEnabled = false;
                    StatusText.Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36));
                    StatusText.Text = $"Cooldown active — wait {_cooldownRem}s.";
                }
                else
                {
                    _cdTimer.Stop();
                    if (_challenge?.Mode != "timer") VerifyBtn.IsEnabled = true;
                    StatusText.Text = "";
                }
            }
            else
            {
                _cdTimer.Stop();
            }
        };

        Closed += (_, _) => _cdTimer.Stop();
        Loaded += (_, _) => LoadChallenge();
    }

    private void LoadChallenge()
    {
        var resp = IpcClient.Send("prepare_unlock");
        if (resp is null || !resp.Ok)
        {
            StatusText.Text = resp?.Message ?? "Service unreachable.";
            return;
        }
        _challenge = JsonSerializer.Deserialize<ChallengePayload>(resp.JsonData, ConfigStore.JsonOpts);
        if (_challenge is null) return;

        ChallengeText.Text = _challenge.Prompt;
        if (_challenge.Mode == "password")
        {
            SubtitleText.Text = "Enter your master password to disarm AegisLock.";
            AnswerBox.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Visible;
            VerifyBtn.IsEnabled = true;
            PasswordBox.Focus();
        }
        else if (_challenge.Mode == "timer")
        {
            var ts = TimeSpan.FromSeconds(Math.Max(0, _challenge.RemainingSeconds));
            SubtitleText.Text = $"Frozen Timer Mode — remaining: {(int)ts.TotalHours:D2}:{ts.Minutes:D2}:{ts.Seconds:D2}";
            AnswerBox.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Collapsed;
            VerifyBtn.IsEnabled = false;
        }
        else if (_challenge.Mode == "limits")
        {
            int n = Math.Max(1, _challenge.RequiredCount);
            SubtitleText.Text = n > 1
                ? $"Solve all {n} limits and enter exact values separated by commas (e.g. 4, 12)."
                : "Solve the analytical limit below and enter the exact integer value.";
            PasswordBox.Visibility = Visibility.Collapsed;
            AnswerBox.Visibility = Visibility.Visible;
            VerifyBtn.IsEnabled = true;
            AnswerBox.Focus();
        }
        else
        {
            SubtitleText.Text = "Type the exact phrase below (paste is disabled).";
            PasswordBox.Visibility = Visibility.Collapsed;
            AnswerBox.Visibility = Visibility.Visible;
            VerifyBtn.IsEnabled = true;
            AnswerBox.Focus();
        }

        _cooldownRem = Math.Max(0, _challenge.CooldownSecondsRemaining);
        if (_cooldownRem > 0)
        {
            VerifyBtn.IsEnabled = false;
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36));
            StatusText.Text = $"Cooldown active — wait {_cooldownRem}s.";
            _cdTimer.Start();
        }
    }

    private void AnswerBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && VerifyBtn.IsEnabled) Submit();
    }

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && VerifyBtn.IsEnabled) Submit();
    }

    private void Verify_Click(object sender, RoutedEventArgs e) => Submit();

    private void Submit()
    {
        if (_cooldownRem > 0) return;
        string ans = _challenge?.Mode == "password" ? PasswordBox.Password : AnswerBox.Text;
        var resp = IpcClient.Send("verify_unlock", new { answer = ans }, 3500);
        if (resp is not null && resp.Ok)
        {
            _cdTimer.Stop();
            Close();
            Application.Current.Shutdown();
            return;
        }
        StatusText.Foreground = new SolidColorBrush(Color.FromRgb(253, 164, 175));
        StatusText.Text = resp?.Message ?? "Incorrect answer.";
        AnswerBox.Clear();
        PasswordBox.Clear();
        LoadChallenge();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}
