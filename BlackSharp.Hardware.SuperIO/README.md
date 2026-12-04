<h1 align="center">BlackSharp.Hardware.SuperIO</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.SuperIO logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.SuperIO?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.SuperIO/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.SuperIO?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.SuperIO/)

`BlackSharp.Hardware.SuperIO` discovers supported Super I/O and SMBus monitoring
chips and exposes their mainboard sensors and fan controls.

## Features

- ITE, Nuvoton, Winbond and Fintek chips
- Mainboard-specific sensor mappings
- Voltage readings
- Temperature readings
- Fan-speed readings
- Fan-control support
- SMBus-connected monitoring chips
- Linux hwmon integration
- Human-readable hardware reports

The hardware database also includes older mainboards with legacy Super I/O chips.
Some of these systems may not support an operating system compatible with the library,
but their definitions are retained for completeness. Future releases _may_ expand support
for older operating systems and hardware.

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
dotnet add package BlackSharp.Hardware.SuperIO
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | Driver for Super I/O chips and SMBus monitoring devices |
| Linux | ✅ | hwmon and optional low-level hardware access |
| Other | ❌ | Super I/O access is not currently implemented |

Raw hardware access and fan-control writes require suitable permissions. On
Linux, hwmon readings are usually available.

## Usage

Pass a shared hardware-access device to discover low-level Super I/O hardware.

```csharp
using System;
using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.SuperIO.Provider;

if (!DriverDevice.TryOpen(out var driver, out var failure))
{
    Console.Error.WriteLine(failure?.ToString() ?? "The driver could not be opened.");
    return;
}

using var openedDriver = driver;
var provider           = new SuperIOHardwareProvider(openedDriver);

foreach (var hardware in provider.DiscoverHardware())
{
    hardware.Refresh();
    Console.WriteLine($"{hardware.Name}: {hardware.Sensors.Count} sensors");
}
```

The options-only provider constructor can be used when only platform-managed
sources, such as Linux hwmon, should be queried.
