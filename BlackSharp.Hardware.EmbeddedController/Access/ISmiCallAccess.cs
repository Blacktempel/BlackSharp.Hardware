// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.EmbeddedController.Access
{
    /// <summary>
    /// Defines the contract for SMI call access operations.
    /// </summary>
    public interface ISmiCallAccess
    {
        #region Public

        /// <summary>
        /// Attempts to execute SMI call.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="argument">The argument used by the operation.</param>
        /// <param name="result">When this method returns, contains the result result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryExecuteSmiCall(ushort command, ushort argument, out ushort result);

        /// <summary>
        /// Attempts to write SMI call.
        /// </summary>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="argument">The argument used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        bool TryWriteSmiCall(ushort command, ushort argument);

        #endregion
    }
}
