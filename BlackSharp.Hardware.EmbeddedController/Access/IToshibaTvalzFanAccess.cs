// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Provides complete Toshiba TVALZ fan replies. The availability flag and RPM must come from the same request.
    /// </summary>
    public interface IToshibaTvalzFanAccess
    {
        #region Public

        /// <summary>
        /// Attempts to read one of the two CPU fan slots exposed by the TVALZ driver.
        /// </summary>
        /// <param name="fanIndex">The zero-based fan slot (zero or one).</param>
        /// <param name="rpm">The unsigned RPM value returned with a valid availability flag.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryReadFan(byte fanIndex, out ushort rpm);

        #endregion
    }
}
