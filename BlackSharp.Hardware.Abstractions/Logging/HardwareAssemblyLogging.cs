// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Logging;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.Abstractions.Logging
{
    /// <summary>
    /// Owns one independent Core logger per hardware assembly.
    /// </summary>
    public static class HardwareAssemblyLogging
    {
        #region Fields

        /// <summary>
        /// Identifies assemblies that are part of the BlackSharp.Hardware namespace.
        /// </summary>
        private const string HardwareAssemblyNamePrefix = "BlackSharp.Hardware";

        /// <summary>
        /// Identifies assemblies that own a dedicated hardware category.
        /// </summary>
        private const string HardwareAssemblyPrefixQualified = $"{HardwareAssemblyNamePrefix}.";

        /// <summary>
        /// Names the subdirectory for hardware assembly diagnostics.
        /// </summary>
        public const string LogDirectoryName = "Hardware";

        /// <summary>
        /// The hardware-monitor facade log file.
        /// </summary>
        public const string Hardware             = "hardware.log";

        /// <summary>
        /// The ACPI log file.
        /// </summary>
        public const string ACPI                 = "hardware-acpi.log";

        /// <summary>
        /// The auxiliary-controller log file.
        /// </summary>
        public const string AuxiliaryControllers = "hardware-auxiliary-controllers.log";

        /// <summary>
        /// The battery log file.
        /// </summary>
        public const string Battery              = "hardware-battery.log";

        /// <summary>
        /// The chipset log file.
        /// </summary>
        public const string Chipset              = "hardware-chipset.log";

        /// <summary>
        /// The cooler log file.
        /// </summary>
        public const string Cooler               = "hardware-cooler.log";

        /// <summary>
        /// The CPU log file.
        /// </summary>
        public const string CPU                  = "hardware-cpu.log";

        /// <summary>
        /// The display log file.
        /// </summary>
        public const string Display              = "hardware-display.log";

        /// <summary>
        /// The embedded-controller log file.
        /// </summary>
        public const string EmbeddedController   = "hardware-embedded-controller.log";

        /// <summary>
        /// The GPU log file.
        /// </summary>
        public const string GPU                  = "hardware-gpu.log";

        /// <summary>
        /// The memory log file.
        /// </summary>
        public const string Memory               = "hardware-memory.log";

        /// <summary>
        /// The network log file.
        /// </summary>
        public const string Network              = "hardware-network.log";

        /// <summary>
        /// The power-monitor log file.
        /// </summary>
        public const string PowerMonitor         = "hardware-power-monitor.log";

        /// <summary>
        /// The PSU log file.
        /// </summary>
        public const string PSU                  = "hardware-psu.log";

        /// <summary>
        /// The SMBIOS log file.
        /// </summary>
        public const string SMBIOS               = "hardware-smbios.log";

        /// <summary>
        /// The storage log file.
        /// </summary>
        public const string Storage              = "hardware-storage.log";

        /// <summary>
        /// The SuperIO log file.
        /// </summary>
        public const string SuperIO              = "hardware-superio.log";

        /// <summary>
        /// The UPS log file.
        /// </summary>
        public const string UPS                  = "hardware-ups.log";

        /// <summary>
        /// Protects logger configuration and replacement.
        /// </summary>
        private static readonly object s_syncRoot = new();

        /// <summary>
        /// Stores the Core loggers keyed by assembly name.
        /// </summary>
        private static readonly Dictionary<string, Logger> s_loggers = new(StringComparer.Ordinal);

        /// <summary>
        /// Stores explicit destinations supplied by provider options.
        /// </summary>
        private static readonly Dictionary<string, string> s_filePaths = new(StringComparer.Ordinal);

        /// <summary>
        /// Stores the default destination directory.
        /// </summary>
        private static string s_logDirectory = GetDefaultLogDirectory();

        /// <summary>
        /// Stores the severity used by newly created loggers.
        /// </summary>
        private static LogLevel s_logLevel = LogLevel.Error;

        #endregion

        #region Public

        /// <summary>
        /// Gets the logger owned by an assembly, creating its file-backed default if necessary.
        /// </summary>
        /// <param name="assemblyName">The owning assembly name.</param>
        /// <returns>The assembly's logger.</returns>
        public static Logger GetLogger(string assemblyName)
        {
            if (string.IsNullOrWhiteSpace(assemblyName))
            {
                throw new ArgumentException("An assembly name is required.", nameof(assemblyName));
            }

            lock (s_syncRoot)
            {
                if (!s_loggers.TryGetValue(assemblyName, out var logger))
                {
                    logger = CreateLogger(assemblyName, s_logLevel);

                    s_loggers.Add(assemblyName, logger);
                }

                return logger;
            }
        }

        /// <summary>
        /// Sets the default log directory.
        /// </summary>
        /// <param name="directory">The directory for assembly-specific files.</param>
        public static void ConfigureLogDirectory(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory))
            {
                throw new ArgumentException("A log directory is required.", nameof(directory));
            }

            lock (s_syncRoot)
            {
                s_logDirectory = Path.GetFullPath(directory);

                // Update any existing loggers that are still using the default directory.
                foreach (var assemblyName in s_loggers.Keys.ToArray())
                {
                    if (!s_filePaths.ContainsKey(assemblyName))
                    {
                        var logger      = s_loggers[assemblyName];
                        var destination = GetFilePath(assemblyName);

                        if (!FilePathsEqual(logger.FilePath, destination))
                        {
                            s_loggers[assemblyName] = new Logger(destination, logger.LogLevel);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Sets an assembly's file destination; <see langword="null"/> restores the current default directory.
        /// </summary>
        /// <param name="assemblyName">The owning assembly name.</param>
        /// <param name="filePath">The explicit file path, or <see langword="null"/> for the default.</param>
        public static void ConfigureFilePath(string assemblyName, string filePath)
        {
            if (string.IsNullOrWhiteSpace(assemblyName))
            {
                throw new ArgumentException("An assembly name is required.", nameof(assemblyName));
            }

            if (filePath != null && string.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("A log file path must not be empty.", nameof(filePath));
            }

            lock (s_syncRoot)
            {
                if (filePath == null)
                {
                    s_filePaths.Remove(assemblyName);
                }
                else
                {
                    s_filePaths[assemblyName] = Path.GetFullPath(filePath);
                }

                // Update any existing logger for this assembly.
                if (s_loggers.TryGetValue(assemblyName, out var logger))
                {
                    var destination = GetFilePath(assemblyName);

                    if (!FilePathsEqual(logger.FilePath, destination))
                    {
                        s_loggers[assemblyName] = new Logger(destination, logger.LogLevel);
                    }
                }
            }
        }

        /// <summary>
        /// Changes the severity of all existing assembly loggers and those created later.
        /// </summary>
        /// <param name="level">The minimum severity.</param>
        public static void SetLogLevel(LogLevel level)
        {
            if (!Enum.IsDefined(typeof(LogLevel), level))
            {
                throw new ArgumentOutOfRangeException(nameof(level));
            }

            lock (s_syncRoot)
            {
                s_logLevel = level;

                foreach (var logger in s_loggers.Values)
                {
                    logger.LogLevel = level;
                }
            }
        }

        /// <summary>
        /// Gets the stable diagnostic file name for a known hardware assembly.
        /// </summary>
        /// <param name="assemblyName">The owning assembly name.</param>
        /// <returns>The final file-name component of the path.</returns>
        public static string GetFileName(string assemblyName)
        {
            if (assemblyName == HardwareAssemblyNamePrefix)
            {
                return Hardware;
            }

            if (assemblyName != null && assemblyName.StartsWith(HardwareAssemblyPrefixQualified, StringComparison.Ordinal))
            {
                var category = assemblyName.Substring(HardwareAssemblyPrefixQualified.Length);

                switch (category)
                {
                    case nameof(ACPI                ): return ACPI;
                    case nameof(AuxiliaryControllers): return AuxiliaryControllers;
                    case nameof(Battery             ): return Battery;
                    case nameof(Chipset             ): return Chipset;
                    case nameof(Cooler              ): return Cooler;
                    case nameof(CPU                 ): return CPU;
                    case nameof(Display             ): return Display;
                    case nameof(EmbeddedController  ): return EmbeddedController;
                    case nameof(GPU                 ): return GPU;
                    case nameof(Memory              ): return Memory;
                    case nameof(Network             ): return Network;
                    case nameof(PowerMonitor        ): return PowerMonitor;
                    case nameof(PSU                 ): return PSU;
                    case nameof(SMBIOS              ): return SMBIOS;
                    case nameof(Storage             ): return Storage;
                    case nameof(SuperIO             ): return SuperIO;
                    case nameof(UPS                 ): return UPS;
                }
            }

            // Custom providers retain their own diagnostic file without allowing assembly names to become paths.
            var safeName = new string((assemblyName ?? string.Empty).ToLowerInvariant()
                .Where(character => char.IsLetterOrDigit(character) || character is '.' or '-' or '_').ToArray());

            return (safeName.Length == 0 ? "hardware-custom" : safeName) + ".log";
        }

        #endregion

        #region Private

        /// <summary>
        /// Compares destination paths using the current platform's case rules.
        /// </summary>
        /// <param name="first">The first absolute path.</param>
        /// <param name="second">The second absolute path.</param>
        /// <returns>Whether both paths identify the same destination.</returns>
        private static bool FilePathsEqual(string first, string second)
        {
            var comparison = PlatformOperatingSystem.IsWindows()
                ? StringComparison.OrdinalIgnoreCase
                : StringComparison.Ordinal;

            return string.Equals(first, second, comparison);
        }

        /// <summary>
        /// Creates a file-backed Core logger using the current path configuration.
        /// </summary>
        /// <param name="assemblyName">The owning assembly name.</param>
        /// <param name="level">The minimum severity.</param>
        /// <returns>The new Core logger.</returns>
        private static Logger CreateLogger(string assemblyName, LogLevel level)
        {
            return new Logger(GetFilePath(assemblyName), level);
        }

        /// <summary>
        /// Resolves the configured or default destination for an assembly.
        /// </summary>
        /// <param name="assemblyName">The owning assembly name.</param>
        /// <returns>The full diagnostic file path.</returns>
        private static string GetFilePath(string assemblyName)
        {
            return s_filePaths.TryGetValue(assemblyName, out var filePath)
                ? filePath
                : Path.Combine(s_logDirectory, GetFileName(assemblyName));
        }

        /// <summary>
        /// Finds the standalone log directory when no monitoring service is present.
        /// </summary>
        /// <returns>The directory for standalone assembly logs.</returns>
        private static string GetDefaultLogDirectory()
        {
            var applicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            if (string.IsNullOrWhiteSpace(applicationData))
            {
                applicationData = AppContext.BaseDirectory;
            }

            return Path.Combine(applicationData, "BlackSharp", "Logs", LogDirectoryName);
        }

        #endregion
    }
}
