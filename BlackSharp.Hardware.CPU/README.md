<h1 align="center">BlackSharp.Hardware.CPU</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.CPU logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.CPU?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.CPU/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.CPU?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.CPU/)

`BlackSharp.Hardware.CPU` discovers processors, describes their topology and
exposes live CPU telemetry.

## Features

- Intel and AMD processor discovery
- Package, core and thread topology
- Hybrid-core identification
- Cache and feature information
- Protected Processor Inventory Number (PPIN) where exposed
- Temperature readings
- Clock and load readings
- Voltage, power and energy readings
- Stable hardware and sensor identifiers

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
dotnet add package BlackSharp.Hardware.CPU
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | CPUID, performance counters and HAWK hardware access |
| Linux | ✅ | CPUID, `/proc`, sysfs, hwmon and optional MSR access |
| Other | ❌ | Discovery returns an empty collection |

Low-level temperature, power and register readings require suitable hardware
support and operating-system permissions.

## Usage

Open the shared hardware-access device and pass it to `CPUHardwareProvider`.

```csharp
using System;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.CPU.Provider;

if (!DriverDevice.TryOpen(out var driver, out var failure))
{
    Console.Error.WriteLine(failure?.ToString() ?? "The driver could not be opened.");
    return;
}

using var openedDriver = driver;
var provider           = new CPUHardwareProvider(openedDriver);

foreach (var processor in provider.DiscoverCPUHardware())
{
    processor.Refresh();
    Console.WriteLine($"{processor.Name}: {processor.Sensors.Count} sensors");
}
```

Dispose the driver after all providers that use it have been disposed or stopped.
