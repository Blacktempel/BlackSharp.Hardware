<h1 align="center">BlackSharp.Hardware.SMBIOS</h1>

<p align="center">
    <img src="https://raw.githubusercontent.com/Blacktempel/BlackSharp.Hardware/HEAD/Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware.SMBIOS logo"/>
</p>

[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.SMBIOS?label=NuGet)](https://www.nuget.org/packages/BlackSharp.Hardware.SMBIOS/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.SMBIOS?label=Downloads)](https://www.nuget.org/packages/BlackSharp.Hardware.SMBIOS/)

`BlackSharp.Hardware.SMBIOS` reads, parses and reports SMBIOS firmware tables.

## Features

- SMBIOS entry-point detection
- Raw table access
- SMBIOS version information
- Structure and field parsing
- Baseboard information
- Chassis and system information
- Processor and memory structures
- Human-readable reports
- Raw-value preservation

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
dotnet add package BlackSharp.Hardware.SMBIOS
```

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | Windows firmware-table API |
| Linux | ✅ | `/sys/firmware/dmi/tables` |
| Other | ❌ | SMBIOS table access is not currently implemented |

Firmware permissions and virtual-machine configuration may limit the available
SMBIOS data.

## Usage

Build a complete report from the current system with one call.

```csharp
using System;
using BlackSharp.Hardware.SMBIOS.Reporting;

var report = SMBIOSReportBuilder.BuildCurrent();

Console.WriteLine(report);
```

Use `SMBIOSHardwareProvider` when SMBIOS structures should be exposed through the
shared hardware abstractions.
