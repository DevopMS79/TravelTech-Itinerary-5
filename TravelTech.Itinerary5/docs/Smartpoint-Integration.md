# Smartpoint Integration

## Purpose

Describe how TT5 integrates with Travelport Smartpoint while remaining independent of Travelport-specific business logic.

---

## Integration Strategy

Travelport SDK

↓

BookingFile

↓

SmartpointAdapter

↓

BookingContract

↓

BookingMapper

↓

BookingModel

↓

TT5 UI

---

## Engineering Principles

* Smartpoint is a connector.
* TT5 owns the business logic.
* Vendor APIs never leak into the UI.
* Mapping occurs once.
* UI consumes TT5 models only.

---

## Current Status

Plugin lifecycle understood.

Booking retrieval understood.

BookingFile domain identified.

Passenger analysis in progress.

---

## Next Milestone

Complete BookingFile domain mapping before implementing the production SmartpointAdapter.


## Architectural Decisions

### AD-001

TravelTech.Connector is the only project allowed to reference the Travelport SDK.

---

### AD-002

TT5 is an on-demand companion application.

It does not execute during Smartpoint startup.

---

### AD-003

BookingContract is the boundary between Connector and Core.

Travelport SDK objects never leave the Connector project.

---

### AD-004

The Provider pattern allows multiple booking sources.

Current:

* FileBookingProvider

Future:

* SmartpointBookingProvider
* AmadeusBookingProvider
* SabreBookingProvider

