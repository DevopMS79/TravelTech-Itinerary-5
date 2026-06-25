# TT5 Engineering Standards

**Project:** TravelTech Itinerary 5 (TT5)

**Owner:** MSTech Solutions

**Version:** 1.0

**Status:** Active

---

# Purpose

This document defines the engineering standards followed throughout the development of TravelTech Itinerary 5.

Every contributor should follow these standards to ensure consistency, maintainability, and long-term scalability.

---

# Core Engineering Principles

* Write code for readability first.
* Keep classes focused on a single responsibility.
* Favor composition over inheritance.
* Avoid duplicate business logic.
* Keep business logic out of the UI.
* Document architectural decisions.

---

# Project Structure

Each project must have a clear responsibility.

## TravelTech.UI

Presentation Layer

* Views
* ViewModels
* Themes
* Navigation

---

## TravelTech.Core

Business Logic

* Services
* Providers
* Domain Logic
* Mapping

---

## TravelTech.Shared

Shared contracts and DTOs.

---

## TravelTech.Connector

External system integration.

---

## TravelTech.PDF

Document generation.

---

## TravelTech.Communication

Email and messaging.

---

## TravelTech.Licensing

License management.

---

## TravelTech.Updater

Application updates.

---

# MVVM Rules

Views must never contain business logic.

ViewModels communicate with services.

Services communicate with providers.

Providers communicate with external systems.

---

# Naming Conventions

Classes

PascalCase

Example:

BookingService

PassengerModel

TicketProvider

---

Methods

PascalCase

Example:

LoadBooking()

GeneratePdf()

ExportBooking()

---

Private Fields

_prefixCamelCase

Example:

_bookingService

_logger

---

Interfaces

Prefix with I

Example:

IBookingProvider

IPdfGenerator

---

# Error Handling

Catch only exceptions that can be handled.

Never swallow exceptions silently.

Log unexpected exceptions.

Provide user-friendly messages.

---

# Logging

Future logging will use Serilog.

Important operations should be logged.

Errors must include sufficient diagnostic information.

---

# JSON Standards

Use camelCase property names where appropriate.

Version contracts when breaking changes occur.

Validate incoming data before mapping.

---

# Git Standards

Commit small, meaningful changes.

Each commit should represent one logical improvement.

Recommended format:

[Version] Short Description

Example:

[v0.8.0] Passenger Domain Mapping

---

# Documentation Standards

Major architectural changes must be documented.

Engineering investigations should be updated after significant discoveries.

Keep documentation synchronized with implementation.

---

# Future Standards

This document will evolve as TT5 grows.
