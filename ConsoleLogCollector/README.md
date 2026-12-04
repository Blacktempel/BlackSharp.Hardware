# ConsoleLogCollector

`ConsoleLogCollector` is a diagnostic console application that exercises the full
BlackSharp.Hardware discovery and reporting path.

## Features

- Complete provider composition
- Hardware discovery
- Sensor refresh
- SMBIOS reporting
- Hidden mainboard sensors
- Physical and virtual network interfaces
- UTF-8 diagnostic report output
- Error-report preservation

## Supported .NET versions

| .NET version | Support |
| --- | --- |
| .NET 10 | ✅ |

## Supported platforms

| Operating system | Support | Implementation |
| --- | --- | --- |
| Windows | ✅ | Windows hardware providers and HAWK access |
| Linux | ✅ | Linux hardware providers and system interfaces |
| Other | ✅ | The application runs, but hardware is limited to implemented providers |

Low-level providers require the same permissions as `BlackSharp.Driver` and the
individual hardware assemblies.

## Usage

Run the project directly:

```shell
dotnet run --project ConsoleLogCollector.csproj --configuration Release
```

The application writes `HardwareReport.txt` beside the executable and waits for
Enter before exiting. If discovery fails, the same file contains the exception
details when it can be written.
