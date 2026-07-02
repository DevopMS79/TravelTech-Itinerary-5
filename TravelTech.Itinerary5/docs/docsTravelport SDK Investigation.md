# Travelport SDK Investigation

Project:
TravelTech Itinerary 5 (TT5)

Started:
30 June 2026

---

# Objective

Integrate TT5 directly with Travelport Smartpoint using the official SDK.

---

# Environment

Smartpoint Version:
(enter installed version)

Travelport.TravelData.dll
Version:
11.7.1.16

Framework:
.NET Framework

TT5:
.NET 8

---

# Confirmed Facts

## SDK

✅ Travelport.TravelData.dll loads successfully under .NET Framework.

❌ Fails under .NET 8 due to runtime compatibility/dependency issues.

---

## CommunicationFactory

Confirmed:

```csharp
CommunicationFactory.CreateFactoryFromConfigFile();
```

exists.

Current result:

```
InvalidOperationException

Could not retrieve all settings from the configuration file.
```

Reason:

Factory attempts to create a Galileo Web Services instance requiring configuration.

---

## Dependencies

Required:

Travelport.TravelData.dll

Travelport.Smartpoint.InstallationData.dll

Additional dependencies may still exist.

---

## Booking API

Confirmed classes:

BookingFile

RetrieveBookingFile()

RetrieveCurrentBookingFile()

RecordLocator

Passengers

AirSegments

Remarks

Phones

EmailAddresses

---

## Missing Smartpoint Plugin Classes

Not found:

UIHelper

CurrentTEControl

TEControl

These appear to belong to a separate Smartpoint Plugin SDK.

---

## Current Architecture

TT5 (.NET 8)

↓

BookingContract

↓

JSON

↓

Connector

↓

Travelport SDK

---

## Open Questions

- How does Smartpoint expose the current CommunicationFactory?
- Which assembly contains UIHelper?
- How does a plugin obtain the active session?
- Can RetrieveBookingFile() be called without Smartpoint Plugin SDK?
- Is there another SDK package from Travelport?

---

# Investigation Log

### 30-Jun-2026

Created SDKHost (.NET Framework).

Successfully loaded Travelport.TravelData.dll.

Resolved missing InstallationData.dll dependency.

Reached CommunicationFactory.CreateFactoryFromConfigFile().

Current blocker:
Configuration required for Galileo Web Services instance.

## Session Log

### 02-Jul-2026

Objective:
Determine how Smartpoint exposes the active CommunicationFactory.

Status:
In Progress.

## Discovery #10

GalileoFactory is not the final implementation.

Confirmed derived classes:

- GalileoDesktopFactory
- GalileoWebServicesFactory

Current experiments using CommunicationFactory.CreateFactoryFromConfigFile() attempt to instantiate GalileoWebServicesFactory, resulting in configuration errors.

Hypothesis:

TT5 should use GalileoDesktopFactory because Smartpoint Desktop is already running and the user is signed in.

## Discovery #11

`GalileoDesktopFactory` exposes multiple public constructors.

Unlike `CommunicationFactory.CreateFactoryFromConfigFile()`, it appears designed to be instantiated directly.

It also exposes desktop-specific properties including:

- ClientId
- ConnectionName
- HostAddress
- LineAddress
- PCC
- SourceId
- VendorId

Hypothesis:

`GalileoDesktopFactory` is the correct entry point for Smartpoint Desktop integration.


## Discovery #12

Confirmed from SDK documentation:

`GalileoDesktopFactory` is a concrete implementation of `CommunicationFactory` that communicates using **Galileo XML Desktop**.

This strongly suggests that desktop integrations should instantiate `GalileoDesktopFactory` directly rather than using `CommunicationFactory.CreateFactoryFromConfigFile()`, which attempts to create a Galileo Web Services implementation.


## Discovery #13

GalileoDesktopFactory cannot be created without a Source ID.

Every public constructor requires `sourceId` as the first parameter.

The SDK documentation defines it only as:

"The Galileo Desktop source id."

Open Question:

