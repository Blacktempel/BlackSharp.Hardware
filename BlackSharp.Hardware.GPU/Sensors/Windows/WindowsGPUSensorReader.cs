// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Converters;
using BlackSharp.Core.Converters.Enums;
using BlackSharp.Core.Numerics;
using BlackSharp.Hardware.GPU.Models;
using System.Globalization;
using System.Text.RegularExpressions;

namespace BlackSharp.Hardware.GPU.Sensors.Windows
{
    /// <summary>
    /// Reads GPU engine utilization and adapter memory usage from Windows performance counters.
    /// </summary>
    public sealed class WindowsGPUSensorReader : IGPUSensorReader, IDisposable
    {
        #region Constructor

        /// <summary>
        /// Initializes counter queries for a GPU selected by its physical index when that index identifies a single adapter.
        /// </summary>
        public WindowsGPUSensorReader()
            : this(null, true)
        {
        }

        /// <summary>
        /// Creates a performance-counter reader for an enumerated Windows display adapter.
        /// </summary>
        /// <param name="identity">The display device identity that supplies the resolved WDDM adapter.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="identity"/> is <see langword="null"/>.
        /// </exception>
        public WindowsGPUSensorReader(GPUDeviceIdentity identity)
            : this((identity ?? throw new ArgumentNullException(nameof(identity))).WindowsAdapter, false)
        {
        }

        /// <summary>
        /// Opens the Windows GPU engine and memory counter queries.
        /// </summary>
        /// <param name="adapter">The resolved adapter identity, when available.</param>
        /// <param name="inferAdapter">Whether to select an unresolved adapter from counters with a unique LUID for the requested physical index.</param>
        private WindowsGPUSensorReader(WindowsGPUAdapterIdentity? adapter, bool inferAdapter)
            : this(
                new WindowsGPUPerformanceCounterQuery(@"\GPU Engine(*)\Utilization Percentage" ),
                new WindowsGPUPerformanceCounterQuery(@"\GPU Adapter Memory(*)\Dedicated Usage"),
                new WindowsGPUPerformanceCounterQuery(@"\GPU Adapter Memory(*)\Shared Usage"   ),
                adapter,
                inferAdapter)
        {
        }

        /// <summary>
        /// Initializes a new instance with the supplied performance-counter queries.
        /// </summary>
        /// <param name="engineUtilization">The engine-utilization counter query.</param>
        /// <param name="dedicatedMemoryUsage">The dedicated-memory counter query.</param>
        /// <param name="sharedMemoryUsage">The shared-memory counter query.</param>
        /// <param name="adapter">The resolved adapter identity, when available.</param>
        /// <param name="inferAdapter">Whether to select an unresolved adapter from counters with a unique LUID for the requested physical index.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when any counter query is <see langword="null"/>.
        /// </exception>
        internal WindowsGPUSensorReader(
            IWindowsGPUPerformanceCounterQuery engineUtilization,
            IWindowsGPUPerformanceCounterQuery dedicatedMemoryUsage,
            IWindowsGPUPerformanceCounterQuery sharedMemoryUsage,
            WindowsGPUAdapterIdentity? adapter = null,
            bool inferAdapter = true)
        {
            _engineUtilization    = engineUtilization    ?? throw new ArgumentNullException(nameof(engineUtilization));
            _dedicatedMemoryUsage = dedicatedMemoryUsage ?? throw new ArgumentNullException(nameof(dedicatedMemoryUsage));
            _sharedMemoryUsage    = sharedMemoryUsage    ?? throw new ArgumentNullException(nameof(sharedMemoryUsage));
            _adapter              = adapter;
            _inferAdapter         = inferAdapter;
        }

        #endregion

        #region Fields

        /// <summary>
        /// Matches the LUID high and low words and their physical GPU index in PDH instance names.
        /// </summary>
        private static readonly Regex AdapterInstanceRegex = new(
            @"(?:^|_)luid_0x([0-9a-f]{1,8})_0x([0-9a-f]{1,8})_phys_([0-9]+)(?:_|$)",
            RegexOptions.Compiled | RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

        /// <summary>
        /// Stores the WDDM adapter identity supplied to the reader.
        /// </summary>
        private readonly WindowsGPUAdapterIdentity? _adapter;

        /// <summary>
        /// Controls selection of an adapter from counters when no WDDM identity was supplied.
        /// </summary>
        private readonly bool _inferAdapter;

        /// <summary>
        /// Stores the dedicated memory usage counter query.
        /// </summary>
        private readonly IWindowsGPUPerformanceCounterQuery _dedicatedMemoryUsage;

        /// <summary>
        /// Stores the engine utilization counter query.
        /// </summary>
        private readonly IWindowsGPUPerformanceCounterQuery _engineUtilization;

        /// <summary>
        /// Stores the shared memory usage counter query.
        /// </summary>
        private readonly IWindowsGPUPerformanceCounterQuery _sharedMemoryUsage;

        /// <summary>
        /// Indicates whether disposal has started.
        /// </summary>
        private bool                                       _disposed;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            // Mark the reader as disposed.
            _disposed = true;

            _engineUtilization.Dispose();
            _dedicatedMemoryUsage.Dispose();
            _sharedMemoryUsage.Dispose();
        }

