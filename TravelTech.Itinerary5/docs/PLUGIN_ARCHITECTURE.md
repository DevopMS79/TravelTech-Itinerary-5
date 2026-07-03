# Plugin Architecture

## Status

**Phase 2 - In Progress**

---

# Objective

Understand how Smartpoint discovers, loads and communicates with third-party plugins in order to implement TravelTech Itinerary 5 using the same architecture.

---

# Current Understanding

The original TravelTechnology Itinerary is **not installed inside the Smartpoint installation folder**.

Instead it is installed separately.

Example:

C:\Program Files (x86)\TravelTechnology\TravelTechnology Itinerary\

This folder contains:

- TravelTechnology.Itinerary.Plugin.dll
- TravelTechnology.Itinerary.InvokeApp.exe
- Supporting DLLs

---

# Plugin Registration

Smartpoint contains:

C:\Program Files (x86)\Travelport\Smartpoint\PluginLocations

Inside this folder is:

TravelTechnology.Itinerary.xml

Contents:

```xml
<?xml version="1.0" encoding="utf-8"?>
<root>
    <folder relative="true">
        C:\Program Files (x86)\TravelTechnology\TravelTechnology Itinerary\
    </folder>
</root>