# Smartpoint Integration

## Objective

Replace the existing TravelTechnology Itinerary plugin with TravelTech Itinerary 5.

---

## Architecture

Travelport Smartpoint

↓

TravelTech Connector

↓

BookingContract (JSON)

↓

TT5

---

## Current Status

- Plugin source code obtained
- Smartpoint events identified
- Travelport.TravelData dependency identified
- SmartpointAdapter interface created

---

## Next Investigation

- ItineraryViewModel
- Travelport.TravelData usage
- Passenger retrieval
- Flight retrieval
- Fare retrieval
- Ticket retrieval