How can the current Smartpoint Source ID be obtained?

## Discovery #14

Located:

C:\fp\machine\dat32com.ini

Confirmed connection names:

- MyConnection
- DefaultConnection

Both connections use:

Client Identifier = GHLNZMDR

Communication appears to use localhost IPC:

PrimaryIPCS = 127.0.0.1
SecondaryIPCS = 127.0.0.1

The configuration does NOT contain SourceId.

## Discovery #15

Investigated `SessionedCommunicationFactory`.

Confirmed constructor:

```csharp
protected SessionedCommunicationFactory()


---

````md
## Discovery #16

Investigated all `GalileoDesktopFactory` constructors.

Confirmed available constructors:

```csharp
GalileoDesktopFactory(string sourceId)

GalileoDesktopFactory(string sourceId,
                      string connectionName)

GalileoDesktopFactory(string sourceId,
                      string connectionName,
                      bool,
                      bool,
                      string)


---

````md
## Discovery #17

Investigated `TravelTechnology.Itinerary.Plugin.Helper`.

Located method:

```csharp
public static GalileoDesktopFactory GetDesktopFactory()
{
    return UIHelper.Instance.CurrentTEControl.Connection.CommunicationFactory
           as GalileoDesktopFactory;
}
```

Major finding:

The original Travelport Itinerary plugin never creates a new `GalileoDesktopFactory`.

Instead it retrieves Smartpoint's already initialized communication object.

This changed the investigation from:

Create GalileoDesktopFactory

to

Reuse Smartpoint CommunicationFactory.

## Discovery #18

Decompiled `Travelport.Smartpoint.dll`.

Located:

Travelport.Smartpoint.Helpers.UI.UIHelper

Confirmed navigation path:

UIHelper
    ↓
CurrentTEControl
    ↓
Connection
    ↓
CommunicationFactory

This proved that Smartpoint exposes its active communication object through the UI layer.

## Discovery #19

Investigated `Connection.CommunicationFactory`.

Confirmed implementation:

```csharp
public virtual SessionedCommunicationFactory CommunicationFactory
{
    get
    {
        return this._communicationFactory;
    }

    internal set
    {
        this._communicationFactory = value;
    }
}
```

Findings:

- CommunicationFactory is stored internally.
- Plugins cannot assign their own factory.
- Smartpoint owns the lifetime of the communication object.

## Discovery #20

Investigated `Connection` constructors.

Test constructor initializes:

```csharp
new UnitTestCommunicationFactory()
```

Used only for SDK testing.

Real constructor accepts an already initialized SessionedCommunicationFactory.

This confirmed Smartpoint creates the communication object before exposing it to plugins.

## Discovery #21

Located Smartpoint's creation of `GalileoDesktopFactory`.

Constructor call:

```csharp
new GalileoDesktopFactory(
    gdConnection.SourceId,
    gdConnection.ConnectionName.Name,
    false,
    gdConnection.ConnectionName.ApolloGalileoMode,
    "SMRT");
```

This was the first confirmed location where Smartpoint constructs the live desktop communication factory.

## Discovery #22

Investigated Smartpoint initialization.

Located inside:

TerminalCommunicationHelper

Confirmed that SourceId values are loaded from Smartpoint settings:

- Settings.Default.SourceId1G
- Settings.Default.SourceId1V
- Settings.Default.SourceId1GCopy
- Settings.Default.SourceId1VCopy

Conclusion:

SourceId is not generated dynamically.

It is loaded from Smartpoint configuration during startup.

## Discovery #23

Final architectural conclusion.

The original Itinerary plugin does NOT create or authenticate a GalileoDesktopFactory.

Instead it reuses Smartpoint's live communication session.

Recommended TravelTech Itinerary 5 architecture:

Smartpoint
    ↓
Live CommunicationFactory
    ↓
TravelTech Connector
    ↓
BookingContract
    ↓
TravelTech UI

Decision:

TT5 will integrate with Smartpoint's existing communication layer instead of recreating Smartpoint startup logic.

