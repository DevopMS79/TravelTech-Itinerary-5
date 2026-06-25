# TravelTech Itinerary 5

## Overview

TravelTech Itinerary 5 (TT5) is a modern, hybrid travel itinerary platform designed for travel agencies.

The system can operate:

- As a standalone application
- Integrated with Travelport Smartpoint
- Through future connectors such as Amadeus, Sabre, and REST APIs

---

## Solution Structure

```
TravelTech.UI
    WPF User Interface

TravelTech.Core
    Business Logic
    Providers
    Services
    Mappers

TravelTech.Shared
    Models
    DTOs

TravelTech.Connector
    Smartpoint Integration
    Export Services
```

---

## Design Principles

- MVVM architecture
- Provider pattern
- Hybrid deployment
- Offline-first operation
- JSON contract between Connector and TT5
- Modular architecture for future expansion