using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using TravelTech.Core.Services;
using TravelTech.Email;
using TravelTech.PDF;
using TravelTech.Shared.Models;

namespace TravelTech.UI.Views;

public partial class ItineraryPreviewWindow : Window
{
    private readonly BookingModel _booking;

    private static readonly string ItineraryFolder =
        Path.Combine(
            ApplicationFolderService.BasePath,
            "Temp",
            "Itinerary");

    private static AgencySettingsModel LoadAgencySettingsWithDefaultLogo()
    {
        var agency = SettingsFileService.Load().Agency;

        // A valid custom agency logo always takes priority.
        if (!string.IsNullOrWhiteSpace(agency.LogoFilePath) &&
            File.Exists(agency.LogoFilePath))
        {
            return agency;
        }

        var defaultLogoPath = Path.Combine(
            ApplicationFolderService.BasePath,
            "Settings",
            "Logo",
            "default-agency-logo.png");

        // Extract the bundled WPF Resource only when the AppData copy
        // does not already exist.
        if (!File.Exists(defaultLogoPath))
        {
            var resourceUri = new Uri(
                "pack://application:,,,/Assets/DefaultAgencyLogo2.png",
                UriKind.Absolute);

            var resourceInfo = Application.GetResourceStream(resourceUri);

            if (resourceInfo == null)
            {
                throw new FileNotFoundException(
                    "Default agency logo resource was not found.");
            }

            Directory.CreateDirectory(
                Path.GetDirectoryName(defaultLogoPath)!);

            using (var resourceStream = resourceInfo.Stream)
            using (var fileStream = File.Create(defaultLogoPath))
            {
                resourceStream.CopyTo(fileStream);
            }
        }

        agency.LogoFilePath = defaultLogoPath;

        return agency;
    }

    public ItineraryPreviewWindow(BookingModel booking)
    {
        InitializeComponent();

        _booking = booking;

        var settings = SettingsFileService.Load();

        ShowFareCheckBox.IsChecked = settings.Fare.ShowFare;

        // Only "Standard" exists right now, but this reads from the same
        // catalog the Settings > Templates screen uses, so a new
        // template just needs adding there - nothing here changes.
        TemplateComboBox.ItemsSource = TravelTech.Shared.Models.TemplateCatalog.Templates;
        TemplateComboBox.SelectedItem = TravelTech.Shared.Models.TemplateCatalog.Templates
            .FirstOrDefault(t => t.Id == settings.Template.DefaultTemplateId)
            ?? TravelTech.Shared.Models.TemplateCatalog.Templates.FirstOrDefault();
    }

    private ItineraryPdfOptions BuildOptions()
    {
        var fareSettings = SettingsFileService.Load().Fare;

        return new ItineraryPdfOptions
        {
            ShowFare = ShowFareCheckBox.IsChecked == true,
            AllowFareEditing = fareSettings.AllowFareEditing,
            MarkupType = fareSettings.MarkupType,
            MarkupValue = fareSettings.MarkupValue,
            ShowBaseFare = fareSettings.ShowBaseFare,
            ShowTaxes = fareSettings.ShowTaxes,
            ShowTaxBreakdown = fareSettings.ShowTaxBreakdown,
            ShowServiceCharges = fareSettings.ShowServiceCharges,
            ShowSellingFare = fareSettings.ShowSellingFare
        };
    }

    // Routes to the correct template's generator based on whatever's
    // currently selected in TemplateComboBox. Adding a future template
    // means adding one entry here (and to TemplateCatalog) - nothing
    // else in this file needs to change.
    private string SelectedTemplateId =>
        (TemplateComboBox.SelectedItem as TemplateInfo)?.Id ?? "Standard";

    private byte[] GeneratePdfForSelectedTemplate(
        BookingModel booking, AgencySettingsModel agency,
        ItineraryPdfOptions options, Dictionary<string, string> logos) =>
        SelectedTemplateId switch
        {
            "Test1" => ItineraryPdfGeneratorTest1.Generate(booking, agency, options, logos),
            "Test2" => ItineraryPdfGeneratorTest2.Generate(booking, agency, options, logos),
            "Test3" => ItineraryPdfGeneratorTest3.Generate(booking, agency, options, logos),
            _ => ItineraryPdfGenerator.Generate(booking, agency, options, logos)
        };

