<h1 align="center">BlackSharp.Hardware</h1>

<p align="center">
    <img src="Assets/BlackSharpHardwareLogoFull.png" width="192" height="192" alt="BlackSharp.Hardware logo"/>
</p>

[![Windows](https://img.shields.io/badge/Windows-x64-0078D4?logo=windows)](#supported-platforms)
[![Linux](https://img.shields.io/badge/Linux-x64-FCC624?logo=linux&logoColor=black)](#supported-platforms)
[![Build](https://img.shields.io/github/actions/workflow/status/Blacktempel/BlackSharp.Hardware/build.yml?branch=master&label=Build&logo=githubactions&logoColor=white)](https://github.com/Blacktempel/BlackSharp.Hardware/actions/workflows/build.yml)
[![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware?label=NuGet&color=AD1800&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware/)
[![NuGet downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware?label=Downloads&color=AD1800&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware/)
[![.NET Framework](https://img.shields.io/badge/Framework-4.7.2%20%7C%204.8.1-512BD4?logo=dotnet&logoColor=white&labelColor=555555)](#supported-net-versions)
[![.NET](https://img.shields.io/badge/8%20%7C%209%20%7C%2010%20%7C%2011-912BD4?logo=dotnet&logoColor=white&labelColor=555555)](#supported-net-versions)
[![GitHub Sponsors](https://img.shields.io/badge/GitHub%20Sponsors-Sponsor-EA4AAA?logo=githubsponsors&logoColor=white)](https://github.com/sponsors/Blacktempel)
[![PayPal](https://img.shields.io/badge/PayPal-Donate-003087?logo=paypal&logoColor=white)](https://paypal.me/Blacktempel)
[![License](https://img.shields.io/badge/License-MPL--2.0-FF7518)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/Blacktempel/BlackSharp.Hardware?display_name=tag&label=Release&color=007EC6&logo=github&logoColor=white)](https://github.com/Blacktempel/BlackSharp.Hardware/releases/latest)

**Cross-platform hardware discovery, telemetry and control for .NET.**

BlackSharp.Hardware turns platform-specific hardware access into a consistent,
provider-based model for applications and libraries. It discovers hardware,
exposes live sensors and supported controls, manages refresh and rediscovery,
and produces structured diagnostic information on Windows and Linux.

Use the aggregate `BlackSharp.Hardware` package for the complete monitoring
facade or reference only the provider packages required by your application.

## Key capabilities

- **Modular packages** that support both a complete monitoring facade and
  narrowly selected hardware providers
- **Cross-platform implementations** for Windows and Linux behind shared
  hardware, sensor and control abstractions
- **Broad hardware coverage** spanning CPUs, GPUs, memory, mainboards,
  storage, networking, batteries, displays, cooling, power supplies and more
- **Live telemetry and supported controls**, including fan and device control
  paths exposed by compatible hardware
- **Managed lifecycle behavior** with synchronous and asynchronous refresh,
  periodic rediscovery and hardware-change notifications
- **Stable identifiers and diagnostics** for applications, services and
  support tooling
- **Low-level access through
  [BlackSharp.Driver](https://github.com/Blacktempel/BlackSharp.Driver)** where
  operating-system APIs alone cannot expose the required hardware data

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

## Choosing a package

Reference `BlackSharp.Hardware` to use the monitoring facade with all providers.
Applications that require only selected hardware categories can reference the
corresponding packages in the [Projects](#projects) table instead.

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows x64 | ✅ | Windows APIs and the HAWK hardware backend |
| Linux x64 | ✅ | sysfs, procfs, hwmon, I2C and native hardware access |
| Other | ❌ | Complete hardware monitoring is not currently implemented |

Available sensors and controls depend on the installed hardware, device
drivers, kernel interfaces and current operating-system permissions. Low-level
access and control operations may require elevated permissions. See the
[BlackSharp.Driver documentation](https://github.com/Blacktempel/BlackSharp.Driver#platform-support)
for native-backend, driver, DKMS and low-level permission details.

## Quick start

Select the required providers and open the configured monitor:

```csharp
using System;
using BlackSharp.Hardware;

using var monitor = HardwareMonitor.Create()
    .WithBattery()
    .WithCPU()
    .WithDisplay()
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

Additional providers, rediscovery intervals, sensor lifecycle behavior and
driver options can be configured through `HardwareMonitorBuilder` before
calling `Open()`. Dispose the monitor when hardware access is no longer needed.

## Built with BlackSharp.Hardware

### [MOSAIC _(BlackSharp.HardwareMonitor)_](https://github.com/Blacktempel/BlackSharp.HardwareMonitor)

MOSAIC is a cross-platform desktop application for live sensor monitoring,
hardware discovery, diagnostics and supported controls. Its client and service
can run locally or remotely across operating-system boundaries, allowing Linux
systems to be monitored from Windows and Windows systems from Linux through the
same interface.

## Projects

| Project | NuGet package | Downloads | Purpose |
| --- | --- | --- | --- |
| [`BlackSharp.Hardware`](BlackSharp.Hardware/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware/) | Aggregate monitoring facade and provider orchestration |
| [`BlackSharp.Hardware.ACPI`](BlackSharp.Hardware.ACPI/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.ACPI?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.ACPI/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.ACPI?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.ACPI/) | ACPI thermal-zone discovery and temperature telemetry |
| [`BlackSharp.Hardware.Abstractions`](BlackSharp.Hardware.Abstractions/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Abstractions?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Abstractions/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Abstractions?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Abstractions/) | Shared hardware, sensor, control and lifecycle contracts |
| [`BlackSharp.Hardware.AuxiliaryControllers`](BlackSharp.Hardware.AuxiliaryControllers/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.AuxiliaryControllers?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.AuxiliaryControllers/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.AuxiliaryControllers?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.AuxiliaryControllers/) | Auxiliary mainboard controller discovery and telemetry |
| [`BlackSharp.Hardware.Battery`](BlackSharp.Hardware.Battery/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Battery?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Battery/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Battery?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Battery/) | Battery metadata, health and live readings |
| [`BlackSharp.Hardware.Chipset`](BlackSharp.Hardware.Chipset/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Chipset?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Chipset/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Chipset?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Chipset/) | Chipset and controller metadata |
| [`BlackSharp.Hardware.Cooler`](BlackSharp.Hardware.Cooler/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Cooler?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Cooler/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Cooler?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Cooler/) | Liquid cooler and fan-controller telemetry and controls |
| [`BlackSharp.Hardware.CPU`](BlackSharp.Hardware.CPU/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.CPU?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.CPU/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.CPU?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.CPU/) | Processor topology, information and telemetry |
| [`BlackSharp.Hardware.Display`](BlackSharp.Hardware.Display/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Display?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Display/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Display?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Display/) | Display discovery, EDID, modes and topology |
| [`BlackSharp.Hardware.EmbeddedController`](BlackSharp.Hardware.EmbeddedController/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.EmbeddedController?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.EmbeddedController/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.EmbeddedController?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.EmbeddedController/) | Embedded-controller sensors and fan controls |
| [`BlackSharp.Hardware.GPU`](BlackSharp.Hardware.GPU/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.GPU?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.GPU/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.GPU?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.GPU/) | AMD, Intel and NVIDIA graphics telemetry |
| [`BlackSharp.Hardware.Localization`](BlackSharp.Hardware.Localization/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Localization?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Localization/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Localization?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Localization/) | Runtime translations for hardware and sensor names |
| [`BlackSharp.Hardware.Memory`](BlackSharp.Hardware.Memory/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Memory?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Memory/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Memory?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Memory/) | System memory, SPD, profiles and DDR telemetry |
| [`BlackSharp.Hardware.Network`](BlackSharp.Hardware.Network/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Network?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Network/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Network?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Network/) | Network configuration, link state and transfer telemetry |
| [`BlackSharp.Hardware.PowerMonitor`](BlackSharp.Hardware.PowerMonitor/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.PowerMonitor?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.PowerMonitor/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.PowerMonitor?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.PowerMonitor/) | External power-monitor telemetry and controls |
| [`BlackSharp.Hardware.PSU`](BlackSharp.Hardware.PSU/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.PSU?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.PSU/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.PSU?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.PSU/) | Digital power-supply telemetry and controls |
| [`BlackSharp.Hardware.SMBIOS`](BlackSharp.Hardware.SMBIOS/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.SMBIOS?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.SMBIOS/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.SMBIOS?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.SMBIOS/) | SMBIOS firmware table parsing and reporting |
| [`BlackSharp.Hardware.Storage`](BlackSharp.Hardware.Storage/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.Storage?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Storage/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.Storage?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.Storage/) | Storage identity, health, S.M.A.R.T. and telemetry |
| [`BlackSharp.Hardware.SuperIO`](BlackSharp.Hardware.SuperIO/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.SuperIO?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.SuperIO/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.SuperIO?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.SuperIO/) | Super I/O + SMBus monitoring chips, sensors and controls |
| [`BlackSharp.Hardware.UPS`](BlackSharp.Hardware.UPS/) | [![NuGet](https://img.shields.io/nuget/v/BlackSharp.Hardware.UPS?label=NuGet&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.UPS/) | [![Downloads](https://img.shields.io/nuget/dt/BlackSharp.Hardware.UPS?label=Downloads&logo=nuget&logoColor=white)](https://www.nuget.org/packages/BlackSharp.Hardware.UPS/) | UPS discovery and read-only NUT telemetry |

## Diagnostics, tools and tests

| Project | Purpose |
| --- | --- |
| [`ConsoleLogCollector`](ConsoleLogCollector/) | Full hardware discovery and diagnostic report generation |
| [`BlackSharp.Tools.JEDECManufacturerGenerator`](Tools/BlackSharp.Tools.JEDECManufacturerGenerator/) | JEDEC manufacturer data generation |
| [`UnitTests`](UnitTests/) | Unit tests for the hardware assemblies |

## Versioning

All hardware assemblies and all published NuGet packages use
[`HARDWARE.VERSION`](Versions/HARDWARE.VERSION) as their single authoritative
version. The release workflows validate this file before creating the matching
`<version>` Git tag and publishing the complete package set. Preparing a new
release therefore requires changing only this file.

Applications should use provider packages from the same BlackSharp.Hardware
release. Compatibility with older versions is not guaranteed.

## Build

Open `BlackSharp.Hardware.Local.slnx` to debug against the sibling
`BlackSharp.Driver` checkout, or `BlackSharp.Hardware.NuGet.slnx` to use its
NuGet package. Direct project builds prefer the sibling driver project when it
exists and otherwise use the NuGet package.

## Unit Tests

**Unit tests must never access real hardware.** This includes reading sensor
values, writing device settings, enumerating physical devices and issuing calls
to real hardware drivers. Hardware-facing dependencies must be replaced with
mocks, fakes or scripted transports that supply deterministic test data.
Read-only access to real hardware is also prohibited.

Each test must be independent of other tests. Tests must remain reliable during
parallel execution.

The unit tests are executed on Windows and Linux.

## Troubleshooting and support

Missing sensors or controls do not necessarily indicate that the complete
monitor failed. Each provider depends on compatible hardware, firmware,
operating-system APIs, kernel or vendor drivers, permissions and the interfaces
exposed by the current platform.

Use [`ConsoleLogCollector`](ConsoleLogCollector/) to collect full discovery and
diagnostic output. When opening a
[GitHub issue](https://github.com/Blacktempel/BlackSharp.Hardware/issues),
include the BlackSharp.Hardware package versions, operating system and kernel
version, architecture, .NET version, relevant hardware, enabled providers and
the complete exception or diagnostic report. Feel free to remove secrets,
serial numbers, if your hardware can still be identified unambiguously without
it, and other sensitive information before posting.

For failures involving HAWK, Linux DKMS modules or direct low-level access,
also consult the
[BlackSharp.Driver troubleshooting guide](https://github.com/Blacktempel/BlackSharp.Driver).

## Contributing

Everyone is welcome and encouraged to contribute. Bug reports, documentation
improvements, tests, bug fixes and support for additional hardware or platform
capabilities are all valuable. Keep changes focused and follow the existing
architecture, naming conventions, formatting and code style. Where applicable,
include or update tests and documentation. Describe the affected operating
systems, hardware and validation performed in the pull request.

### WMI (Windows Management Instrumentation)

Due to its poor performance, WMI is generally not permitted.

Please investigate whether your proposed WMI-based approach can be replaced
with a suitable alternative. If no alternative is available, reverse
engineering may be necessary to implement the required functionality,
which could involve additional effort.

### AI-assisted contributions

Transparency about the use of artificial intelligence is required. Changes
created entirely by AI must be clearly marked as **AI-generated** in the pull
request description. Changes to which an AI tool contributed must likewise be
marked as **AI-assisted**, even when they were subsequently reviewed or edited
by the contributor. The disclosure should identify the affected parts of the
change. Contributors remain responsible for understanding, reviewing and
testing their submissions, as well as for their correctness, security and
license compliance.

_AI tools have supported the development of this project. This includes visual
assets, documentation and unit testing._

## Support the project

Developing and maintaining broad hardware support requires a substantial
ongoing investment in engineering time, test systems, hardware, infrastructure
and validation across Windows and Linux. The wider BlackSharp stack also
depends on the costly EV code-signing certificate required for trusted Windows
driver releases.

BlackSharp.Hardware remains free and open source, and donations are entirely
voluntary. If the library saves you time or forms part of your own software,
please consider supporting continued development through one of these channels:

[![GitHub Sponsors](https://img.shields.io/badge/GitHub%20Sponsors-Sponsor-EA4AAA?logo=githubsponsors&logoColor=white)](https://github.com/sponsors/Blacktempel)
[![PayPal](https://img.shields.io/badge/PayPal-Donate-003087?logo=paypal&logoColor=white)](https://paypal.me/Blacktempel)

Every contribution helps expand hardware coverage and keep the complete stack
maintained and tested across Windows and Linux.

## License

Licensed under the [Mozilla Public License 2.0](LICENSE).
