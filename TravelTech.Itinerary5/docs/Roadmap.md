# TT5 Product Roadmap

**Project:** TravelTech Itinerary 5 (TT5)

**Owner:** MSTech Solutions

**Current Version:** v0.7.1

**Status:** Active Development

---

# Product Vision

Develop TT5 into a modern, modular travel operations platform capable of replacing legacy itinerary applications while supporting future expansion into a complete travel management ecosystem.

---

# Phase 1 — Foundation ✅

Status: Completed

Deliverables:

* Solution Architecture
* Project Structure
* WPF Framework
* MVVM Foundation
* Settings Engine
* Theme Engine
* Booking Workspace
* Provider Pattern
* Booking Contracts
* Connector Foundation

---

# Phase 2 — Smartpoint Engineering 🔄

Status: In Progress

Current Investigation:

* ✅ Investigation 001 – Plugin Lifecycle
* ✅ Investigation 002 – Booking Retrieval
* ✅ Investigation 003 – BookingFile Domain Model
* ⏳ Investigation 004 – Passenger Domain
* ⏳ Investigation 005 – Flight Segment Domain
* ⏳ Investigation 006 – Fare Domain
* ⏳ Investigation 007 – Ticket Domain
* ⏳ Investigation 008 – Remarks Domain
* ⏳ Investigation 009 – Services Domain

Deliverables:

* Smartpoint Integration Specification
* Booking Mapping Matrix
* Smartpoint Adapter Design
* Production Connector Architecture

---

# Phase 3 — Smartpoint Connector

Status: Planned

Deliverables:

* SmartpointAdapter
* Booking Mapper
* Live Booking Loading
* Booking Validation
* Error Handling
* Logging

---

# Phase 4 — Production Features

Status: Planned

Deliverables:

* Professional PDF
* Email Integration
* Branding
* Licensing
* Auto Update
* Template Management

---

# Phase 5 — Commercial Release

Status: Planned

Deliverables:

* Installer
* User Documentation
* Administration Guide
* Deployment Package
* Beta Testing
* Production Release

---

# Long-Term Platform Vision

TravelTech Platform

Modules:

* Itinerary
* Invoice
* Hotel Voucher
* Visa Management
* Insurance
* CRM
* Customer Communication
* Reporting
* Analytics
* API
* Multi-GDS Support

---

# Current Focus

Complete Smartpoint domain analysis before implementing production connector code.

Engineering principle:

> Understand first. Implement second.


****** DATED 27/06/2026 *******

# Updated Engineering Roadmap

## ✅ Phase 1 — Foundation (Completed)

* Solution architecture
* WPF application
* Project structure
* Settings engine
* Theme engine

---

## ✅ Phase 2 — Core Platform (Completed)

* Booking domain
* DTO contracts
* Booking mapper
* Provider architecture
* Booking workspace
* JSON booking provider

---

## ✅ Phase 3 — Connector Foundation (Completed)

* TravelTech.Connector project
* ISmartpointAdapter
* SmartpointAdapter foundation
* TravelportBookingProvider foundation
* Travelport SDK integration
* Smartpoint architecture finalized

---

## 🔄 Phase 4 — Live Smartpoint Integration (Current)

Current Sprint

* Retrieve active BookingFile
* Implement TravelportBookingProvider
* Implement SmartpointAdapter
* Convert BookingFile to BookingContract
* Replace JSON provider

Success Criteria

* Load live booking from Smartpoint
* Display booking in TT5
* Zero impact on Smartpoint startup

---

## ⏳ Phase 5 — Production Features

* Professional PDF
* Email delivery
* Template engine
* Branding
* Printing

---

## ⏳ Phase 6 — Commercial Release

* Licensing
* Installer
* Automatic updater
* Logging
* Diagnostics
* Performance optimization

---

## 🎯 Version 1.0 Goal

A production-ready itinerary application capable of retrieving the active Smartpoint booking, generating professional itineraries, and operating independently of Smartpoint's startup lifecycle.

