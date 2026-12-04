<h1 align="center">BlackSharp.Hardware.Display</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.Display logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Display?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.Display/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Display?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.Display/)

`BlackSharp.Hardware.Display` discovers connected displays and exposes their EDID,
capabilities, modes and topology information.

## Features

- Display discovery
- EDID parsing
- Manufacturer and model identification
- Physical dimensions and native resolution
- Refresh-rate and mode information
- Color characteristics and gamut coverage
- Connection and panel-type information
- Display topology changes
- Opt-in DDC/CI brightness and power-mode readings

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
dotnet add package BlackSharp.Hardware.Display
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | SetupAPI, display configuration and registry |
| Linux | ✅ | DRM and EDID data from `/sys/class/drm` |
| macOS | ✅ | CoreGraphics display enumeration |
| Other | ❌ | Discovery returns an empty collection |

Some connection details and EDID extensions depend on the graphics driver and
display firmware.

## Usage

`DisplayHardwareProvider` discovers the active display topology.

```csharp
using System;
using BlackSharp.Hardware.Display.Provider;

using var provider = new DisplayHardwareProvider();

foreach (var display in provider.DiscoverDisplayHardware())
{
    Console.WriteLine($"{display.Name}: {display.Model}");
}
```

Dispose the provider when display-change monitoring is no longer required.
