# TT5 Smartpoint Integration Specification

**Project:** TravelTech Itinerary 5 (TT5)
**Owner:** MSTech Solutions
**Document Version:** 0.1 (Draft)
**Status:** In Progress
**Author:** MSTech Solutions Engineering
**Last Updated:** 25-Jun-2026

---

# Purpose

This document records the engineering investigations performed while designing the Smartpoint integration layer for TravelTech Itinerary 5.

The objective is **not** to reproduce the existing TravelTechnology Itinerary application.

The objective is to understand its architecture, extract the business knowledge, and implement a cleaner, maintainable, and extensible solution within TT5.

---

# Investigation 001

## Subject

Plugin Lifecycle

## Objective

Understand how the TravelTechnology Itinerary plugin is loaded by Travelport Smartpoint.

## Findings

The plugin derives from:

`HostPlugin`

and is registered using the Smartpoint plugin attribute.

During initialization it subscribes to Smartpoint lifecycle events including:

* OnSmartpointReady
* OnTerminalPreSend
* OnTerminalPreResponse

The itinerary is therefore event-driven rather than running as an independent desktop application.

## Conclusion

TT5 should not embed Smartpoint logic inside the UI.

All Smartpoint communication must be isolated inside the Connector layer.

## TT5 Equivalent

TravelTech.Connector

## Status

✅ Complete

---

# Investigation 002

## Subject

Booking Retrieval Entry Point

## Objective

Determine how the existing plugin retrieves the active booking.

## Findings

The plugin calls:

`Helper.GetBookingFile()`

Implementation:

```csharp
public static BookingFile GetBookingFile()
{
    BookingFile result = null;

    GalileoDesktopFactory galileoDesktopFactory =
        UIHelper.Instance.CurrentTEControl
            .Connection
            .CommunicationFactory as GalileoDesktopFactory;

    if (galileoDesktopFactory != null)
    {
        result = galileoDesktopFactory
            .RetrieveCurrentBookingFile();
    }

    return result;
}
```

`RetrieveCurrentBookingFile()` is declared as an abstract method within the Travelport SDK, indicating that the implementation resides inside Travelport's proprietary libraries.

## Engineering Discovery

The plugin does **not** retrieve booking information by parsing terminal text, XML files, or RAPT/RCLS data.

Instead, it requests a fully populated `BookingFile` object directly from the Travelport SDK.

## Conclusion

The Travelport SDK already exposes the booking as a structured object model.

TT5 should map this object into its own internal contract rather than attempting to parse Smartpoint terminal output.

## TT5 Equivalent

BookingFile

↓

BookingContract

↓

BookingMapper

↓

BookingModel

## Status

✅ Complete

---

# Investigation 003

## Subject

BookingFile Domain Model

## Objective

Understand the role of BookingFile within the Travelport object model.

## Findings

BookingFile is the aggregate root representing the complete booking.

The object contains numerous child collections and entities including:

* Record Locator
* Universal Record Locator
* Passengers
* Air Segments
* Hotel Segments
* Car Segments
* Cruise Segments
* Filed Fares
* Remarks
* Email Addresses
* Phone Numbers
* Optional Services
* Seat Assignments
* Queue Information
* Form of Payment
* Creation Information

## Engineering Discovery

BookingFile is the central business object supplied by the Travelport SDK.

The existing itinerary retrieves this object once and subsequently populates the user interface using its child collections.

## TT5 Design Decision

TT5 will adopt the same aggregate-root concept while remaining independent of the Travelport SDK.

Travelport BookingFile

↓

BookingContract

↓

BookingMapper

↓

BookingModel

↓

TT5 User Interface

This preserves separation between external vendor APIs and TT5's internal architecture.

## Status

✅ Complete

---

# Next Investigation

## Investigation 004

Passenger Domain Analysis

Objective:

Determine how passenger information is represented within BookingFile and define the mapping into TT5 PassengerModel.
