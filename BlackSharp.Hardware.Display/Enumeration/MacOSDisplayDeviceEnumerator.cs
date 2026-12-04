// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.Display.Enums;
using BlackSharp.Hardware.Display.Models;
using BlackSharp.Hardware.Display.Parsing;
using BlackSharp.Hardware.Display.Provider;
using BlackSharp.Hardware.Localization;
using System.Globalization;

namespace BlackSharp.Hardware.Display.Enumeration
{
    /// <summary>
    /// Discovers mac OS display device entries exposed by the system.
    /// </summary>
    internal sealed class MacOSDisplayDeviceEnumerator :
        IDisplayDeviceEnumerator,
        IDisplayTopologyEnumerator
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MacOSDisplayDeviceEnumerator"/> class.
        /// </summary>
        /// <param name="options">The options that control the operation.</param>
        public MacOSDisplayDeviceEnumerator(DisplayHardwareProviderOptions options)
            : this(options, new MacOSDisplayApi())
        {
        }

        /// <summary>
        /// Initializes a macOS display enumerator with a selectable native API implementation.
        /// </summary>
        internal MacOSDisplayDeviceEnumerator(DisplayHardwareProviderOptions options, IMacOSDisplayApi api)
        {
            _options = options?.Clone() ?? new DisplayHardwareProviderOptions();
            _api = api ?? throw new ArgumentNullException(nameof(api));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the options state associated with this instance.
        /// </summary>
        private readonly DisplayHardwareProviderOptions _options;

        /// <summary>
        /// Stores the CoreGraphics and CoreFoundation access used by this instance.
        /// </summary>
        private readonly IMacOSDisplayApi _api;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IReadOnlyList<DisplayDeviceInfo> GetDisplays()
        {
            var maximumDisplays = (uint)Math.Max(0, _options.MaximumDisplays);

            if (maximumDisplays == 0)
            {
                return Array.Empty<DisplayDeviceInfo>();
            }

            var displayIDs = new uint[maximumDisplays];

            if (_api.GetActiveDisplayList(maximumDisplays, displayIDs, out var displayCount) != 0)
            {
                return Array.Empty<DisplayDeviceInfo>();
            }

            var result = new List<DisplayDeviceInfo>();

            for (int index = 0; index < Math.Min(displayIDs.Length, (int)displayCount); ++index)
            {
                try
                {
                    result.Add(CreateDisplay(displayIDs[index]));
                }
                catch
                {
                    // CoreGraphics can invalidate display identifiers during a topology change.
                }
            }

            return result;
        }

        /// <inheritdoc/>
        public IReadOnlyList<string> GetDisplayTopologyKeys()
        {
            var maximumDisplays = (uint)Math.Max(0, _options.MaximumDisplays);

            if (maximumDisplays == 0)
            {
                return Array.Empty<string>();
            }

            var displayIDs = new uint[maximumDisplays];

            if (_api.GetActiveDisplayList(maximumDisplays, displayIDs, out var displayCount) != 0)
            {
                return Array.Empty<string>();
            }

            return displayIDs
                .Take(Math.Min(displayIDs.Length, (int)displayCount))
                .Select(displayID => HardwareIDUtilities.CombineSegments("CoreGraphics", displayID.ToString(CultureInfo.InvariantCulture)))
                .ToArray();
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes nullable rates equal for the mac OS display device component.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool NullableRatesEqual(double? left, double? right)
        {
            return left.HasValue && right.HasValue
                 ? Math.Abs(left.Value - right.Value) < 0.01
                 : left.HasValue == right.HasValue;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates display.
        /// </summary>
        /// <param name="displayID">The display identifier.</param>
        /// <returns>A new display instance.</returns>
        private DisplayDeviceInfo CreateDisplay(uint displayID)
        {
            // CoreGraphics supplies numeric identity, physical size, and built-in state directly;
            // normalize those values into the same cross-platform display record used elsewhere.
            var vendor         = _api.GetDisplayVendorNumber(displayID);
            var model          = _api.GetDisplayModelNumber(displayID);
            var serial         = _api.GetDisplaySerialNumber(displayID);
            var manufacturerID = vendor <= ushort.MaxValue
                ? DisplayManufacturerResolver.DecodePNPID((ushort)vendor)
                : string.Empty;
            var  size       = _api.GetDisplayScreenSize(displayID);
            bool isInternal = _api.IsDisplayBuiltIn(displayID);

            return new DisplayDeviceInfo
            {
                ID                               = HardwareIDUtilities.CombineSegments("CoreGraphics", displayID.ToString(CultureInfo.InvariantCulture)),
                Name                             = SensorNameTranslation.GetText(SensorNameKey.Display) + " 0x" + model.ToString("X4"),
                ManufacturerID                   = manufacturerID,
                ManufacturerName                 = DisplayManufacturerResolver.Resolve(manufacturerID),
                ProductCode                      = model <= ushort.MaxValue ? (ushort?)model : null,
                SerialNumber                     = serial == 0 ? string.Empty : serial.ToString(),
                MaximumHorizontalSizeMillimeters = size.Width > 0 ? (int?)Math.Round(size.Width) : null,
                MaximumVerticalSizeMillimeters   = size.Height > 0 ? (int?)Math.Round(size.Height) : null,
                OperatingSystemModes             = GetModes(displayID),
                CurrentMode                      = GetCurrentMode(displayID),
                ConnectionType                   = isInternal ? DisplayConnectionType.Internal : DisplayConnectionType.Unknown,
                IsInternal                       = isInternal,
                IsPrimary                        = _api.IsDisplayMain(displayID),
                IsActive                         = true,
            };
        }

        /// <summary>
        /// Retrieves current mode.
        /// </summary>
        /// <param name="displayID">The display identifier.</param>
        /// <returns>The requested current mode.</returns>
        private DisplayMode GetCurrentMode(uint displayID)
        {
            var mode = _api.CopyDisplayMode(displayID);

            if (mode == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                return CreateMode(mode, DisplayModeSource.CurrentConfiguration);
            }
            finally
            {
                _api.Release(mode);
            }
        }

        /// <summary>
        /// Retrieves modes.
        /// </summary>
        /// <param name="displayID">The display identifier.</param>
        /// <returns>The requested modes entries.</returns>
        private IReadOnlyList<DisplayMode> GetModes(uint displayID)
        {
            var modesArray = _api.CopyAllDisplayModes(displayID);

            if (modesArray == IntPtr.Zero)
            {
                return Array.Empty<DisplayMode>();
            }

            try
            {
                var count  = _api.GetArrayCount(modesArray);
                var result = new List<DisplayMode>();

                // CoreGraphics may return duplicates that differ only in private pixel-format metadata.
                for (long index = 0; index < count; ++index)
                {
                    var modePointer = _api.GetArrayValue(modesArray, index);

                    var mode = CreateMode(modePointer, DisplayModeSource.OperatingSystem);

                    if (mode != null && !result.Any(current =>
                            current.Width == mode.Width
                         && current.Height == mode.Height
                         && NullableRatesEqual(current.RefreshRateHz, mode.RefreshRateHz)))
                    {
                        result.Add(mode);
                    }
                }

                return result;
            }
            finally
            {
                // Copy APIs transfer ownership of the Core Foundation array to the caller.
                _api.Release(modesArray);
            }
        }

        /// <summary>
        /// Creates mode.
        /// </summary>
        /// <param name="mode">The mode used by the operation.</param>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <returns>A new mode instance.</returns>
        private DisplayMode CreateMode(IntPtr mode, DisplayModeSource source)
        {
            if (mode == IntPtr.Zero)
            {
                return null;
            }

            var widthValue  = _api.GetDisplayModeWidth(mode);
            var heightValue = _api.GetDisplayModeHeight(mode);

            if (widthValue  <= 0 || widthValue  > int.MaxValue
             || heightValue <= 0 || heightValue > int.MaxValue)
            {
                return null;
            }

            var refreshRate = _api.GetDisplayModeRefreshRate(mode);

            return new DisplayMode(
                (int)widthValue,
                (int)heightValue,
                refreshRate > 0 ? (double?)refreshRate : null,
                false,
                null,
                source);
        }

        #endregion
    }
}