    private void GenerateWordForSelectedTemplate(
        string outputPath, BookingModel booking, AgencySettingsModel agency,
        ItineraryPdfOptions options, Dictionary<string, string> logos)
    {
        switch (SelectedTemplateId)
        {
            case "Test1":
                ItineraryWordGeneratorTest1.Generate(outputPath, booking, agency, options, logos);
                break;
            case "Test2":
                ItineraryWordGeneratorTest2.Generate(outputPath, booking, agency, options, logos);
                break;
            case "Test3":
                ItineraryWordGeneratorTest3.Generate(outputPath, booking, agency, options, logos);
                break;
            default:
                ItineraryWordGenerator.Generate(outputPath, booking, agency, options, logos);
                break;
        }
    }

    // Resolves a logo for every distinct marketing airline across all
    // segments, once, before generation starts - QuestPDF/DocX generation
    // itself is synchronous, but the underlying resolution chain
    // (AirlineLogoResolver) can hit the network on a cache miss, so this
    // has to happen up front rather than inside the generator.
    private async Task<Dictionary<string, string>> ResolveAirlineLogosAsync(BookingModel booking)
    {
        var result = new Dictionary<string, string>();

        var codes = booking.Segments
            .Select(s => Services.AirlineLogoResolver.GetAirlineCode(s.MarketingAirline))
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct()!;

        foreach (string code in codes)
        {
            var path = await Services.AirlineLogoResolver.GetLogoFilePathAsync(code);

            if (!string.IsNullOrWhiteSpace(path))
            {
                result[code] = path;
            }
        }

        return result;
    }

    // Returns one BookingModel per passenger when the checkbox is checked,
    // or the single original booking otherwise. Segments (flight legs) are
    // shared/unfiltered - they're the same physical flights regardless of
    // passenger. Passengers, Tickets, and Emds are filtered down to just
    // that one passenger's own records.
    private List<(string Label, BookingModel Booking)> BuildOutputSet()
    {
        if (SeparatePerPassengerCheckBox.IsChecked != true)
        {
            return new List<(string, BookingModel)> { (_booking.PNR, _booking) };
        }

        var results = new List<(string, BookingModel)>();

        foreach (var passenger in _booking.Passengers)
        {
            var filtered = new BookingModel
            {
                BookingReference = _booking.BookingReference,
                PNR = _booking.PNR,
                BookingStatus = _booking.BookingStatus,
                CreatedDate = _booking.CreatedDate,
                TicketHasBeenIssued = _booking.TicketHasBeenIssued,
                ETicketExists = _booking.ETicketExists,
                TicketIssuanceType = _booking.TicketIssuanceType,
                TicketActionDate = _booking.TicketActionDate,
                LastModifiedDate = _booking.LastModifiedDate,
                AgencyName = _booking.AgencyName,
                Segments = _booking.Segments,
                Remarks = _booking.Remarks,
                Contacts = _booking.Contacts,
                Fare = _booking.Fare,

                Passengers = new List<PassengerModel> { passenger },

                Tickets = _booking.Tickets
                    .Where(t => MatchesPassenger(t.PassengerName, passenger))
                    .ToList(),

                Services = _booking.Services
                    .Where(s => MatchesPassenger(s.PassengerName, passenger))
                    .ToList(),

                Emds = _booking.Emds
                    .Where(e => MatchesPassenger(e.PassengerName, passenger))
                    .ToList()
            };

            results.Add((passenger.FullName, filtered));
        }

        return results;
    }

    // Ticket/Service/Emd passenger names come from the SDK in
    // "SURNAME/FIRSTNAME PREFIX" form, while PassengerModel.FullName is
    // built as "Title FirstName MiddleName LastName". Matching on surname
    // alone silently matched every passenger sharing a surname (common
    // for families and group PNRs, confirmed as a real, frequent case -
    // not an edge case) - now requires both surname AND first name to
    // match, which resolves that collision in the overwhelming majority
    // of real bookings, since group members sharing a surname almost
    // always still have different first names.
    private static bool MatchesPassenger(string recordPassengerName, PassengerModel passenger)
    {
        if (string.IsNullOrWhiteSpace(recordPassengerName) ||
            string.IsNullOrWhiteSpace(passenger.LastName))
        {
            return false;
        }

        var parts = recordPassengerName.Split('/');
        var recordSurname = parts.Length > 0 ? parts[0].Trim() : "";
        var recordRemainder = parts.Length > 1 ? parts[1].Trim() : "";

        bool surnameMatches = recordSurname.Equals(
            passenger.LastName, StringComparison.OrdinalIgnoreCase);

        if (!surnameMatches)
            return false;

        // First name check - the record's remainder is "FIRSTNAME PREFIX"
        // (e.g. "MUSTAFA MR"), so check whether it starts with the
        // passenger's first name rather than requiring an exact full
        // match, since prefix/title formatting can vary slightly.
        if (string.IsNullOrWhiteSpace(passenger.FirstName))
        {
            // No first name to disambiguate with - fall back to
            // surname-only (better than refusing to match at all).
            return true;
        }

        return recordRemainder.StartsWith(
            passenger.FirstName, StringComparison.OrdinalIgnoreCase);
    }

