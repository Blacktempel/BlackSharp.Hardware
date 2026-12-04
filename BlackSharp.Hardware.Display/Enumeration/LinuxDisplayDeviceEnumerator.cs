// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.IO;
using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Monitoring;
using BlackSharp.Hardware.Display.Parsing;
using BlackSharp.Hardware.Display.Provider;

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Discovers Linux display device entries exposed by the system.
    /// </summary>
    internal sealed class LinuxDisplayDeviceEnumerator :
        IDisplayDeviceEnumerator,
        IDisplayTopologyEnumerator
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxDisplayDeviceEnumerator"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public LinuxDisplayDeviceEnumerator(DisplayHardwareProviderOptions options)
            : this(options, GetLinuxDrmPath(options))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="LinuxDisplayDeviceEnumerator"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="drmPath">The DRM path used by the operation.</param>
        internal LinuxDisplayDeviceEnumerator(DisplayHardwareProviderOptions options, string drmPath)
        {
            _options = options?.Clone() ?? new DisplayHardwareProviderOptions();
            _drmPath = drmPath ?? string.Empty;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly DisplayHardwareProviderOptions _options;

        /// <summary>
        /// Stores the DRM path state associated with this instance.
        /// </summary>
        private readonly string                         _drmPath;

        /// <summary>
        /// Retains optional VCP values so normal display refreshes do not repeatedly access the monitor bus.
        /// </summary>
        private readonly DisplayVCPQueryCache           _vcpQueryCache = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<DisplayDeviceInfo> GetDisplays()
        {
            // DRM represents each connector as a direct child directory. Enumerate connector-shaped
            // entries only and tolerate sysfs disappearing during hot-unplug.
            if (string.IsNullOrWhiteSpace(_drmPath)
             || !Directory.Exists(_drmPath))
            {
                return Array.Empty<DisplayDeviceInfo>();
            }

            var result = new List<DisplayDeviceInfo>();
            IEnumerable<string> connectorPaths;

            try
            {
                connectorPaths = Directory.EnumerateDirectories(_drmPath).ToArray();
            }
            catch
            {
                return result;
            }

            // Inspect DRM connectors in stable order and create display models for the eligible entries.
            foreach (var connectorPath in connectorPaths.OrderBy(path => path, StringComparer.Ordinal))
            {
                if (result.Count >= Math.Max(0, _options.MaximumDisplays)
                 || !IsConnectorDirectory(connectorPath))
                {
                    continue;
                }

                var isConnected = StringComparer.OrdinalIgnoreCase.Equals(
                    FileUtilities.ReadAllTextOrEmpty(Path.Combine(connectorPath, "status")),
                    "connected");

                if (!isConnected && !_options.IncludeDisconnectedDisplays)
                {
                    continue;
                }

                try
                {
                    result.Add(CreateDisplay(connectorPath, isConnected));
                }
                catch
                {
                    // A single malformed or disappearing DRM connector must not abort discovery.
                }
            }

            return result;
        }

        /// <inheritdoc/>
        public IReadOnlyList<string> GetDisplayTopologyKeys()
        {
            // Topology monitoring needs stable connector paths, not fully parsed EDID data. Reading
            // only directory identities keeps hot-plug checks inexpensive.
            if (string.IsNullOrWhiteSpace(_drmPath)
             || !Directory.Exists(_drmPath))
            {
                return Array.Empty<string>();
            }

            IEnumerable<string> connectorPaths;

            try
            {
                connectorPaths = Directory.EnumerateDirectories(_drmPath).ToArray();
            }
            catch
            {
                return Array.Empty<string>();
            }

            var result = new List<string>();

            // Collect stable connector identities for all eligible DRM outputs within the configured limit.
            foreach (var connectorPath in connectorPaths.OrderBy(path => path, StringComparer.Ordinal))
            {
                if (result.Count >= Math.Max(0, _options.MaximumDisplays)
                 || !IsConnectorDirectory(connectorPath))
                {
                    continue;
                }

                var isConnected = StringComparer.OrdinalIgnoreCase.Equals(
                    FileUtilities.ReadAllTextOrEmpty(Path.Combine(connectorPath, "status")),
                    "connected");

                if (!isConnected && !_options.IncludeDisconnectedDisplays)
                {
                    continue;
                }

                var connectorID = FileUtilities.ReadAllTextOrEmpty(Path.Combine(connectorPath, "connector_id"));

                result.Add(
                    HardwareIDUtilities.CombineSegments(
                        "LinuxDRM",
                        string.IsNullOrWhiteSpace(connectorID)
                            ? Path.GetFileName(connectorPath)
                            : connectorID));
            }

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves Linux DRM path.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The requested Linux DRM path.</returns>
        private static string GetLinuxDrmPath(DisplayHardwareProviderOptions options)
        {
            return options?.LinuxDrmPath ?? "/sys/class/drm";
        }

        /// <summary>
        /// Creates display.
        /// </summary>
        /// <param name="connectorPath">The connector path used by the operation.</param>
        /// <param name="isConnected">The is connected used by the operation.</param>
        /// <returns>A new display instance.</returns>
        private DisplayDeviceInfo CreateDisplay(string connectorPath, bool isConnected)
        {
            // Combine DRM connector state, modes, and EDID into one record. Connector identity remains
            // stable even when EDID is absent while a display is disconnected.
            var connectorName = Path.GetFileName(connectorPath);

            var display = new DisplayDeviceInfo
            {
                ID                   = HardwareIDUtilities.CombineSegments("LinuxDRM", connectorName),
                Name                 = string.Empty,
                DevicePath           = connectorPath,
                ConnectorName        = connectorName,
                ConnectionType       = ParseConnectionType(connectorName),
                IsInternal           = IsInternalConnection(connectorName),
                IsActive             = isConnected
                                    && StringComparer.OrdinalIgnoreCase.Equals(
                                    FileUtilities.ReadAllTextOrEmpty(Path.Combine(connectorPath, "enabled")),
                                    "enabled"),
                OperatingSystemModes = ReadModes(Path.Combine(connectorPath, "modes")),
            };

            var connectorID = FileUtilities.ReadAllTextOrEmpty(Path.Combine(connectorPath, "connector_id"));

            if (!string.IsNullOrWhiteSpace(connectorID))
            {
                display.ID = HardwareIDUtilities.CombineSegments("LinuxDRM", connectorID);
            }

            var edidBytes = ReadBytes(Path.Combine(connectorPath, "edid"));

            if (EdidParser.TryParse(edidBytes, out var edid))
            {
                display.ApplyEDID(edid);
            }

            if (string.IsNullOrWhiteSpace(display.Name))
            {
                display.Name = connectorName;
            }

            if (_options.EnableVCPQueries && display.IsActive && !display.IsInternal)
            {
                if (!_vcpQueryCache.TryApply(display))
                {
                    LinuxDdcCiVcpReader.Read(
                        connectorPath,
                        out var brightness,
                        out var brightnessMaximum,
                        out var powerMode);

                    display.VCPBrightness        = brightness;
                    display.VCPBrightnessMaximum = brightnessMaximum;
                    display.VCPPowerMode         = powerMode;

                    _vcpQueryCache.Store(display);
                }
            }
            else
            {
                _vcpQueryCache.Remove(display.ID);
            }

            return display;
        }

        /// <summary>
        /// Determines whether connector directory.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsConnectorDirectory(string path)
        {
            var name = Path.GetFileName(path);

            return name.Contains("-") && File.Exists(Path.Combine(path, "status"));
        }

        /// <summary>
        /// Determines whether internal connection.
        /// </summary>
        /// <param name="connectorName">The connector name used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsInternalConnection(string connectorName)
        {
            return connectorName.IndexOf("eDP" , StringComparison.OrdinalIgnoreCase) >= 0
                || connectorName.IndexOf("LVDS", StringComparison.OrdinalIgnoreCase) >= 0
                || connectorName.IndexOf("DSI" , StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Parses connection type.
        /// </summary>
        /// <param name="connectorName">The connector name used by the operation.</param>
        /// <returns>The parsed connection type value.</returns>
        private static DisplayConnectionType ParseConnectionType(string connectorName)
        {
            // Test embedded DisplayPort before the broader DisplayPort token, then map the remaining
            // DRM connector prefixes from most specific to least specific.
            if (connectorName.IndexOf("eDP", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DisplayConnectionType.EmbeddedDisplayPort;
            }

            if (connectorName.IndexOf("DisplayPort", StringComparison.OrdinalIgnoreCase) >= 0
             || connectorName.IndexOf("DP-"        , StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DisplayConnectionType.DisplayPort;
            }

            if (connectorName.IndexOf("HDMI", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DisplayConnectionType.HDMI;
            }

            if (connectorName.IndexOf("DVI", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DisplayConnectionType.DVI;
            }

            if (connectorName.IndexOf("VGA", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DisplayConnectionType.VGA;
            }

            if (connectorName.IndexOf("LVDS", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DisplayConnectionType.LVDS;
            }

            if (connectorName.IndexOf("Virtual", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DisplayConnectionType.Virtual;
            }

            if (connectorName.IndexOf("USB", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return DisplayConnectionType.USB;
            }

            return DisplayConnectionType.Unknown;
        }

        /// <summary>
        /// Reads bytes from the underlying device or platform.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The bytes entries read from the underlying device or platform.</returns>
        private static byte[] ReadBytes(string path)
        {
            try
            {
                return File.Exists(path) ? File.ReadAllBytes(path) : Array.Empty<byte>();
            }
            catch
            {
                return Array.Empty<byte>();
            }
        }

        /// <summary>
        /// Reads modes from the underlying device or platform.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The modes entries read from the underlying device or platform.</returns>
        private static IReadOnlyList<DisplayMode> ReadModes(string path)
        {
            // DRM exposes one textual resolution per line. Ignore malformed entries so a single
            // driver-specific mode cannot hide the connector's remaining valid modes.
            string[] lines;
            try
            {
                lines = File.Exists(path) ? File.ReadAllLines(path) : Array.Empty<string>();
            }
            catch
            {
                return Array.Empty<DisplayMode>();
            }

            var modes = new List<DisplayMode>();

            // Parse and deduplicate the width-by-height modes advertised by the DRM connector.
            foreach (var line in lines)
            {
                var dimensions = line.Trim().Split('x');

                if (dimensions.Length == 2
                 && int.TryParse(dimensions[0], out var width)
                 && int.TryParse(dimensions[1], out var height)
                 && width > 0
                 && height > 0
                 && !modes.Any(mode => mode.Width == width && mode.Height == height))
                {
                    modes.Add(new DisplayMode(width, height, null, false, null, DisplayModeSource.OperatingSystem));
                }
            }

            return modes;
        }

        #endregion
    }
}
