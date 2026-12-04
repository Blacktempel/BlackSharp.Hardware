// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="MsiZ170Gaming"/>.
    /// </summary>
    public sealed class MsiZ170Gaming : SuperIOBoardProfileBase
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MsiZ170Gaming"/> class.
        /// </summary>
        public MsiZ170Gaming()
            : base
            (
                new("NCT6795D.VIN0" , "CPU Vcore"                       ),
                new("NCT6795D.VIN1" , "+12V"       , 12.0      ),
                new("NCT6795D.VIN2" , "AVCC"                             ),
                new("NCT6795D.VIN3" , "3VCC"                             ),
                new("NCT6795D.VIN4" , "+5V"        , 22.2 / 8.2),
                new("NCT6795D.VIN5" , "CPU System Agent"                  ),
                new("NCT6795D.VIN6" , "CPU IO"                            ),
                new("NCT6795D.VIN7" , "3VSB"                              ),
                new("NCT6795D.VIN8" , "VBAT"                              ),
                new("NCT6795D.VIN9" , "DRAM"                              ),
                new("NCT6795D.VIN10", "CPU PLL"                           ),
                new("NCT6795D.VIN11", "PCH"                               ),
                new("NCT6795D.VIN12", "VIN2"                              ),
                new("NCT6795D.VIN13", "VIN3"                              ),
                new("NCT6795D.VIN14", "VIN7"                              ),
                new("NCT6795D.VIN15", "VIN9"                              ),
                new("NCT6795D.VIN16", "VHIF"                              ),
                new("NCT6795D.VIN17", "VIN10"                             ),
                new("NCT6795D.VIN18", "VIN11"                             ),
                new("NCT6795D.VIN19", "VIN12"                             ),
                new("NCT6795D.VIN20", "VIN13"                             ),
                new("NCT6795D.VIN21", "VIN14"                             ),
                new("NCT6795D.V0"   , "V0"                                ),
                new("NCT6795D.V1"   , "V1"                                ),
                new("NCT6795D.V2"   , "V2"                                ),
                new("NCT6795D.TEMP0", "Motherboard"                       ),
                new("NCT6795D.TEMP1", "CPU"                               ),
                new("NCT6795D.TEMP2", "PCH"                               ),
                new("NCT6795D.TEMP3", "VRM MOS"                           ),
                new("NCT6795D.TEMP4", "PCIe"                              ),
                new("NCT6795D.TEMP5", "Auxiliary"                         ),
                new("NCT6795D.TEMP6", isHidden: true),
                new("NCT6795D.TEMP7", isHidden: true),
                new("NCT6795D.TEMP11", isHidden: true),
                new("NCT6795D.TEMP12", isHidden: true),
                new("NCT6795D.TEMP13", isHidden: true),
                new("NCT6795D.TEMP14", isHidden: true),
                new("NCT6795D.TEMP15", isHidden: true),
                new("NCT6795D.TEMP16", isHidden: true),
                new("NCT6795D.TEMP17", isHidden: true),
                new("NCT6795D.TEMP18", isHidden: true),
                new("NCT6795D.FAN1" , "CPU Fan"                           ),
                new("NCT6795D.FAN2" , "Pump Fan"                          ),
                new("NCT6795D.FAN3" , "System Fan #1"                     ),
                new("NCT6795D.FAN4" , "System Fan #2"                     ),
                new("NCT6795D.FAN5" , "System Fan #3"                     ),
                new("NCT6795D.FAN6" , "System Fan #4"                     ),
                new("NCT6795D.FAN7" , "System Fan #5"                     ),
                new("NCT6795D.FAN8" , "Fan #8"                            ),
                new("NCT6795D.FAN9" , "Fan #9"                            )
            )
        {
        }

        #endregion

        #region Properties

        /// <inheritdoc/>
        public override string Name => "MSI MS-7978/MS-7984/MS-7A12 NCT6795D";

        /// <inheritdoc/>
        protected override bool KeepUnmappedSensors => false;

        #endregion

        #region Public

        /// <inheritdoc/>
        public override bool Supports(MainboardIdentity mainboard, MainboardChipDevice chip)
        {
            return IsNct679xChip(chip)
                && IsMsi(mainboard)
                && ProductContainsAny(mainboard, "MS-7978", "MS-7984", "MS-7A12");
        }

        #endregion
    }
}
