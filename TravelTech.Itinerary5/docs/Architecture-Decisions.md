# TT5 Architecture Decisions

Project: TravelTech Itinerary 5

Status: Active

---

## Purpose

This document records significant architectural decisions made during the development of TT5.

Each decision includes:

* Context
* Decision
* Rationale
* Consequences

This provides historical context for future developers and helps explain why major technical choices were made.

---

# Decision 001

## Title

Hybrid Offline-First Architecture

### Context

Travel agencies require a responsive application that continues to function independently while integrating with Travelport Smartpoint.

### Decision

TT5 will be developed as an offline-first desktop application with optional connector-based integrations.

### Consequences

* Improved performance
* Reduced dependency on external systems
* Easier testing
* Future support for multiple GDS providers

---

# Decision 002

## Title

Provider Pattern

### Context

Booking data may originate from multiple sources.

### Decision

Introduce the `IBookingProvider` abstraction to separate booking retrieval from business logic.

### Consequences

* Easier testing
* Future extensibility
* Smartpoint-independent domain model

---

# Future Decisions

Additional architecture decisions will be documented here as the project evolves.
