# Investigation 001

Date:
25-Jun-2026

File:
ItineraryViewModel.cs

Finding:

The plugin loads CurrentBookingFile using:

Helper.GetBookingFile()

CurrentBookingFile becomes the root object used throughout the itinerary.

Conclusion:

TT5 SmartpointAdapter must expose a single BookingContract rather than multiple independent retrieval methods.

Status:
Complete