    private async void PreviewPdfButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ApplicationLogger.Information(
                "PDF itinerary preview generation started.");

            StatusText.Text = "Resolving airline logos...";

            var agency = LoadAgencySettingsWithDefaultLogo();
            var outputs = BuildOutputSet();
            var logos = await ResolveAirlineLogosAsync(_booking);

            StatusText.Text = "Generating itinerary...";

            Directory.CreateDirectory(ItineraryFolder);

            var generatedFiles = new List<string>();

            // Fixed filenames (Itinerary.pdf, or Itinerary_1.pdf/Itinerary_2.pdf
            // for multiple passengers) instead of one named after the PNR
            // + passenger label - each Preview click overwrites the same
            // file(s) rather than accumulating a new one on disk every
            // time. Real PNR-based naming only happens on Save.
            int index = 0;

            foreach (var (label, booking) in outputs)
            {
                var pdfBytes = GeneratePdfForSelectedTemplate(booking, agency, BuildOptions(), logos);

                var itineraryFile = Path.Combine(
                    ItineraryFolder,
                    outputs.Count > 1 ? $"Itinerary_{++index}.pdf" : "Itinerary.pdf");

                try
                {
                    File.WriteAllBytes(itineraryFile, pdfBytes);
                }
                catch (IOException)
                {
                    // Same-named file from a previous Itinerary click is
                    // still open in a viewer and locked - fall back to a
                    // timestamped name just this once rather than failing
                    // the whole preview.
                    itineraryFile = Path.Combine(
                        ItineraryFolder,
                        $"Itinerary_{DateTime.Now:HHmmss}.pdf");
                    File.WriteAllBytes(itineraryFile, pdfBytes);
                }

                generatedFiles.Add(itineraryFile);
            }

            // Open every generated file, not just the first - each
            // passenger's PDF was already being correctly generated
            // before, just never actually shown to the user.
            foreach (var file in generatedFiles)
            {
                Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
            }

            StatusText.Text = outputs.Count > 1
                ? $"Itinerary opened for all {outputs.Count} passengers."
                : "Itinerary opened in your default PDF viewer.";

            ApplicationLogger.Information(
                $"PDF itinerary preview completed. Output count: {generatedFiles.Count}. Template: {SelectedTemplateId}.");
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error(
                "PDF itinerary preview generation failed.",
                ex);

