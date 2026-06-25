# TT5 Architecture Decisions

This document records all major architectural decisions for TravelTech Itinerary 5.

---

# Decision 001

**Title**

Hybrid Deployment

**Status**

Approved

**Date**

25-Jun-2026

**Decision**

TravelTech Itinerary 5 shall operate in Hybrid mode.

The application must support:

- Standalone execution
- Smartpoint integration

**Reason**

This allows TT5 to operate independently from Smartpoint while still integrating with it when available.

---

# Decision 002

**Title**

Provider Pattern

**Status**

Approved

**Date**

25-Jun-2026

**Decision**

All booking sources must implement:

IBookingProvider

**Reason**

Future booking providers (Smartpoint, Amadeus, Sabre, REST API, etc.) can be added without changing the UI.

---

# Decision 003

**Title**

Connector Architecture

**Status**

Approved

**Decision**

TravelTech Connector shall generate BookingContract JSON files.

TT5 shall consume those contracts.

**Reason**

Separating the connector from TT5 makes the application independent of Smartpoint APIs and easier to maintain.

---

# Decision 004

**Title**

DTO Contract Layer

**Status**

Approved

**Decision**

All external booking data must pass through BookingContract before entering TT5.

**Reason**

This isolates TT5's internal models from external systems.