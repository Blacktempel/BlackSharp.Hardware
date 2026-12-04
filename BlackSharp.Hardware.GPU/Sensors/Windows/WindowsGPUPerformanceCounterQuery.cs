// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Models;
using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using Pdh = BlackSharp.Core.Interop.Windows.Native.Pdh;
using Win32ErrorCodes = BlackSharp.Core.Interop.Windows.Win32ErrorCodes;

namespace BlackSharp.Hardware.GPU.Sensors.Windows
{
    /// <summary>
    /// Provides the Windows GPU performance counter query implementation used by the hardware monitoring system.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal sealed class WindowsGPUPerformanceCounterQuery : IWindowsGPUPerformanceCounterQuery
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="WindowsGPUPerformanceCounterQuery"/> class.
        /// </summary>
        /// <param name="counterPath">The counter path used by the operation.</param>
        public WindowsGPUPerformanceCounterQuery(string counterPath)
        {
            _counterPath = counterPath ?? string.Empty;

            TryOpen();
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the counter path state associated with this instance.
        /// </summary>
        private readonly string _counterPath;

        /// <summary>
        /// Identifies a valid PDH value with the <c>PDH_CSTATUS_NEW_DATA</c> status.
        /// </summary>
        private const uint PdhCounterStatusNewData = 1;

        /// <summary>
        /// Synchronizes access to the native PDH query and its reusable result buffer.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the reusable native formatted-counter array buffer.
        /// </summary>
        private IntPtr          _buffer;

        /// <summary>
        /// Stores the allocated formatted-counter array buffer size in bytes.
        /// </summary>
        private uint            _bufferSize;

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool            _disposed;

        /// <summary>
        /// Stores the counter state associated with this instance.
        /// </summary>
        private IntPtr          _counter;

        /// <summary>
        /// Stores the query state associated with this instance.
        /// </summary>
        private IntPtr          _query;

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            lock (_syncRoot)
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;

                if (_query != IntPtr.Zero)
                {
                    Pdh.PdhCloseQuery(_query);

                    _query   = IntPtr.Zero;
                    _counter = IntPtr.Zero;
                }

                if (_buffer != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(_buffer);

                    _buffer     = IntPtr.Zero;
                    _bufferSize = 0;
                }
            }
        }

        /// <summary>
        /// Reads values from the underlying device or platform.
        /// </summary>
        /// <returns>The values entries read from the underlying device or platform.</returns>
        public IReadOnlyList<WindowsGPUPerformanceCounterValue> ReadValues()
        {
            lock (_syncRoot)
            {
                if (_disposed
                 || _query == IntPtr.Zero
                 || _counter == IntPtr.Zero)
                {
                    return Array.Empty<WindowsGPUPerformanceCounterValue>();
                }

                var collectStatus = Pdh.PdhCollectQueryData(_query);

                if (collectStatus != Win32ErrorCodes.Success)
                {
                    return Array.Empty<WindowsGPUPerformanceCounterValue>();
                }

                return ReadFormattedValues();
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads formatted values from the underlying device or platform.
        /// </summary>
        /// <returns>The formatted values entries read from the underlying device or platform.</returns>
        private IReadOnlyList<WindowsGPUPerformanceCounterValue> ReadFormattedValues()
        {
            // Start with the capacity retained from the previous sample. PDH reports PDH_MORE_DATA and the required
            // byte count when the instance set has grown, so the native buffer only needs to be enlarged on demand.
            for (int attempt = 0; attempt < 3; ++attempt)
            {
                var bufferSize = _bufferSize;
                uint itemCount = 0;

                var status = Pdh.PdhGetFormattedCounterArray(
                    _counter,
                    Pdh.PdhFormatDouble,
                    ref bufferSize,
                    ref itemCount,
                    _buffer);

                if (status == Pdh.PdhMoreData)
                {
                    if (!EnsureBufferCapacity(bufferSize))
                    {
                        return Array.Empty<WindowsGPUPerformanceCounterValue>();
                    }

                    continue;
                }

                if (status != Win32ErrorCodes.Success || itemCount == 0)
                {
                    return Array.Empty<WindowsGPUPerformanceCounterValue>();
                }

                var itemSize = Marshal.SizeOf<PdhFormattedCounterValueItem>();
                var values   = new List<WindowsGPUPerformanceCounterValue>((int)itemCount);

                // Read each PDH array item and collect the instance name and finite reading from accepted statuses.
                for (int i = 0; i < itemCount; ++i)
                {
                    var itemPointer = IntPtr.Add(_buffer, i * itemSize);
                    var item = Marshal.PtrToStructure<PdhFormattedCounterValueItem>(itemPointer);

                    if (item.FormattedValue.CStatus != Win32ErrorCodes.Success
                     && item.FormattedValue.CStatus != PdhCounterStatusNewData)
                    {
                        continue;
                    }

                    var instanceName = Marshal.PtrToStringUni(item.InstanceName) ?? string.Empty;
                    var value        = item.FormattedValue.DoubleValue;

                    if (!SensorValue.IsValid(value))
                    {
                        continue;
                    }

                    values.Add(new WindowsGPUPerformanceCounterValue(instanceName, value));
                }

                return values;
            }

            return Array.Empty<WindowsGPUPerformanceCounterValue>();
        }

        /// <summary>
        /// Ensures that the reusable native buffer can hold the requested byte count.
        /// </summary>
        /// <param name="requiredSize">The required buffer size in bytes.</param>
        /// <returns><see langword="true"/> when the requested capacity is available; otherwise, <see langword="false"/>.</returns>
        private bool EnsureBufferCapacity(uint requiredSize)
        {
            if (requiredSize == 0 || requiredSize > int.MaxValue)
            {
                return false;
            }

            if (_buffer != IntPtr.Zero && _bufferSize >= requiredSize)
            {
                return true;
            }

            _buffer = _buffer == IntPtr.Zero
                ? Marshal.AllocHGlobal((int)requiredSize)
                : Marshal.ReAllocHGlobal(_buffer, (IntPtr)(int)requiredSize);

            _bufferSize = requiredSize;

            return _buffer != IntPtr.Zero;
        }

        /// <summary>
        /// Attempts to open.
        /// </summary>
        private void TryOpen()
        {
            try
            {
                // Create the PDH query before adding the English counter path so localized Windows
                // installations use invariant counter names.
                var status = Pdh.PdhOpenQuery(null, IntPtr.Zero, out _query);

                if (status != Win32ErrorCodes.Success
                 || _query == IntPtr.Zero)
                {
                    _query = IntPtr.Zero;

                    return;
                }

                status = Pdh.PdhAddEnglishCounter(_query, _counterPath, IntPtr.Zero, out _counter);

                if (status != Win32ErrorCodes.Success
                 || _counter == IntPtr.Zero)
                {
                    Dispose();

                    return;
                }

                Pdh.PdhCollectQueryData(_query);
            }
            catch
            {
                Dispose();
            }
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Represents pdh formatted counter value data.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        struct PdhFormattedCounterValue
        {
            #region Fields

            /// <summary>
            /// Carries the C status value exchanged with the native API.
            /// </summary>
            public uint   CStatus;

            /// <summary>
            /// Carries the double value value exchanged with the native API.
            /// </summary>
            public double DoubleValue;

            #endregion
        }

        /// <summary>
        /// Represents pdh formatted counter value item data.
        /// </summary>
        [StructLayout(LayoutKind.Sequential)]
        struct PdhFormattedCounterValueItem
        {
            #region Fields

            /// <summary>
            /// Carries the instance name value exchanged with the native API.
            /// </summary>
            public IntPtr                   InstanceName;

            /// <summary>
            /// Carries the formatted value value exchanged with the native API.
            /// </summary>
            public PdhFormattedCounterValue FormattedValue;

            #endregion
        }

        #endregion
    }
}