        /// <summary>
        /// Reads engine load and memory counters for the selected WDDM adapter.
        /// </summary>
        /// <param name="physicalAdapterIndex">The physical GPU index used during adapter inference.</param>
        /// <returns>The adapter snapshot, or an empty snapshot if disposal has started or the adapter cannot be resolved.</returns>
        public GPULiveSensorSnapshot Read(int physicalAdapterIndex)
        {
            if (_disposed || (!_adapter.HasValue && !_inferAdapter))
            {
                return new GPULiveSensorSnapshot();
            }

            var snapshot = new GPULiveSensorSnapshot();

            // Read the engine and memory queries and resolve their adapter identity.
            var engine    = _engineUtilization   .ReadValues();
            var dedicated = _dedicatedMemoryUsage.ReadValues();
            var shared    = _sharedMemoryUsage   .ReadValues();
            var adapter   = _adapter ?? InferAdapter(physicalAdapterIndex, engine.Concat(dedicated).Concat(shared));

            if (!adapter.HasValue)
            {
                return snapshot;
            }

            ReadEngineUtilization(engine, adapter.Value, snapshot);

            snapshot.DedicatedMemoryUsedMB = ReadMemoryUsageMB(dedicated, adapter.Value);
            snapshot.SharedMemoryUsedMB    = ReadMemoryUsageMB(shared   , adapter.Value);

            return snapshot;
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds a counter value to an accumulated engine load.
        /// </summary>
        /// <param name="target">The accumulated load; a missing value starts at zero.</param>
        /// <param name="value">The load in percent to add.</param>
        private static void AddLoad(ref double? target, double value)
        {
            target = (target ?? 0) + value;
        }

        /// <summary>
        /// Clamps a load percentage to the range from 0 to 100.
        /// </summary>
        /// <param name="value">The load percentage.</param>
        /// <returns>The clamped percentage.</returns>
        private static double CapPercentage(double value)
        {
            return MathEx.Clamp(value, 0, 100);
        }

        /// <summary>
        /// Checks whether a counter belongs to the requested logical and physical adapter.
        /// </summary>
        /// <param name="instanceName">The PDH counter instance name.</param>
        /// <param name="adapter">The requested WDDM adapter.</param>
        /// <returns><see langword="true"/> when both parts of the adapter identity match.</returns>
        private static bool IsAdapterInstance(string instanceName, WindowsGPUAdapterIdentity adapter)
        {
            var parsed = ParseAdapter(instanceName);

            return parsed.HasValue
                && parsed.Value.Luid == adapter.Luid
                && parsed.Value.PhysicalIndex == adapter.PhysicalIndex;
        }

        /// <summary>
        /// Sums the selected adapter's memory counters and converts their byte total to megabytes.
        /// </summary>
        /// <param name="values">The memory counter instances and their readings in bytes.</param>
        /// <param name="adapter">The WDDM adapter whose memory counters are included.</param>
        /// <returns>The total memory usage in megabytes, or <see langword="null"/> if the adapter has no accepted sample.</returns>
        private static double? ReadMemoryUsageMB(IReadOnlyList<WindowsGPUPerformanceCounterValue> values, WindowsGPUAdapterIdentity adapter)
        {
            double totalBytes = 0;
            bool   hasValue   = false;

            // Add readings at or above zero from the selected adapter's memory counters.
            foreach (var value in values)
            {
                if (!IsAdapterInstance(value.InstanceName, adapter))
                {
                    continue;
                }

                if (value.Value < 0)
                {
                    continue;
                }

                totalBytes += value.Value;
                hasValue   = true;
            }

            return hasValue
                 ? decimal.ToDouble(DataUnitConverter.ToMegaByte((decimal)totalBytes, DataUnit.Byte))
                 : (double?)null;
        }

        /// <summary>
        /// Finds a single logical adapter for the requested physical index in the supplied counters.
        /// </summary>
        /// <param name="physicalIndex">The requested physical index.</param>
        /// <param name="values">The combined adapter counters.</param>
        /// <returns>The unique adapter identity, or <see langword="null"/> for a missing or ambiguous match.</returns>
        private static WindowsGPUAdapterIdentity? InferAdapter(int physicalIndex, IEnumerable<WindowsGPUPerformanceCounterValue> values)
        {
            WindowsGPUAdapterIdentity? result = null;

            // Retain the LUID for the requested index and stop when a counter supplies a different LUID for that index.
            foreach (var value in values)
            {
                var adapter = ParseAdapter(value.InstanceName);

                if (!adapter.HasValue || adapter.Value.PhysicalIndex != physicalIndex)
                {
                    continue;
                }

                if (result.HasValue && result.Value.Luid != adapter.Value.Luid)
                {
                    return null;
                }

                result = adapter;
            }

            return result;
        }

        /// <summary>
        /// Extracts the engine type from a counter instance name.
        /// </summary>
        /// <param name="instanceName">The counter instance name.</param>
        /// <returns>The suffix after the engine type marker, the original name if the marker is absent, or an empty string for a blank name.</returns>
        private static string GetEngineType(string instanceName)
        {
            const string marker = "engtype_";

            if (string.IsNullOrWhiteSpace(instanceName))
            {
                return string.Empty;
            }

            var markerIndex = instanceName.IndexOf(marker, StringComparison.OrdinalIgnoreCase);

            return markerIndex >= 0
                 ? instanceName.Substring(markerIndex + marker.Length)
                 : instanceName;
        }

        /// <summary>
        /// Sums the selected adapter's engine load and stores the clamped total and per-type percentages.
        /// </summary>
        /// <param name="values">The PDH engine counters.</param>
        /// <param name="adapter">The adapter whose engines are included.</param>
        /// <param name="snapshot">The snapshot to receive the load values.</param>
        private static void ReadEngineUtilization(
            IReadOnlyList<WindowsGPUPerformanceCounterValue> values,
            WindowsGPUAdapterIdentity adapter,
            GPULiveSensorSnapshot snapshot)
        {
            double? threeDLoad      = null;
            double? computeLoad     = null;
            double? copyLoad        = null;
            double? videoDecodeLoad = null;
            double? videoEncodeLoad = null;
            double  total           = 0;
            bool    hasTotal        = false;

            // Sum the selected adapter's accepted engine readings and group recognized engines by type.
            foreach (var value in values)
            {
                if (!IsAdapterInstance(value.InstanceName, adapter)
                 || value.Value < 0)
                {
                    continue;
                }

                var load       = value.Value;
                var engineType = GetEngineType(value.InstanceName);

                total    += load;
                hasTotal = true;

                // Add the current reading to the group named by its engine type.
                if (engineType.IndexOf("3D", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    AddLoad(ref threeDLoad, load);
                }
                else if (engineType.IndexOf("Compute", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    AddLoad(ref computeLoad, load);
                }
                else if (engineType.IndexOf("Copy", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    AddLoad(ref copyLoad, load);
                }
                else if (engineType.IndexOf("VideoEncode" , StringComparison.OrdinalIgnoreCase) >= 0
                      || engineType.IndexOf("Video Encode", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    AddLoad(ref videoEncodeLoad, load);
                }
                else if (engineType.IndexOf("VideoDecode" , StringComparison.OrdinalIgnoreCase) >= 0
                      || engineType.IndexOf("Video Decode", StringComparison.OrdinalIgnoreCase) >= 0
                      || engineType.IndexOf("Video Codec" , StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    AddLoad(ref videoDecodeLoad, load);
                }
            }

            if (hasTotal)
            {
                snapshot.CoreLoad = CapPercentage(total);
            }

            snapshot.ThreeDLoad      = CapNullablePercentage(threeDLoad);
            snapshot.ComputeLoad     = CapNullablePercentage(computeLoad);
            snapshot.CopyLoad        = CapNullablePercentage(copyLoad);
            snapshot.VideoDecodeLoad = CapNullablePercentage(videoDecodeLoad);
            snapshot.VideoEncodeLoad = CapNullablePercentage(videoEncodeLoad);
        }

        /// <summary>
        /// Clamps a supplied load percentage to the range from 0 to 100.
        /// </summary>
        /// <param name="value">The load percentage, when present.</param>
        /// <returns>The clamped percentage, or <see langword="null"/> for a missing value.</returns>
        private static double? CapNullablePercentage(double? value)
        {
            return value.HasValue
                 ? CapPercentage(value.Value)
                 : (double?)null;
        }

        /// <summary>
        /// Extracts the Windows adapter LUID and physical index from a PDH counter instance.
        /// </summary>
        /// <param name="instanceName">The counter instance name.</param>
        /// <returns>The parsed identity, or <see langword="null"/> when the adapter token is absent or invalid.</returns>
        private static WindowsGPUAdapterIdentity? ParseAdapter(string instanceName)
        {
            if (string.IsNullOrWhiteSpace(instanceName))
            {
                return null;
            }

            var match = AdapterInstanceRegex.Match(instanceName);

            if (!match.Success
             || !uint.TryParse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var high)
             || !uint.TryParse(match.Groups[2].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var low)
             || !uint.TryParse(match.Groups[3].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var index))
            {
                return null;
            }

            return new WindowsGPUAdapterIdentity(((ulong)high << 32) | low, index);
        }

        #endregion
    }
}
