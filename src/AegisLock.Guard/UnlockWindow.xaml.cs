using System.Text.Json;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using AegisLock.Core;

namespace AegisLock.Guard;

public partial class UnlockWindow : Window
{
    private ChallengePayload? _challenge;

    public UnlockWindow()
    {
        InitializeComponent();
        CommandManager.AddPreviewExecutedHandler(AnswerBox, (_, e) =>
        {
            if (_challenge?.Mode == "typing" && (e.Command == ApplicationCommands.Paste))
                e.Handled = true;
        });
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
            AnswerBox.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Visible;
            PasswordBox.Focus();
        }
        else if (_challenge.Mode == "timer")
        {
            AnswerBox.Visibility = Visibility.Collapsed;
            PasswordBox.Visibility = Visibility.Collapsed;
            VerifyBtn.IsEnabled = false;
        }
        else
        {
            PasswordBox.Visibility = Visibility.Collapsed;
            AnswerBox.Visibility = Visibility.Visible;
            AnswerBox.Focus();
        }

        if (_challenge.CooldownSecondsRemaining > 0)
        {
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(251, 191, 36));
            StatusText.Text = $"Cooldown active — wait {_challenge.CooldownSecondsRemaining}s.";
        }
    }

    private void AnswerBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Submit();
    }

    private void PasswordBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Submit();
    }

    private void Verify_Click(object sender, RoutedEventArgs e) => Submit();

    private void Submit()
    {
        string ans = _challenge?.Mode == "password" ? PasswordBox.Password : AnswerBox.Text;
        var resp = IpcClient.Send("verify_unlock", new { answer = ans }, 3500);
        if (resp is not null && resp.Ok)
        {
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
