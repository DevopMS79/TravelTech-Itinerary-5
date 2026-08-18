using System.Linq;

namespace TravelTech.Shared.Models;

// Derives a human-readable booking status from segment statuses. Moved
// here from BookingWorkspaceView.xaml.cs (TravelTech.UI) so the PDF/Word
// generators (TravelTech.PDF) can compute the exact same status the live
// app shows, instead of relying on BookingModel.BookingStatus - which
// nothing in the mapping chain ever actually sets.
public static class BookingStatusHelper
{
    public static string GetStatus(BookingModel booking)
    {
        if (booking.Segments.Count == 0)
            return "NO FLIGHTS";

        var statuses = booking.Segments
            .Select(s => s.Status?.Trim().ToUpper())
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Distinct()
            .ToList();

        if (statuses.Count == 0)
            return "UNKNOWN";

        if (statuses.All(s => s == "HK"))
            return "CONFIRMED";

        if (statuses.All(s => s == "HX"))
            return "CANCELLED";

        if (statuses.Any(s => s == "TK"))
            return "SCHEDULE CHANGE";

        if (statuses.Any(s => s == "UC"))
            return "UNABLE TO CONFIRM";

        if (statuses.Any(s => s == "NO"))
            return "NO ACTION";

        if (statuses.Count > 1)
            return "MIXED STATUS";

        return statuses[0]!;
    }
}