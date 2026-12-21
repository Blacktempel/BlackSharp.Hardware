# ReportCollector

`ReportCollector` is a standalone desktop application that uses
BlackSharp.Hardware to collect diagnostic reports for selected hardware categories.

## Features

- Complete provider composition
- Hardware discovery and sensor refresh for the selected categories
- SMBIOS reporting
- Hidden mainboard sensors
- Physical and virtual network interfaces
- Separate options to include the computer name and user name, both off by default

## Supported .NET versions

| .NET version | Support |
| --- | --- |
| .NET 10 | ✅ |

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows x64 | ✅ | Windows hardware providers and HAWK access |
| Linux x64 | ✅ | Linux hardware providers and system interfaces; requires an X11 or XWayland desktop session |
| Other | ✅ | The application runs, but hardware is limited to implemented providers |

Windows prompts for administrator approval. On Linux, some hardware providers
require access to kernel interfaces or modules.
