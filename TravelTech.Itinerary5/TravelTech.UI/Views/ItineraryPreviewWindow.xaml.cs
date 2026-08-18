using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Win32;
using TravelTech.Core.Services;
using TravelTech.PDF;
using TravelTech.Shared.Models;

namespace TravelTech.UI.Views;

public partial class ItineraryPreviewWindow : Window
{
    private readonly BookingModel _booking;

    private static readonly string PreviewFolder =
        Path.Combine(Path.GetTempPath(), "TravelTechItineraryPreview");

    public ItineraryPreviewWindow(BookingModel booking)
    {
        InitializeComponent();

        _booking = booking;

        var fareSettings = SettingsFileService.Load().Fare;
        ShowFareCheckBox.IsChecked = !fareSettings.HideFareCompletely;
    }

    private ItineraryPdfOptions BuildOptions() =>
        new ItineraryPdfOptions
        {
            ShowFare = ShowFareCheckBox.IsChecked == true
        };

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
    // built as "Title FirstName MiddleName LastName" - match on surname
    // only, same approach used for Seat matching earlier, since matching
    // the full formatted string both ways is too brittle.
    private static bool MatchesPassenger(string recordPassengerName, PassengerModel passenger)
    {
        if (string.IsNullOrWhiteSpace(recordPassengerName) ||
            string.IsNullOrWhiteSpace(passenger.LastName))
        {
            return false;
        }

        return recordPassengerName.IndexOf(
            passenger.LastName, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private async void PreviewPdfButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Text = "Resolving airline logos...";

            var agency = SettingsFileService.Load().Agency;
            var outputs = BuildOutputSet();
            var logos = await ResolveAirlineLogosAsync(_booking);

            StatusText.Text = "Generating preview...";

            Directory.CreateDirectory(PreviewFolder);

            var generatedFiles = new List<string>();

            foreach (var (label, booking) in outputs)
            {
                var pdfBytes = ItineraryPdfGenerator.Generate(booking, agency, BuildOptions(), logos);

                var safeLabel = MakeFileSafe(label);
                var previewFile = Path.Combine(
                    PreviewFolder, $"Itinerary_{booking.PNR}_{safeLabel}_Preview.pdf");

                File.WriteAllBytes(previewFile, pdfBytes);

                generatedFiles.Add(previewFile);
            }

            // Open every generated file, not just the first - each
            // passenger's PDF was already being correctly generated
            // before, just never actually shown to the user.
            foreach (var file in generatedFiles)
            {
                Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
            }

            StatusText.Text = outputs.Count > 1
                ? $"Preview opened for all {outputs.Count} passengers."
                : "Preview opened in your default PDF viewer.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "";
            MessageBox.Show(
                "Could not generate preview: " + ex.Message,
                "TravelTech",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private async void PreviewWordButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Text = "Resolving airline logos...";

            var agency = SettingsFileService.Load().Agency;
            var outputs = BuildOutputSet();
            var logos = await ResolveAirlineLogosAsync(_booking);

            StatusText.Text = "Generating preview...";

            Directory.CreateDirectory(PreviewFolder);

            var generatedFiles = new List<string>();

            foreach (var (label, booking) in outputs)
            {
                var safeLabel = MakeFileSafe(label);
                var previewFile = Path.Combine(
                    PreviewFolder, $"Itinerary_{booking.PNR}_{safeLabel}_Preview.docx");

                // Unlike the PDF generator (returns bytes), the Word
                // generator writes straight to a path - hand it the
                // preview temp file directly rather than saving elsewhere
                // first.
                ItineraryWordGenerator.Generate(previewFile, booking, agency, BuildOptions(), logos);

                generatedFiles.Add(previewFile);
            }

            foreach (var file in generatedFiles)
            {
                Process.Start(new ProcessStartInfo(file) { UseShellExecute = true });
            }

            StatusText.Text = outputs.Count > 1
                ? $"Preview opened for all {outputs.Count} passengers."
                : "Preview opened in your default Word viewer.";
        }
        catch (Exception ex)
        {
            StatusText.Text = "";
            MessageBox.Show(
                "Could not generate preview: " + ex.Message,
                "TravelTech",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private async void SavePdfButton_Click(object sender, RoutedEventArgs e)
    {
        var outputs = BuildOutputSet();
        var agency = SettingsFileService.Load().Agency;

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
                StatusText.Text = "Resolving airline logos...";
                var logos = await ResolveAirlineLogosAsync(_booking);

                var pdfBytes = ItineraryPdfGenerator.Generate(outputs[0].Booking, agency, BuildOptions(), logos);
                File.WriteAllBytes(dialog.FileName, pdfBytes);
                StatusText.Text = "Saved: " + dialog.FileName;
            }
            catch (Exception ex)
            {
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
            StatusText.Text = "Resolving airline logos...";
            var logos = await ResolveAirlineLogosAsync(_booking);

            foreach (var (label, booking) in outputs)
            {
                var pdfBytes = ItineraryPdfGenerator.Generate(booking, agency, BuildOptions(), logos);
                var fileName = $"Itinerary_{booking.PNR}_{MakeFileSafe(label)}.pdf";
                File.WriteAllBytes(Path.Combine(folderDialog.FolderName, fileName), pdfBytes);
            }

            StatusText.Text = $"Saved {outputs.Count} files to: {folderDialog.FolderName}";
        }
        catch (Exception ex)
        {
            StatusText.Text = "";
            MessageBox.Show("Could not save PDFs: " + ex.Message, "TravelTech",
                MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private async void SaveWordButton_Click(object sender, RoutedEventArgs e)
    {
        var outputs = BuildOutputSet();
        var agency = SettingsFileService.Load().Agency;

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
                StatusText.Text = "Resolving airline logos...";
                var logos = await ResolveAirlineLogosAsync(_booking);

                ItineraryWordGenerator.Generate(
                    dialog.FileName, outputs[0].Booking, agency, BuildOptions(), logos);
                StatusText.Text = "Saved: " + dialog.FileName;
            }
            catch (Exception ex)
            {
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
            StatusText.Text = "Resolving airline logos...";
            var logos = await ResolveAirlineLogosAsync(_booking);

            foreach (var (label, booking) in outputs)
            {
                var fileName = $"Itinerary_{booking.PNR}_{MakeFileSafe(label)}.docx";
                ItineraryWordGenerator.Generate(
                    Path.Combine(folderDialog.FolderName, fileName), booking, agency, BuildOptions(), logos);
            }

            StatusText.Text = $"Saved {outputs.Count} files to: {folderDialog.FolderName}";
        }
        catch (Exception ex)
        {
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
}