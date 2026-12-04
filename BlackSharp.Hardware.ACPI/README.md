<h1 align="center">BlackSharp.Hardware.ACPI</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.ACPI logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.ACPI?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.ACPI/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.ACPI?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.ACPI/)

`BlackSharp.Hardware.ACPI` provides ACPI-based hardware integration for Windows
and Linux.

## Features

- Windows and Linux ACPI thermal-zone discovery
- Current temperature readings in degrees Celsius
- Stable hardware and sensor identifiers
- Refresh and rediscovery
- Nullable unavailable readings
- Thermal-zone readings
- On-demand raw ACPI table snapshots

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
dotnet add package BlackSharp.Hardware.ACPI
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | Thermal-zone queries through the driver; firmware-table API and ACPI registry for raw tables |
| Linux | ✅ | `/sys/class/thermal/thermal_zone*` with `type=acpitz`; raw tables from `/sys/firmware/acpi/tables` |
| Other | ❌ | Discovery returns an empty collection |

The available zones and temperatures depend on the firmware and operating
system. Linux `acpitz` readings that also appear under `/sys/class/hwmon` are
reported only once; non-ACPI zones such as `x86_pkg_temp` are not included.
Zones without a plausible initial temperature are omitted from discovery.

## Usage

`ACPIHardwareProvider` is the main entry point.

On Linux, it reads the thermal class. Discovery performs an initial
refresh, and `Refresh()` updates the temperature during later polling cycles.

```csharp
using System;
using BlackSharp.Hardware.ACPI.Provider;

var provider = new ACPIHardwareProvider();

foreach (var zone in provider.DiscoverHardware())
{
    Console.WriteLine(zone.Name);

    foreach (var sensor in zone.Sensors)
    {
        Console.WriteLine($"{sensor.Name}: {sensor.Value?.ToString("0.0") ?? "unavailable"} {sensor.Unit}");
    }
}
```

On Windows, pass an already open `DriverDevice` to the provider constructor:

```csharp
var provider = new ACPIHardwareProvider(openDriver, new ACPIHardwareProviderOptions());
```

Without a driver, Windows discovery returns an empty collection. Call
`Refresh()` before later samples, or call `DiscoverHardware()` again to detect
added and removed zones.
