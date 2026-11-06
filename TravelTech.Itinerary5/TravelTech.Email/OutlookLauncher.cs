using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;

namespace TravelTech.Email;

public class OutlookLaunchResult
{
    public bool Success { get; set; }

    public bool AttachmentsIncluded { get; set; }

    public string ErrorMessage { get; set; } = "";
}

public static class OutlookLauncher
{
    // Tries classic Outlook COM automation first (supports attachments),
    // falls back to a mailto: link (works with any default mail client,
    // including New Outlook - which dropped COM automation support -
    // but cannot attach files; the agent would need to attach the
    // already-saved file manually).
    public static OutlookLaunchResult Send(
        string toEmail,
        string subject,
        string bodyText,
        IEnumerable<string>? attachmentPaths = null)
    {
        var paths = attachmentPaths?.Where(System.IO.File.Exists).ToList()
            ?? new List<string>();

        try
        {
            // Confirmed via Microsoft's own support forum: against "New
            // Outlook" this COM call can hang indefinitely rather than
            // throwing an exception, so a plain try/catch alone isn't
            // enough - run it on a background thread with a hard
            // timeout, and fall back to mailto if it doesn't complete in
            // time.
            var task = System.Threading.Tasks.Task.Run(() =>
                TryClassicOutlook(toEmail, subject, bodyText, paths));

            if (task.Wait(TimeSpan.FromSeconds(5)))
            {
                return task.Result;
            }

            Debug.WriteLine("Classic Outlook automation timed out (New Outlook likely) - falling back to mailto.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine("Classic Outlook automation failed, falling back to mailto: " + ex.Message);
        }

        return TryMailto(toEmail, subject, bodyText, paths);
    }

    private static OutlookLaunchResult TryClassicOutlook(
        string toEmail, string subject, string bodyText, List<string> attachmentPaths)
    {
        // Late-bound COM call (no compile-time Interop.Outlook reference
        // needed) - throws if Outlook isn't installed, or if the
        // installed Outlook is the "New Outlook" build that no longer
        // exposes this COM automation surface at all.
        var outlookType = Type.GetTypeFromProgID("Outlook.Application");

        if (outlookType == null)
        {
            throw new InvalidOperationException("Outlook is not installed or not COM-registered.");
        }

        dynamic outlookApp = Activator.CreateInstance(outlookType)!;
        dynamic mailItem = outlookApp.CreateItem(0); // 0 = olMailItem

        mailItem.To = toEmail;
        mailItem.Subject = subject;
        mailItem.Body = bodyText;

        foreach (var path in attachmentPaths)
        {
            // TEMP DIAGNOSTIC
            System.Diagnostics.Debug.WriteLine(
                $"OUTLOOK ATTACH: path=[{path}] exists=[{System.IO.File.Exists(path)}]");

            try
            {
                mailItem.Attachments.Add(path);
                System.Diagnostics.Debug.WriteLine($"OUTLOOK ATTACH: succeeded for [{path}]");
            }
            catch (Exception attachEx)
            {
                System.Diagnostics.Debug.WriteLine(
                    $"OUTLOOK ATTACH: FAILED for [{path}] - {attachEx.Message}");
            }
        }

        mailItem.Display(false);

        return new OutlookLaunchResult
        {
            Success = true,
            AttachmentsIncluded = attachmentPaths.Count > 0
        };
    }

    private static OutlookLaunchResult TryMailto(
        string toEmail, string subject, string bodyText, List<string> attachmentPaths)
    {
        try
        {
            var bodyWithAttachmentNote = attachmentPaths.Count > 0
                ? bodyText + "\r\n\r\n---\r\n" +
                  "Please attach the following file(s) manually before sending:\r\n" +
                  string.Join("\r\n", attachmentPaths)
                : bodyText;

            var mailto =
                $"mailto:{Uri.EscapeDataString(toEmail)}" +
                $"?subject={Uri.EscapeDataString(subject)}" +
                $"&body={Uri.EscapeDataString(bodyWithAttachmentNote)}";

            Process.Start(new ProcessStartInfo(mailto) { UseShellExecute = true });

            return new OutlookLaunchResult
            {
                Success = true,
                AttachmentsIncluded = false
            };
        }
        catch (Exception ex)
        {
            return new OutlookLaunchResult
            {
                Success = false,
                ErrorMessage = "Could not open any email client: " + ex.Message
            };
        }
    }
}