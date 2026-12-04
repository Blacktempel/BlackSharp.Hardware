<h1 align="center">BlackSharp.Hardware.AuxiliaryControllers</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.AuxiliaryControllers logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.AuxiliaryControllers?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.AuxiliaryControllers/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.AuxiliaryControllers?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.AuxiliaryControllers/)

`BlackSharp.Hardware.AuxiliaryControllers` discovers supported auxiliary
mainboard controllers and exposes their sensor readings.

## Features

- MSI NUC126 controller discovery
- Board-profile selection
- Voltage readings
- Temperature readings
- Fan-speed readings
- Water-flow readings
- Stable hardware and sensor identifiers
- Refresh and hardware-change notifications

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
dotnet add package BlackSharp.Hardware.AuxiliaryControllers
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | HID access and Windows mainboard identity |
| Linux | ✅ | HID access and Linux mainboard identity |
| Other | ❌ | Discovery returns an empty collection |

Available controllers and readings depend on the mainboard model, firmware and
connected auxiliary controller.

## Usage

`Nuc126HardwareProvider` is the main entry point for supported MSI auxiliary
controllers.

```csharp
using System;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Provider;

using var provider = new Nuc126HardwareProvider();

foreach (var controller in provider.DiscoverNuc126Hardware())
{
    controller.Refresh();
    Console.WriteLine($"{controller.Name}: {controller.Sensors.Count} sensors");
}
```

Dispose the provider when monitoring stops to release underlying HID resources.
