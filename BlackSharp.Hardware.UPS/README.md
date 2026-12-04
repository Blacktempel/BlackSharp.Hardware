<h1 align="center">BlackSharp.Hardware.UPS</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.UPS logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.UPS?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.UPS/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.UPS?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.UPS/)

`BlackSharp.Hardware.UPS` discovers uninterruptible power supplies exposed by a
Network UPS Tools (NUT) server and reads their current measurements.

## Features

- Support through the NUT TCP protocol
- Read-only UPS discovery, refresh and rediscovery
- Charge, estimated runtime, load, input/output voltage and battery state
- Stable hardware and sensor identifiers
- Response-size limits and connection timeouts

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
dotnet add package BlackSharp.Hardware.UPS
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | NUT server TCP protocol |
| Linux | ✅ | NUT server TCP protocol |
| Other | ✅ | NUT server TCP protocol |

A NUT server must be configured separately and must support the target UPS. The
default endpoint is `127.0.0.1:3493`; no remote server is contacted unless
configured explicitly. The provider sends only `LIST UPS` and `LIST VAR` queries.
Unavailable readings remain null rather than becoming zero.

## Usage

```csharp
using BlackSharp.Hardware.UPS.Provider;
using System.Net;

var provider = new UPSHardwareProvider(new UPSHardwareProviderOptions
{
    Host = IPAddress.Loopback.ToString(),
    Port = 3493,
});

foreach (var ups in provider.DiscoverHardware())
{
    Console.WriteLine($"{ups.Name}: {ups.Sensors.Count} sensors");
    ups.Refresh();
}
```
