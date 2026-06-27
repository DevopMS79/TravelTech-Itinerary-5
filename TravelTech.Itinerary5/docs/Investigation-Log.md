# TT5 Engineering Investigation Log

## Purpose

Track every engineering investigation performed during the development of TT5.

---

## Investigation 001

### Subject

Plugin Lifecycle

### Status

Completed

### Result

Identified Smartpoint plugin startup sequence and event lifecycle.

---

## Investigation 002

### Subject

Booking Retrieval

### Status

Completed

### Result

Confirmed booking retrieval through

Helper.GetBookingFile()

↓

GalileoDesktopFactory

↓

RetrieveCurrentBookingFile()

↓

BookingFile

---

## Investigation 003

### Subject

BookingFile Domain Model

### Status

Completed

### Result

Identified BookingFile as the aggregate root of the Travelport domain model.

---

## Investigation 004

Passenger Domain

Status:

In Progress

---

Future investigations will continue to be documented here.


# Investigation 004 – Smartpoint SDK Integration

**Date:** 25 June 2026

## Objective

Validate the official Travelport SDK and establish the production integration architecture for TT5.

---

## Findings

### Travelport SDK

Verified that the Connector project successfully references the official Travelport.TravelData.dll.

Confirmed access to:

* BookingFile
* GalileoFactory
* Factory namespace
* Booking retrieval APIs

---

### Booking Retrieval

Confirmed that BookingFile retrieval follows this workflow:

RetrieveCurrentBookingFile()

↓

CreateBookingFileRetrievalRequest()

↓

SendSessionedXmlRequest()

↓

SendXmlRequest()

↓

ParseBookingFileResponse()

↓

BookingFile

---

### Architecture Decision

The internal SDK communication flow will not be reimplemented.

TT5 will rely on the official Travelport SDK for communication while keeping all SDK dependencies isolated inside TravelTech.Connector.

---

### Product Decision

TT5 will operate as an on-demand companion application.

It will not execute during Smartpoint startup.

Smartpoint performance must remain unaffected.

---

### Outcome

Reverse engineering phase completed.

Connector implementation phase begins.