            StatusText.Text = "";
            MessageBox.Show(
                "Could not generate itinerary: " + ex.Message,
                "TravelTech",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private async void PreviewWordButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            ApplicationLogger.Information(
                "Word itinerary preview generation started.");

            StatusText.Text = "Resolving airline logos...";

            var agency = LoadAgencySettingsWithDefaultLogo();
            var outputs = BuildOutputSet();
            var logos = await ResolveAirlineLogosAsync(_booking);

            StatusText.Text = "Generating itinerary...";

            Directory.CreateDirectory(ItineraryFolder);

            var generatedFiles = new List<string>();

            int index = 0;

            foreach (var (label, booking) in outputs)
            {
                var itineraryFile = Path.Combine(
                    ItineraryFolder,
                    outputs.Count > 1 ? $"Itinerary_{++index}.docx" : "Itinerary.docx");

                // Unlike the PDF generator (returns bytes), the Word
                // generator writes straight to a path - hand it the
                // itinerary temp file directly rather than saving elsewhere
                // first.
                GenerateWordForSelectedTemplate(itineraryFile, booking, agency, BuildOptions(), logos);

                generatedFiles.Add(itineraryFile);
            }

            foreach (var file in generatedFiles)
            {
                Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
            }

            StatusText.Text = outputs.Count > 1
                ? $"Itinerary opened for all {outputs.Count} passengers."
                : "Itinerary opened in your default Word viewer.";

            ApplicationLogger.Information(
                $"Word itinerary preview completed. Output count: {generatedFiles.Count}. Template: {SelectedTemplateId}.");
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error(
                "Word itinerary preview generation failed.",
                ex);
            StatusText.Text = "";
            MessageBox.Show(
                "Could not generate itinerary: " + ex.Message,
                "TravelTech",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private async void SavePdfButton_Click(object sender, RoutedEventArgs e)
    {
        var outputs = BuildOutputSet();
        var agency = LoadAgencySettingsWithDefaultLogo();

        if (outputs.Count == 1)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "PDF file (*.pdf)|*.pdf",
                FileName = $"Itinerary_{_booking.PNR}.pdf"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                ApplicationLogger.Information(
                    "PDF save operation started.");

                StatusText.Text = "Resolving airline logos...";
                var logos = await ResolveAirlineLogosAsync(_booking);

                var pdfBytes = GeneratePdfForSelectedTemplate(outputs[0].Booking, agency, BuildOptions(), logos);
                File.WriteAllBytes(dialog.FileName, pdfBytes);
                ApplicationLogger.Information(
                    "PDF itinerary saved successfully.");

                StatusText.Text = "Saved: " + dialog.FileName;
            }
            catch (Exception ex)
            {
                ApplicationLogger.Error("PDF itinerary save failed.", ex);
                StatusText.Text = "";
                MessageBox.Show("Could not save PDF: " + ex.Message, "TravelTech",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            return;
        }

        // Multiple passengers - pick a folder, one file per passenger.
        var folderDialog = new OpenFolderDialog { Title = "Choose a folder to save itineraries" };

        if (folderDialog.ShowDialog() != true)
            return;

        try
        {
            ApplicationLogger.Information(
                $"PDF batch save operation started. Output count: {outputs.Count}.");

            StatusText.Text = "Resolving airline logos...";
            var logos = await ResolveAirlineLogosAsync(_booking);

            foreach (var (label, booking) in outputs)
            {
                var pdfBytes = GeneratePdfForSelectedTemplate(booking, agency, BuildOptions(), logos);
                var fileName = $"Itinerary_{booking.PNR}_{MakeFileSafe(label)}.pdf";
                File.WriteAllBytes(Path.Combine(folderDialog.FolderName, fileName), pdfBytes);
            }

            ApplicationLogger.Information(
                $"PDF batch save completed successfully. Output count: {outputs.Count}.");

            StatusText.Text = $"Saved {outputs.Count} files to: {folderDialog.FolderName}";
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error("PDF batch save failed.", ex);

            StatusText.Text = "";
            MessageBox.Show("Could not save PDFs: " + ex.Message, "TravelTech",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void SaveWordButton_Click(object sender, RoutedEventArgs e)
    {
        var outputs = BuildOutputSet();
        var agency = LoadAgencySettingsWithDefaultLogo();

        if (outputs.Count == 1)
        {
            var dialog = new SaveFileDialog
            {
                Filter = "Word document (*.docx)|*.docx",
                FileName = $"Itinerary_{_booking.PNR}.docx"
            };

            if (dialog.ShowDialog() != true)
                return;

            try
            {
                ApplicationLogger.Information(
                    "Word save operation started.");

                StatusText.Text = "Resolving airline logos...";
                var logos = await ResolveAirlineLogosAsync(_booking);

                GenerateWordForSelectedTemplate(
                    dialog.FileName, outputs[0].Booking, agency, BuildOptions(), logos);
                StatusText.Text = "Saved: " + dialog.FileName;

                ApplicationLogger.Information(
                    "Word itinerary saved successfully.");
            }
            catch (Exception ex)
            {
                ApplicationLogger.Error("Word itinerary save failed.", ex);
                StatusText.Text = "";
                MessageBox.Show("Could not save Word document: " + ex.Message, "TravelTech",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }

            return;
        }

        var folderDialog = new OpenFolderDialog { Title = "Choose a folder to save itineraries" };

        if (folderDialog.ShowDialog() != true)
            return;

        try
        {
            ApplicationLogger.Information(
                $"Word batch save operation started. Output count: {outputs.Count}.");

            StatusText.Text = "Resolving airline logos...";
            var logos = await ResolveAirlineLogosAsync(_booking);

            foreach (var (label, booking) in outputs)
            {
                var fileName = $"Itinerary_{booking.PNR}_{MakeFileSafe(label)}.docx";
                GenerateWordForSelectedTemplate(
                    Path.Combine(folderDialog.FolderName, fileName), booking, agency, BuildOptions(), logos);
            }

            ApplicationLogger.Information(
                $"Word batch save completed successfully. Output count: {outputs.Count}.");

            StatusText.Text = $"Saved {outputs.Count} files to: {folderDialog.FolderName}";
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error("Word batch save failed.", ex);

            StatusText.Text = "";
            MessageBox.Show("Could not save Word documents: " + ex.Message, "TravelTech",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private static string MakeFileSafe(string value)
    {
        foreach (var c in Path.GetInvalidFileNameChars())
        {
            value = value.Replace(c, '_');
        }

        return value.Replace(" ", "_").Replace("/", "_");
    }

    private async void SendEmailButton_Click(object sender, RoutedEventArgs e)
    {
        var recipientWindow = new RecipientEmailWindow { Owner = this };

        if (recipientWindow.ShowDialog() != true)
            return;

        var recipientEmail = recipientWindow.RecipientEmail;

        var choiceWindow = new SendEmailChoiceWindow { Owner = this };

        if (choiceWindow.ShowDialog() != true || choiceWindow.Choice == SendEmailChoice.Cancelled)
            return;

        try
        {
            ApplicationLogger.Information("Email send operation started.");

            StatusText.Text = "Preparing itinerary...";

            var agency = LoadAgencySettingsWithDefaultLogo();
            var outputs = BuildOutputSet();
            var logos = await ResolveAirlineLogosAsync(_booking);

            Directory.CreateDirectory(ItineraryFolder);

            var attachmentPaths = new List<string>();
                        
            foreach (var (label, booking) in outputs)
            {
                var pdfBytes = GeneratePdfForSelectedTemplate(booking, agency, BuildOptions(), logos);

                var filePath = Path.Combine(
                    ItineraryFolder, $"Itinerary_{booking.PNR}_{MakeFileSafe(label)}.pdf");

                File.WriteAllBytes(filePath, pdfBytes);
                attachmentPaths.Add(filePath);
            }

            ApplicationLogger.Information(
                $"Itinerary email attachments prepared. Attachment count: {attachmentPaths.Count}.");

            var subject = $"Your Itinerary - {_booking.PNR}";

            var bodyText =
                $"Dear {(_booking.Passengers.FirstOrDefault()?.FullName ?? "Traveller")},\r\n\r\n" +
                $"Please find attached your travel itinerary for booking {_booking.PNR}.\r\n\r\n" +
                "Regards,\r\n" +
                (string.IsNullOrWhiteSpace(agency.AgencyName) ? "Your Travel Agency" : agency.AgencyName);

            if (choiceWindow.Choice == SendEmailChoice.Outlook)
            {
                var result = OutlookLauncher.Send(recipientEmail, subject, bodyText, attachmentPaths);

                ApplicationLogger.Information(
                    result.Success
                        ? "Outlook email handoff completed."
                        : "Outlook email handoff failed.");

                StatusText.Text = result.Success
                    ? (result.AttachmentsIncluded
                        ? "Opened in Outlook with attachment(s) ready to send."
                        : "Opened in your default mail app. Please attach the file(s) manually before sending.")
                    : "Could not open an email client: " + result.ErrorMessage;
            }
            else
            {
                var emailSettings = SettingsFileService.Load().Email;

                StatusText.Text = "Sending email...";

                var result = await SmtpEmailSender.SendAsync(
                    emailSettings, recipientEmail, subject, bodyText, attachmentPaths);

                ApplicationLogger.Information(
                    result.Success
                        ? "SMTP email sent successfully."
                        : "SMTP email sending failed.");

                if (!result.Success)
                {
                    ApplicationLogger.Warning(
                        "SMTP email failure details: " +
                        (emailSettings.IsConfigured
                            ? "SMTP operation returned an unsuccessful result."
                            : "SMTP settings are not configured."));
                }

                StatusText.Text = result.Success
                    ? "Email sent successfully to " + recipientEmail
                    : "Failed to send email: " + result.ErrorMessage +
                      (emailSettings.IsConfigured ? "" : " (Check Settings > Email for SMTP configuration.)");
            }
        }
        catch (Exception ex)
        {
            ApplicationLogger.Error("Email send operation failed.", ex);
            StatusText.Text = "";
            MessageBox.Show(
                "Could not send itinerary: " + ex.Message,
                "TravelTech",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }
}