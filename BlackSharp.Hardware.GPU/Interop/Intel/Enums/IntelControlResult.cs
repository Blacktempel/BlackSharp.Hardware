// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.GPU.Interop.Intel.Enums
{
    /// <summary>
    /// Defines the supported Intel control result values.
    /// </summary>
    internal enum IntelControlResult
    {
        /// <summary>
        /// Identifies the success Intel control result option.
        /// </summary>
        Success                         = 0x00000000,

        /// <summary>
        /// Identifies the success still open by another caller Intel control result option.
        /// </summary>
        SuccessStillOpenByAnotherCaller = 0x00000001,
    }
}
