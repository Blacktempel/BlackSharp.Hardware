<h1 align="center">BlackSharp.Hardware.GPU</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.GPU logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.GPU?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.GPU/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.GPU?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.GPU/)

`BlackSharp.Hardware.GPU` discovers graphics adapters and exposes live telemetry
for AMD, Intel and NVIDIA GPUs.

## Features

- AMD, Intel and NVIDIA adapter discovery
- Temperature readings
- Core and memory clocks
- GPU and memory load
- Power and voltage readings
- Fan-speed readings
- Memory usage
- Supported fan controls
- Stable PCI and hardware identifiers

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
dotnet add package BlackSharp.Hardware.GPU
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | SetupAPI, performance counters and vendor backends |
| Linux | ✅ | PCI/DRM sysfs, hwmon and NVML |
| Other | ❌ | Discovery returns an empty collection |

Available sensors and controls depend on the GPU vendor, model, installed driver
and current permissions.

## Usage

`GPUHardwareProvider` selects the available platform and vendor backends.

```csharp
using System;
using BlackSharp.Hardware.GPU.Provider;

var provider = new GPUHardwareProvider();
var adapters = provider.DiscoverGPUHardware();

try
{
    foreach (var adapter in adapters)
    {
        adapter.Refresh();
        Console.WriteLine($"{adapter.Name}: {adapter.Sensors.Count} sensors");
    }
}
finally
{
    foreach (var adapter in adapters)
    {
        adapter.Dispose();
    }
}
```
