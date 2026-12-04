<h1 align="center">BlackSharp.Hardware.Network</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.Network logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Network?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.Network/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Network?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.Network/)

`BlackSharp.Hardware.Network` discovers network interfaces, exposes their
configuration, link state and transfer telemetry.

## Features

- Physical and virtual interface discovery
- Link and operational state
- IPv4 and IPv6 addresses
- Link speed
- Upload and download rates
- Total transferred data
- Wireless metadata
- Temperature telemetry for supported network adapters
- Hardware-change monitoring
- Interface filtering options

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
dotnet add package BlackSharp.Hardware.Network
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | .NET network interfaces and Windows adapter metadata |
| Linux | ✅ | .NET network interfaces, sysfs, `/proc/net/wireless` and direct `nl80211` link rates |
| Other | ✅ | Portable .NET network-interface information |

Platform-specific metadata may be unavailable on operating systems without a
dedicated enrichment backend.

## Usage

Provider options control which interface kinds are included.

```csharp
using System;
using BlackSharp.Hardware.Network.Provider;

using var provider = new NetworkHardwareProvider(
    new NetworkHardwareProviderOptions
    {
        IncludeInactiveInterfaces       = false,
        IncludeVirtualInterfaces        = false,
        IncludeHiddenOrFilterInterfaces = false,
    });

var adapters = provider.DiscoverNetworkHardware();

provider.RefreshNetworkHardware(adapters);

foreach (var adapter in adapters)
{
    Console.WriteLine($"{adapter.Name}: {adapter.Sensors.Count} sensors");
}
```

Dispose the provider when network-change monitoring is no longer required.
