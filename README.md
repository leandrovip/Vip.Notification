
<h2 align="center"><strong>Vip.Notification</strong> - A simple toast alert notification for WinForms :coffee:</h2> 

<p align="center">
  <a href="https://raw.githubusercontent.com/leandrovip/Vip.Notification/master/LICENSE">
    <img src="https://img.shields.io/github/license/leandrovip/Vip.Notification" />
  </a>
  
  <a href="https://www.nuget.org/packages/Vip.Notification/">
    <img alt="Nuget" src="https://img.shields.io/nuget/dt/Vip.Notification?label=NuGet%20downloads&style=flat-square">
  </a>
  
  <a href="https://www.nuget.org/packages/Vip.Notification/">
     <img alt="NuGet" src="https://img.shields.io/nuget/v/Vip.Notification.svg">
  </a>
</p>

<p align="center">
<img src="https://github.com/leandrovip/Vip.Notification/blob/master/assets/demo-nofitication.gif?raw=true" width="45%" />
</p>

# Get Started

## Requisites
- .NetFramework 4.8+ (package versions up to 1.0.4 support .NetFramework 4.5+)

> **Upgrading from 1.0.x to 2.0:** `Alert.ShowSucess` was renamed to `Alert.ShowSuccess`.

## Step 0: Install via NuGet and declare using

```powershell
Install-Package Vip.Notification
```

```csharp
using Vip.Notification;
```

## Step 1: Call method Alert
```csharp
// Success
Alert.ShowSuccess("My message success here");

// Success with interval shown
Alert.ShowSuccess("My message success here", 2000);

// Information
Alert.ShowInformation("My message information here");

// Warning
Alert.ShowWarning("My message warning here");

// Error
Alert.ShowError("My message error here");

// Custom
// For custom is requisite 3 parameters
// Message - Message for print notification
// Image - Image for logo
// Color - Color for background 

Alert.ShowCustom("My custom message here", Image, Color.Blue);

// Custom with interval shown
Alert.ShowCustom("My custom message here", 2000, Image, Color.Blue);
```

## Remarks
- Default display interval is 1850 ms.
- Default display interval is also used when `interval` is zero or negative.
- `Alert` methods called from a background thread are dispatched to the UI thread of an open form of your application.
- Alerts appear at the bottom-right corner of the primary screen and stack upwards. Up to 9 are shown at the same time; a new alert closes the oldest one.
- Clicking anywhere on an alert closes it. Alerts stay on top but never take focus from the active window, neither when shown nor when clicked.

## Development
Technical documentation for contributors is available in [docs/](docs/) (architecture, build, conventions and technical debt).

License - MIT

:heart:

