<h1 align="center">BlackSharp.Hardware</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware/)

`BlackSharp.Hardware` combines the individual BlackSharp.Hardware providers into
one configurable monitoring facade.

## Features

- Fluent provider configuration
- Shared native-driver lifetime
- Parallel hardware discovery
- Periodic hardware rediscovery
- Synchronous and asynchronous refresh
- Unified hardware and sensor collection
- Hardware-change notifications
- Fan-control operations
- Complete diagnostic reports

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
dotnet add package BlackSharp.Hardware
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | Windows providers and the HAWK hardware backend |
| Linux | ✅ | Linux providers, sysfs, procfs, hwmon and native access |
| Other | ❌ | Complete hardware monitoring is not currently implemented |

Individual sensors still depend on the installed drivers, hardware capabilities
and current operating-system permissions.

## Usage

Select only the providers required by the application and open the configured
monitor.

```csharp
using System;
using BlackSharp.Hardware;

using var monitor = HardwareMonitor.Create()
    .WithBattery()
    .WithCPU()
    .WithGPU()
    .WithMemory()
    .WithNetwork()
    .WithStorage()
    .Open();

monitor.Refresh();

foreach (var hardware in monitor.Hardware)
{
    Console.WriteLine($"{hardware.Name}: {hardware.Sensors.Count} sensors");
}
```

Additional providers, rediscovery intervals, sensor lifecycles and driver options
can be configured through `HardwareMonitorBuilder` before calling `Open()`.

`HardwareMonitor` owns its registered providers and shared driver device. Dispose
the monitor after the application no longer needs hardware access.
