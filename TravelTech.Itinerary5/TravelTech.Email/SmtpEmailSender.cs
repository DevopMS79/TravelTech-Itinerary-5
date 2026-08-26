using System.Collections.Generic;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using TravelTech.Shared.Models;

namespace TravelTech.Email;

public class EmailSendResult
{
    public bool Success { get; set; }

    public string ErrorMessage { get; set; } = "";
}

public static class SmtpEmailSender
{
    public static async Task<EmailSendResult> SendAsync(
        EmailSettingsModel settings,
        string toEmail,
        string subject,
        string bodyText,
        IEnumerable<string>? attachmentPaths = null)
    {
        if (!settings.IsConfigured)
        {
            return new EmailSendResult
            {
                Success = false,
                ErrorMessage = "SMTP settings are not fully configured. Please set the SMTP Host and From Email in Settings."
            };
        }

        try
        {
            var message = new MimeMessage();

            message.From.Add(
                string.IsNullOrWhiteSpace(settings.FromDisplayName)
                    ? MailboxAddress.Parse(settings.FromEmail)
                    : new MailboxAddress(settings.FromDisplayName, settings.FromEmail));

            message.To.Add(MailboxAddress.Parse(toEmail));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder
            {
                TextBody = bodyText
            };

            if (attachmentPaths != null)
            {
                foreach (var path in attachmentPaths)
                {
                    if (!string.IsNullOrWhiteSpace(path) && System.IO.File.Exists(path))
                    {
                        bodyBuilder.Attachments.Add(path);
                    }
                }
            }

            message.Body = bodyBuilder.ToMessageBody();

            using var client = new SmtpClient();

            var socketOptions = settings.UseSsl
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.Auto;

            await client.ConnectAsync(settings.SmtpHost, settings.SmtpPort, socketOptions);

            if (!string.IsNullOrWhiteSpace(settings.SmtpUsername))
            {
                await client.AuthenticateAsync(settings.SmtpUsername, settings.SmtpPassword);
            }

            await client.SendAsync(message);
            await client.DisconnectAsync(true);

            return new EmailSendResult { Success = true };
        }
        catch (System.Exception ex)
        {
            return new EmailSendResult
            {
                Success = false,
                ErrorMessage = BuildFriendlyErrorMessage(ex.Message)
            };
        }
    }

    // Recognizes the specific, common Google/Microsoft rejection patterns
    // we've hit during testing and gives an actionable next step, instead
    // of just surfacing the raw SMTP error text (which is accurate but
    // not obviously actionable to someone who isn't familiar with SMTP
    // auth error codes).
    private static string BuildFriendlyErrorMessage(string rawError)
    {
        if (rawError.Contains("5.7.9") && rawError.Contains("web browser"))
        {
            return "Google blocked this login because it looks like a regular password, " +
                   "not an App Password. Generate an App Password at " +
                   "myaccount.google.com/apppasswords (requires 2-Step Verification to be " +
                   "turned on first) and use that instead of your normal Gmail password.\n\n" +
                   "Original error: " + rawError;
        }

        if (rawError.Contains("5.7.3") || rawError.Contains("Authentication unsuccessful"))
        {
            return "This account rejected the login - it may require an App Password " +
                   "instead of your normal password, or may require sign-in through a " +
                   "browser (OAuth2) which isn't supported here. Check your email " +
                   "provider's SMTP authentication requirements.\n\n" +
                   "Original error: " + rawError;
        }

        return rawError;
    }
}