// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Interop.Windows.Mutexes;

namespace BlackSharp.Hardware.Storage.Globals
{
    /// <summary>
    /// Provides the world mutex manager implementation used by the hardware monitoring system.
    /// </summary>
    internal static class WorldMutexManager
    {
        #region Constructor

        /// <summary>
        /// Initializes static state for the <see cref="WorldMutexManager"/> type.
        /// </summary>
        static WorldMutexManager()
        {
            WorldJMicronMutex = new WorldMutex(JMicronMutexName);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed JMicron mutex name value used by this component.
        /// </summary>
        const string JMicronMutexName = "Access_JMicron_SMART";

        #endregion

        #region Properties

        /// <summary>
        /// Gets the world JMicron mutex.
        /// </summary>
        internal static WorldMutex WorldJMicronMutex { get; }

        #endregion
    }
}
