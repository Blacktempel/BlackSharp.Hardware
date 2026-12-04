// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Cooler.Models;
using BlackSharp.Hardware.Cooler.Provider;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.Cooler.Protocols.AquaComputer
{
    /// <summary>
    /// Provides the aqua computer farbwerk 360 device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class AquaComputerFarbwerk360Device : AquaComputerFarbwerkDeviceBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="AquaComputerFarbwerk360Device"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        public AquaComputerFarbwerk360Device(HIDDevice device, CoolerHardwareProviderOptions options)
            : base(
                device,
                options,
                "Farbwerk 360",
                "Aqua Computer Farbwerk 360",
                CoolerProtocol.AquaComputerFarbwerk360,
                30,
                43)
        {
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the fixed product ID value used by this component.
        /// </summary>
        public const int ProductID = 0xF010;

        #endregion
    }
}
