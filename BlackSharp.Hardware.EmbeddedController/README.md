<h1 align="center">BlackSharp.Hardware.EmbeddedController</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.EmbeddedController logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.EmbeddedController?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.EmbeddedController/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.EmbeddedController?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.EmbeddedController/)

`BlackSharp.Hardware.EmbeddedController` reads supported mainboard and notebook
embedded controllers and exposes their sensors and fan controls.

## Features

- Mainboard-specific EC profiles
- ACPI embedded-controller access
- Dell BIOS and SMI sensor access
- ChromeOS EC temperature and fan sensors
- Read-only IPMI BMC sensors
- Temperature readings
- Voltage readings
- Fan-speed readings
- Fan-control support
- Direct Lenovo Legion EC telemetry and fan targets
- Windows and Linux backends

## Supported .NET versions

| .NET version | Support |
| --- | --- |
| .NET Framework 4.7.2 | ✅ |
| .NET Framework 4.8.1 | ✅ |
| .NET Standard 2.0 | ✅ |
| .NET 8 | ✅ |
| .NET 9 | ✅ |
| .NET 10 | ✅ |
| .NET 11 | ✅ |

## NuGet

```shell
dotnet add package BlackSharp.Hardware.EmbeddedController
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | HAWK, ACPI, ChromeOS EC and vendor-specific firmware access |
| Linux | ✅ | hwmon, cros_ec and supported firmware interfaces |
| Other | ❌ | Discovery returns an empty collection |

Raw reads and fan-control writes require a supported board profile and suitable
operating-system permissions.

## Usage

The options-only constructor uses the available platform backend automatically.

Use the overload accepting a shared `DriverDevice` for low-level discovery
on Windows or low-level access on Linux.

```csharp
using System;
using BlackSharp.Hardware.EmbeddedController.Provider;

var provider = new EmbeddedControllerHardwareProvider(new EmbeddedControllerHardwareProviderOptions());

foreach (var controller in provider.DiscoverHardware())
{
    controller.Refresh();
    Console.WriteLine($"{controller.Name}: {controller.Sensors.Count} sensors");
}
```
