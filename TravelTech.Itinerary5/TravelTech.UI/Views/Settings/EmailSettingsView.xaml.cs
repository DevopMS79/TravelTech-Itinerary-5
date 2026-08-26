using System.Windows;
using System.Windows.Controls;
using TravelTech.Core.Services;
using TravelTech.Email;

namespace TravelTech.UI.Views.Settings
{
    public partial class EmailSettingsView : UserControl
    {
        public EmailSettingsView()
        {
            InitializeComponent();

            LoadSettings();
        }

        private void LoadSettings()
        {
            var settings = SettingsFileService.Load();

            SmtpHostTextBox.Text = settings.Email.SmtpHost;
            SmtpPortTextBox.Text = settings.Email.SmtpPort.ToString();
            SmtpUsernameTextBox.Text = settings.Email.SmtpUsername;
            SmtpPasswordBox.Password = settings.Email.SmtpPassword;
            UseSslCheckBox.IsChecked = settings.Email.UseSsl;
            FromEmailTextBox.Text = settings.Email.FromEmail;
            FromDisplayNameTextBox.Text = settings.Email.FromDisplayName;
        }

        private void FromEmailTextBox_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            var email = FromEmailTextBox.Text.Trim().ToLowerInvariant();
            var atIndex = email.IndexOf('@');

            if (atIndex < 0 || atIndex == email.Length - 1)
            {
                AppPasswordGuideBorder.Visibility = Visibility.Collapsed;
                return;
            }

            var domain = email.Substring(atIndex + 1);

            if (domain is "gmail.com" or "googlemail.com")
            {
                AppPasswordGuideText.Text =
                    "Gmail requires an App Password instead of your normal password " +
                    "(needs 2-Step Verification turned on first). Generate one, then " +
                    "paste it into the Password field above.";
                AppPasswordLinkText.Text = "Open Gmail App Passwords page";
                AppPasswordLinkText.Visibility = Visibility.Visible;
                _appPasswordUrl = "https://myaccount.google.com/apppasswords";
                AppPasswordGuideBorder.Visibility = Visibility.Visible;
            }
            else if (domain is "outlook.com" or "hotmail.com" or "live.com" || domain.EndsWith(".onmicrosoft.com"))
            {
                AppPasswordGuideText.Text =
                    "Microsoft accounts may require an App Password, or may require " +
                    "OAuth2/Modern Auth with no password option at all (common for " +
                    "work/school accounts - if so, App Passwords won't be offered and " +
                    "SMTP sending with this account may not be possible from this app).";
                AppPasswordLinkText.Text = "Open Microsoft Account Security page";
                AppPasswordLinkText.Visibility = Visibility.Visible;
                _appPasswordUrl = "https://account.microsoft.com/security";
                AppPasswordGuideBorder.Visibility = Visibility.Visible;
            }
            else
            {
                AppPasswordGuideText.Text =
                    $"'{domain}' looks like a custom company domain. It may still be hosted " +
                    "by Gmail (Google Workspace) or Outlook (Microsoft 365) behind the scenes - " +
                    "ask your IT administrator which one, and whether App Passwords or a " +
                    "dedicated SMTP account are available for this mailbox. If your company " +
                    "uses Microsoft 365, the same OAuth2 restriction shown above may apply.";
                AppPasswordLinkText.Visibility = Visibility.Collapsed;
                _appPasswordUrl = "";
                AppPasswordGuideBorder.Visibility = Visibility.Visible;
            }
        }

        private string _appPasswordUrl = "";

        private void AppPasswordLink_Click(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            if (!string.IsNullOrWhiteSpace(_appPasswordUrl))
            {
                System.Diagnostics.Process.Start(
                    new System.Diagnostics.ProcessStartInfo(_appPasswordUrl) { UseShellExecute = true });
            }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            var settings = SettingsFileService.Load();

            settings.Email.SmtpHost = SmtpHostTextBox.Text.Trim();

            settings.Email.SmtpPort =
                int.TryParse(SmtpPortTextBox.Text.Trim(), out var port) ? port : 587;

            settings.Email.SmtpUsername = SmtpUsernameTextBox.Text.Trim();

            // Google displays App Passwords with spaces for readability
            // (e.g. "abcd efgh ijkl mnop") but the actual credential
            // doesn't include them - strip any whitespace defensively,
            // since a pasted-with-spaces password causes the exact same
            // auth failure as a wrong password, with no clearer error.
            settings.Email.SmtpPassword = SmtpPasswordBox.Password.Replace(" ", "").Trim();
            settings.Email.UseSsl = UseSslCheckBox.IsChecked == true;
            settings.Email.FromEmail = FromEmailTextBox.Text.Trim();
            settings.Email.FromDisplayName = FromDisplayNameTextBox.Text.Trim();

            SettingsFileService.Save(settings);

            StatusText.Text = "Settings saved successfully.";
            StatusText.Foreground = System.Windows.Media.Brushes.Gray;
        }

        private async void SendTestEmailButton_Click(object sender, RoutedEventArgs e)
        {
            // Save first, so the test uses whatever is currently in the
            // form (including unsaved changes) rather than stale settings.
            SaveButton_Click(sender, e);

            var settings = SettingsFileService.Load();

            if (string.IsNullOrWhiteSpace(settings.Email.FromEmail))
            {
                StatusText.Text = "Enter a From Email Address before sending a test.";
                StatusText.Foreground = System.Windows.Media.Brushes.OrangeRed;
                return;
            }

            StatusText.Text = "Sending test email...";
            StatusText.Foreground = System.Windows.Media.Brushes.Gray;

            var result = await SmtpEmailSender.SendAsync(
                settings.Email,
                settings.Email.FromEmail,
                "TravelTech Itinerary 5 - Test Email",
                "This is a test email from TravelTech Itinerary 5's SMTP settings.");

            if (result.Success)
            {
                StatusText.Text = "Test email sent successfully to " + settings.Email.FromEmail;
                StatusText.Foreground = System.Windows.Media.Brushes.Green;
            }
            else
            {
                StatusText.Text = "Failed to send test email: " + result.ErrorMessage;
                StatusText.Foreground = System.Windows.Media.Brushes.OrangeRed;
            }
        }
    }
}