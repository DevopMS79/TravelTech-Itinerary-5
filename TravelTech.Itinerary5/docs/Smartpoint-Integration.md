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
