// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Exchanges local BMC monitoring commands.
    /// </summary>
    public interface IIPMITransport
    {
        #region Public

        /// <summary>
        /// Executes an IPMI command and returns its completion code separately from transport success.
        /// </summary>
        /// <param name="netFn">The standard request network function.</param>
        /// <param name="lun">The BMC logical unit.</param>
        /// <param name="command">The monitoring command.</param>
        /// <param name="request">The command parameters.</param>
        /// <param name="completionCode">Receives the BMC completion code.</param>
        /// <param name="response">Receives the BMC response payload.</param>
        /// <returns>Whether a complete response was received.</returns>
        bool TryExecute(byte netFn, byte lun, byte command, byte[] request, out byte completionCode, out byte[] response);

        #endregion
    }
}
