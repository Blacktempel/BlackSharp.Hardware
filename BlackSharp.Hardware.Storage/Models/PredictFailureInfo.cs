// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Storage.Models
{
    /// <summary>
    /// Provides the predict failure info implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class PredictFailureInfo
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="PredictFailureInfo"/> class.
        /// </summary>
        public PredictFailureInfo()
        {
            VendorSpecificData = Array.Empty<byte>();
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets or sets the predicts failure.
        /// </summary>
        public bool PredictsFailure { get; set; }

        /// <summary>
        /// Gets or sets the vendor specific data associated with this instance.
        /// </summary>
        public byte[] VendorSpecificData { get; set; }

        #endregion
    }
}
