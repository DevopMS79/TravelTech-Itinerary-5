# TT5 Smartpoint Integration

Version: 0.1

Status: Draft

---

## Purpose

Describe how TT5 integrates with Travelport Smartpoint.

---

## Connector

(To be completed)

---

## Booking Retrieval

(To be completed)

---

## Mapping

(To be completed)

---

## Smartpoint Adapter

(To be completed)

****** DATED 27/06/2026 *****

# Phase 3 – Smartpoint Connector Architecture

## Objective

Replace the legacy itinerary retrieval mechanism with a clean, modular Smartpoint connector while keeping TT5 independent from the Travelport SDK.

---

## Design Principles

* TT5 is an on-demand companion application.
* Smartpoint startup performance must never be affected.
* Connector is the only project referencing the Travelport SDK.
* Core and UI remain completely independent of Travelport assemblies.
* BookingContract is the boundary between Connector and Core.

---

## Connector Pipeline

```text
Travelport Smartpoint
        │
        ▼
TravelportBookingProvider
        │
        ▼
BookingFile
        │
        ▼
SmartpointAdapter
        │
        ▼
BookingContract
        │
        ▼
BookingMapper
        │
        ▼
BookingModel
        │
        ▼
TravelTech.UI
```

---

## Current Status

Completed

* Travelport SDK reference
* BookingFile verification
* GalileoFactory verification
* TravelportBookingProvider foundation
* SmartpointAdapter foundation
* Connector architecture approved

In Progress

* Live BookingFile retrieval
* BookingFile to BookingContract mapping

Pending

* Replace JSON provider with Smartpoint provider
* End-to-end Smartpoint integration
* Live itinerary generation
