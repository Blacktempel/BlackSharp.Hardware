// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Devices;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.PSU.Tests.TestInfrastructure
{
    /// <summary>
    /// Supplies one synthetic report connection to PSU devices in a test.
    /// </summary>
    internal sealed class FixedPSUHIDConnectionFactory : IPSUHIDConnectionFactory
    {
        #region Constructor

        /// <summary>
        /// Stores the connection returned for every endpoint.
        /// </summary>
        /// <param name="connection">The synthetic report connection.</param>
        internal FixedPSUHIDConnectionFactory(IHIDReportConnection connection)
        {
            _connection = connection;
        }

        #endregion

        #region Fields

        /// <summary>
        /// The synthetic connection returned by the factory.
        /// </summary>
        private readonly IHIDReportConnection _connection;

        #endregion

        #region Public

        /// <inheritdoc/>
        public IHIDReportConnection Create(HIDDevice device, int timeoutMilliseconds) => _connection;

        #endregion
    }
}
