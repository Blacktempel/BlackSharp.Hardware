// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;

namespace BlackSharp.Hardware.Abstractions.Monitoring
{
    /// <summary>
    /// Provides the hardware device enumeration cache implementation used by the hardware monitoring system.
    /// </summary>
    public static class HardwareDeviceEnumerationCache
    {
        #region Fields

        /// <summary>
        /// Defines the fixed HID devices value used by this component.
        /// </summary>
        public const string HIDDevices    = "HID";

        /// <summary>
        /// Defines the fixed serial devices value used by this component.
        /// </summary>
        public const string SerialDevices = "Serial";

        /// <summary>
        /// Defines the default cache age in milliseconds.
        /// </summary>
        private const int DefaultMaximumAgeMilliseconds = 500;

        /// <summary>
        /// Stores the known slots entries used by this component.
        /// </summary>
        private static readonly Dictionary<string, CacheSlot> s_slots = new(StringComparer.Ordinal);

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private static readonly object s_slotsLock = new();

        #endregion

        #region Public

        /// <summary>
        /// Retrieves or create.
        /// </summary>
        /// <typeparam name="T">The T type.</typeparam>
        /// <param name="key">The key used by the operation.</param>
        /// <param name="factory">The callback used to create the requested instance.</param>
        /// <param name="maximumAgeMilliseconds">The maximum age milliseconds used by the operation.</param>
        /// <returns>The requested or create entries.</returns>
        /// <exception cref="ArgumentException">Thrown when <paramref name="key"/> is invalid.</exception>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="factory"/> is <see langword="null"/>.
        /// </exception>
        /// <remarks>
        /// Cache slots live for the duration of the process and are created per combination of <typeparamref name="T"/>
        /// and <paramref name="key"/>. Callers must therefore use a stable, finite key set.
        /// <see cref="Invalidate"/> clears cached values while preserving slots.
        /// </remarks>
        public static IReadOnlyList<T> GetOrCreate<T>(
            string key,
            Func<IReadOnlyList<T>> factory,
            int maximumAgeMilliseconds = DefaultMaximumAgeMilliseconds)
        {
            // Keep discovery outside the cache lock, then publish only the winning result if another caller populated the same key concurrently.
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new ArgumentException("A cache key is required.", nameof(key));
            }

            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            var slotKey = typeof(T).FullName + ":" + key;

            CacheSlot slot;

            lock (s_slotsLock)
            {
                if (!s_slots.TryGetValue(slotKey, out slot))
                {
                    slot = new CacheSlot(key);
                    s_slots.Add(slotKey, slot);
                }
            }

            lock (slot.SyncRoot)
            {
                var now = Stopwatch.GetTimestamp();

                if (slot.Value is IReadOnlyList<T> cached
                 && GetElapsedMilliseconds(slot.Timestamp, now)
                    <= Math.Max(0, maximumAgeMilliseconds))
                {
                    return cached;
                }

                var value = factory()?.ToArray() ?? Array.Empty<T>();

                slot.Value     = value;
                slot.Timestamp = Stopwatch.GetTimestamp();

                return value;
            }
        }

        /// <summary>
        /// Processes invalidate for the hardware device enumeration cache component.
        /// </summary>
        /// <param name="key">The key used by the operation.</param>
        public static void Invalidate(string key)
        {
            CacheSlot[] slots;

            lock (s_slotsLock)
            {
                slots = s_slots.Values
                    .Where(slot => StringComparer.Ordinal.Equals(slot.Key, key))
                    .ToArray();
            }

            foreach (var slot in slots)
            {
                lock (slot.SyncRoot)
                {
                    slot.Value     = null;
                    slot.Timestamp = 0;
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves elapsed milliseconds.
        /// </summary>
        /// <param name="start">The start used by the operation.</param>
        /// <param name="end">The end used by the operation.</param>
        /// <returns>The requested elapsed milliseconds.</returns>
        private static double GetElapsedMilliseconds(long start, long end)
        {
            return (end - start) * 1000.0 / Stopwatch.Frequency;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the cache slot implementation used by the hardware monitoring system.
        /// </summary>
        sealed class CacheSlot
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="CacheSlot"/> class.
            /// </summary>
            /// <param name="key">The key used by the operation.</param>
            public CacheSlot(string key)
            {
                Key = key;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the key.
            /// </summary>
            public string Key { get; }

            /// <summary>
            /// Gets the sync root.
            /// </summary>
            public object SyncRoot { get; } = new();

            /// <summary>
            /// Gets or sets the timestamp.
            /// </summary>
            public long Timestamp { get; set; }

            /// <summary>
            /// Gets or sets the value.
            /// </summary>
            public object Value { get; set; }

            #endregion
        }

        #endregion
    }
}
