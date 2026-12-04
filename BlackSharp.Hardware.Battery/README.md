<h1 align="center">BlackSharp.Hardware.Battery</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.Battery logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Battery?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.Battery/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Battery?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.Battery/)

`BlackSharp.Hardware.Battery` discovers system batteries. It exposes metadata,
health information and live readings through typed battery properties and
shared hardware, sensor and report interfaces.

## Features

- Windows and Linux battery discovery
- Battery metadata and capabilities
- Capacity, charge and degradation values
- Voltage, power and current readings
- Remaining-time and temperature readings
- Logitech HID++ battery support
- Stable hardware and sensor identifiers
- Refresh and rediscovery
- Hardware-change notifications
- Text reports
- Nullable unavailable readings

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
dotnet add package BlackSharp.Hardware.Battery
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | Windows battery device interfaces, battery IOCTLs and Logitech HID++ |
| Linux | ✅ | `/sys/class/power_supply` (`power_supply`/sysfs) and Logitech HID++ |
| Other | ❌ | Discovery returns an empty collection |

The available values depend on the operating system, kernel driver, firmware and
battery. For example, some devices do not report temperature or an estimated
remaining time.

## Usage

`BatteryHardwareProvider` is the main entry point.

Discovery refreshes newly created battery objects. Call `Refresh()` to update
the readings during later polling cycles.

```csharp
using System;
using BlackSharp.Hardware.Battery.Provider;

var provider  = new BatteryHardwareProvider();
var batteries = provider.DiscoverBatteryHardware();

try
{
    foreach (var battery in batteries)
    {
        Console.WriteLine($"{battery.Name} ({battery.Manufacturer})");
        Console.WriteLine($"Charge: {battery.ChargeLevel?.ToString("0.0") ?? "unknown"} %");
        Console.WriteLine($"Voltage: {battery.Voltage?.ToString("0.000") ?? "unknown"} V");
        Console.WriteLine(battery.GetReport());
    }
}
finally
{
    foreach (var battery in batteries)
    {
        battery.Dispose();
    }
}
```

For generic monitoring integrations, each `BatteryHardware` also exposes
`Sensors` and `Information` collections through the shared hardware abstractions.

Call `Refresh()` before later samples, or call `DiscoverBatteryHardware()` again
to detect additions and removals.
Subscribe to `BatteryHardwareProvider.HardwareChanged` when those changes need to be observed.

Dispose discovered battery instances after the application no longer needs them.
