// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.EmbeddedController.Access;
using BlackSharp.Hardware.EmbeddedController.Interfaces;
using BlackSharp.Hardware.EmbeddedController.Profiles;
using BlackSharp.Hardware.EmbeddedController.Reader;
using BlackSharp.Hardware.Localization;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using static BlackSharp.Hardware.EmbeddedController.Profiles.EmbeddedControllerProfileFactory;

namespace BlackSharp.Hardware.EmbeddedController.Provider
{
    /// <summary>
    /// Provides ACPI embedded controller sensor services to the hardware monitoring pipeline.
    /// </summary>
    public sealed partial class AcpiEmbeddedControllerSensorProvider : IEmbeddedControllerSensorProvider
    {
        #region Constructor

        /// <summary>
        /// Initializes the provider with the shared EC and ISA bus locks.
        /// </summary>
        public AcpiEmbeddedControllerSensorProvider()
            : this(DriverEmbeddedControllerAccessLocks.Instance)
        {
        }

        /// <summary>
        /// Initializes the provider with the supplied access locks.
        /// </summary>
        /// <param name="accessLocks">The provider of embedded-controller and ISA bus access guards.</param>
        /// <exception cref="ArgumentNullException"><paramref name="accessLocks"/> is <see langword="null"/>.</exception>
        internal AcpiEmbeddedControllerSensorProvider(IEmbeddedControllerAccessLocks accessLocks)
        {
            _accessLocks = accessLocks ?? throw new ArgumentNullException(nameof(accessLocks));
        }

        #endregion

        #region Fields

        /// <summary>
        /// Supplies the locks for EC and ISA register sequences.
        /// </summary>
        private readonly IEmbeddedControllerAccessLocks _accessLocks;

        /// <summary>
        /// Defines the fixed indexed EC command value used by this component.
        /// </summary>
        private const byte   IndexedEcCommand                           = 0x46;

        /// <summary>
        /// Defines the fixed secondary indexed EC command value used by this component.
        /// </summary>
        private const byte   SecondaryIndexedEcCommand                  = 0x48;

        /// <summary>
        /// Defines the fixed direct fan maximum RPM value used by this component.
        /// </summary>
        private const int    DirectFanMaximumRpm                        = 20000;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox status register.
        /// </summary>
        private const byte   BiosMailboxStatusRegister                  = 0x82;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 0 register.
        /// </summary>
        private const byte   BiosMailboxArgument0Register               = 0x84;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 1 register.
        /// </summary>
        private const byte   BiosMailboxArgument1Register               = 0x85;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 2 register.
        /// </summary>
        private const byte   BiosMailboxArgument2Register               = 0x86;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 3 register.
        /// </summary>
        private const byte   BiosMailboxArgument3Register               = 0x87;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox argument 4 register.
        /// </summary>
        private const byte   BiosMailboxArgument4Register               = 0x88;

        /// <summary>
        /// Defines the fixed BIOS mailbox execute command value used by this component.
        /// </summary>
        private const byte   BiosMailboxExecuteCommand                  = 0x2E;

        /// <summary>
        /// Defines the fixed BIOS mailbox temperature command value used by this component.
        /// </summary>
        private const byte   BiosMailboxTemperatureCommand              = 0x2C;

        /// <summary>
        /// Identifies the hardware register used for BIOS mailbox temperature status register.
        /// </summary>
        private const byte   BiosMailboxTemperatureStatusRegister       = 0x8A;

        /// <summary>
        /// Defines the fixed BIOS mailbox availability command value used by this component.
        /// </summary>
        private const byte   BiosMailboxAvailabilityCommand             = 0x00;

        /// <summary>
        /// Defines the fixed BIOS mailbox raw fan command value used by this component.
        /// </summary>
        private const byte   BiosMailboxRawFanCommand                   = 0x20;

        /// <summary>
        /// Defines the fixed BIOS mailbox divisor fan command value used by this component.
        /// </summary>
        private const byte   BiosMailboxDivisorFanCommand               = 0x02;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const int    BiosMailboxDivisorFanClock                 = 0x780000;

        /// <summary>
        /// Defines the fixed BIOS mailbox maximum fan target value used by this component.
        /// </summary>
        private const int    BiosMailboxMaximumFanTarget                = 4000;

        /// <summary>
        /// Defines the fixed ASUS port mailbox command low port value used by this component.
        /// </summary>
        private const ushort AsusPortMailboxCommandLowPort              = 0x0A04;

        /// <summary>
        /// Defines the fixed ASUS port mailbox command middle port value used by this component.
        /// </summary>
        private const ushort AsusPortMailboxCommandMiddlePort           = 0x0A05;

        /// <summary>
        /// Defines the fixed ASUS port mailbox command high port value used by this component.
        /// </summary>
        private const ushort AsusPortMailboxCommandHighPort             = 0x0A06;

        /// <summary>
        /// Defines the fixed ASUS port mailbox data port value used by this component.
        /// </summary>
        private const ushort AsusPortMailboxDataPort                    = 0x0A07;

        /// <summary>
        /// Defines the fixed ASUS port mailbox temperature divisor value used by this component.
        /// </summary>
        private const int    AsusPortMailboxTemperatureDivisor          = 16;

        /// <summary>
        /// Defines the fixed ASUS port mailbox voltage divisor value used by this component.
        /// </summary>
        private const int    AsusPortMailboxVoltageDivisor              = 255000;

        /// <summary>
        /// Defines the fixed ASUS port mailbox voltage reference milli value used by this component.
        /// </summary>
        private const int    AsusPortMailboxVoltageReferenceMilli       = 3300;

        /// <summary>
        /// Defines the fixed ASUS port mailbox voltage 12 V scale milli value used by this component.
        /// </summary>
        private const int    AsusPortMailboxVoltage12VScaleMilli        = 39600;

        /// <summary>
        /// Defines the fixed ASUS port mailbox voltage 5 V scale milli value used by this component.
        /// </summary>
        private const int    AsusPortMailboxVoltage5VScaleMilli         = 16566;

        /// <summary>
        /// Defines the fixed ASUS port mailbox voltage 33 V scale milli value used by this component.
        /// </summary>
        private const int    AsusPortMailboxVoltage33VScaleMilli        = 6600;

        /// <summary>
        /// Defines the fixed GIGABYTE EC mailbox status port value used by this component.
        /// </summary>
        private const ushort GigabyteEcMailboxStatusPort                = 0x03F4;

        /// <summary>
        /// Defines the fixed GIGABYTE EC mailbox data port value used by this component.
        /// </summary>
        private const ushort GigabyteEcMailboxDataPort                  = 0x03F0;

        /// <summary>
        /// Defines the fixed GIGABYTE EC mailbox command value used by this component.
        /// </summary>
        private const byte   GigabyteEcMailboxCommand                   = 0xB0;

        /// <summary>
        /// Defines the fixed GIGABYTE EC mailbox input clear wait limit value used by this component.
        /// </summary>
        private const int    GigabyteEcMailboxInputClearWaitLimit       = 100000;

        /// <summary>
        /// Defines the fixed GIGABYTE EC mailbox output flush wait limit value used by this component.
        /// </summary>
        private const int    GigabyteEcMailboxOutputFlushWaitLimit      = 10000;

        /// <summary>
        /// Defines the fixed GIGABYTE EC mailbox output ready wait limit value used by this component.
        /// </summary>
        private const int    GigabyteEcMailboxOutputReadyWaitLimit      = 50000;

        /// <summary>
        /// Defines the fixed GIGABYTE EC mailbox input busy flag value used by this component.
        /// </summary>
        private const byte   GigabyteEcMailboxInputBusyFlag             = 0x02;

        /// <summary>
        /// Defines the fixed GIGABYTE EC mailbox output ready flag value used by this component.
        /// </summary>
        private const byte   GigabyteEcMailboxOutputReadyFlag           = 0x01;

        /// <summary>
        /// Defines the fixed GIGABYTE EC mailbox temperature maximum raw value used by this component.
        /// </summary>
        private const ushort GigabyteEcMailboxTemperatureMaximumRaw     = 0xC7;

        /// <summary>
        /// Defines the fixed SMI fan availability command value used by this component.
        /// </summary>
        private const ushort SmiFanAvailabilityCommand                  = 0x00A3;

        /// <summary>
        /// Defines the fixed SMI fan RPM command value used by this component.
        /// </summary>
        private const ushort SmiFanRpmCommand                           = 0x02A3;

        /// <summary>
        /// Defines the fixed SMI fan type command value used by this component.
        /// </summary>
        private const ushort SmiFanTypeCommand                          = 0x03A3;

        /// <summary>
        /// Defines the fixed SMI temperature type command value used by this component.
        /// </summary>
        private const ushort SmiTemperatureTypeCommand                  = 0x11A3;

        /// <summary>
        /// Defines the fixed SMI temperature value command value used by this component.
        /// </summary>
        private const ushort SmiTemperatureValueCommand                 = 0x10A3;

        /// <summary>
        /// Defines the fixed SMI ac adapter rating command value used by this component.
        /// </summary>
        private const ushort SmiAcAdapterRatingCommand                  = 0x24A3;

        /// <summary>
        /// Defines the fixed SMI ac adapter rating argument value used by this component.
        /// </summary>
        private const ushort SmiAcAdapterRatingArgument                 = 0x0300;

        /// <summary>
        /// Defines the expected size of SMI fan channel count.
        /// </summary>
        private const int    SmiFanChannelCount                         = 8;

        /// <summary>
        /// Defines the fixed SMI fan maximum RPM value used by this component.
        /// </summary>
        private const int    SmiFanMaximumRpm                           = 10000;

        /// <summary>
        /// Defines the fixed SMI fan minimum direct RPM value used by this component.
        /// </summary>
        private const int    SmiFanMinimumDirectRpm                     = 300;

        /// <summary>
        /// Defines the fixed SMI fan docking flag value used by this component.
        /// </summary>
        private const byte   SmiFanDockingFlag                          = 0x10;

        /// <summary>
        /// Defines the bit mask used to extract SMI fan type mask.
        /// </summary>
        private const byte   SmiFanTypeMask                             = 0x0F;

        /// <summary>
        /// Defines the fixed SMI fan unknown type value used by this component.
        /// </summary>
        private const byte   SmiFanUnknownType                          = 0xFF;

        /// <summary>
        /// Defines the fixed SMI fan low raw multiplier value used by this component.
        /// </summary>
        private const int    SmiFanLowRawMultiplier                     = 30;

        /// <summary>
        /// Defines the fixed SMI temperature maximum value used by this component.
        /// </summary>
        private const int    SmiTemperatureMaximum                      = 200;

        /// <summary>
        /// Defines the fixed SMI invalid temperature raw value used by this component.
        /// </summary>
        private const int    SmiInvalidTemperatureRaw                   = 0x80;

        /// <summary>
        /// Defines the fixed indexed byte fan RPM multiplier value used by this component.
        /// </summary>
        private const int    IndexedByteFanRpmMultiplier                = 100;

        /// <summary>
        /// Defines the fixed invalid indexed byte fan raw value used by this component.
        /// </summary>
        private const int    InvalidIndexedByteFanRaw                   = 0xFF;

        /// <summary>
        /// Defines the fixed invalid scaled fan raw value used by this component.
        /// </summary>
        private const int    InvalidScaledFanRaw                        = 0x90;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const int    AsusG73G74IndexedFanClock                  = 2343750;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const int    AsusG75IndexedFanClock                     = 2156250;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const int    AsusGl55IndexedInvertedFanClock            = 0x1C8402;

        /// <summary>
        /// Defines the fixed ASUS gl 55 indexed inverted fan post divider value used by this component.
        /// </summary>
        private const int    AsusGl55IndexedInvertedFanPostDivider      = 2;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const int    ClevoEcFanClock                            = 1966080;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private const int    ClevoX170FanClock                          = 2160000;

        /// <summary>
        /// Defines the fixed clevo EC fan minimum raw value used by this component.
        /// </summary>
        private const ushort ClevoEcFanMinimumRaw                       = 0x00C8;

        /// <summary>
        /// Defines the fixed deci kelvin invalid raw value used by this component.
        /// </summary>
        private const ushort DeciKelvinInvalidRaw                       = 0;

        /// <summary>
        /// Defines the fixed deci kelvin zero celsius value used by this component.
        /// </summary>
        private const double DeciKelvinZeroCelsius                      = 2732.0;

        /// <summary>
        /// Defines the fixed deci kelvin scale value used by this component.
        /// </summary>
        private const double DeciKelvinScale                            = 10.0;

        /// <summary>
        /// Defines the fixed invalid ASUS table temperature raw value used by this component.
        /// </summary>
        private const ushort InvalidAsusTableTemperatureRaw             = 0x80;

        /// <summary>
        /// Defines the fixed invalid ASUS G series temperature raw value used by this component.
        /// </summary>
        private const ushort InvalidAsusGSeriesTemperatureRaw           = 0x90;

        /// <summary>
        /// Defines the fixed ASUS table temperature maximum raw value used by this component.
        /// </summary>
        private const ushort AsusTableTemperatureMaximumRaw             = 0xFE;

        /// <summary>
        /// Defines the fixed ASUS low range temperature maximum raw value used by this component.
        /// </summary>
        private const ushort AsusLowRangeTemperatureMaximumRaw          = 0x7C;

        /// <summary>
        /// Defines the maximum raw temperature value used by Compal and Lenovo notebook profiles.
        /// </summary>
        private const ushort CompalTemperatureMaximumRaw                = 0x7F;

        /// <summary>
        /// Defines the byte-voltage divisor used by the ASUS P7P55D profile.
        /// </summary>
        private const int    AsusP7P55DByteVoltageDivisor               = 1000;

        /// <summary>
        /// Defines the Vcore voltage scale used by the ASUS P7P55D profile.
        /// </summary>
        private const int    AsusP7P55DVcoreVoltageScaleMilli           = 8;

        /// <summary>
        /// Defines the +3.3 V voltage scale used by the ASUS P7P55D profile.
        /// </summary>
        private const int    AsusP7P55DPlus33VoltageScaleMilli          = 16;

        /// <summary>
        /// Defines the +5 V voltage scale used by the ASUS P7P55D profile.
        /// </summary>
        private const int    AsusP7P55DPlus5VoltageScaleMilli           = 24;

        /// <summary>
        /// Defines the +12 V voltage scale used by the ASUS P7P55D profile.
        /// </summary>
        private const int    AsusP7P55DPlus12VoltageScaleMilli          = 56;

        /// <summary>
        /// Defines the low-bit voltage divisor used by the ASUS P7P55D profile.
        /// </summary>
        private const int    AsusP7P55DLowBitsVoltageDivisor            = 160;

        /// <summary>
        /// Defines the maximum low-bit voltage value used by the ASUS P7P55D profile.
        /// </summary>
        private const ushort AsusP7P55DLowBitsVoltageMaximumRaw         = 0x01FF;

        /// <summary>
        /// Defines the fixed byte voltage divisor value used by this component.
        /// </summary>
        private const int    ByteVoltageDivisor                         = 100;

        /// <summary>
        /// Defines the fixed word voltage divisor value used by this component.
        /// </summary>
        private const int    WordVoltageDivisor                         = 1000;

        /// <summary>
        /// Defines the MMIO base offset of the Intel NUC firmware data.
        /// </summary>
        private const uint   IntelNucFirmwareMmioBaseOffset             = 0x400;

        /// <summary>
        /// Defines the voltage divisor used by Intel NUC firmware profiles.
        /// </summary>
        private const int    IntelNucFirmwareVoltageDivisor             = 1000;

        /// <summary>
        /// Defines the invalid direct-temperature value used by the ASUS WMI profile.
        /// </summary>
        private const byte   AsusWmiInvalidDirectTemperatureRaw         = 0x80;

        /// <summary>
        /// Defines the unavailable direct-temperature value used by the ASUS WMI profile.
        /// </summary>
        private const byte   AsusWmiUnavailableDirectTemperatureRaw     = 0xD8;

        /// <summary>
        /// Defines the minimum flow value used by the ASUS WMI profile.
        /// </summary>
        private const ushort AsusWmiMinimumFlowRaw                      = 0x00A6;

        /// <summary>
        /// Defines the flow-rate scale used by the ASUS WMI profile.
        /// </summary>
        private const double AsusWmiFlowScale                           = 0.024;

        /// <summary>
        /// Identifies the page-selector register used by the ASUS WMI profile.
        /// </summary>
        private const byte   AsusWmiPageSelectorRegister                = 0xFF;

        /// <summary>
        /// Defines the byte offset used to locate Intel CS1GIR1 water leak register offset in the native payload.
        /// </summary>
        private const uint   IntelCs1Gir1WaterLeakRegisterOffset        = (0x18u << 8) | 0x30u;

        /// <summary>
        /// Defines the water-leak status mask used by the Gigabyte/AORUS Intel MMIO profile.
        /// </summary>
        private const byte   GigabyteAorusIntelMmioWaterLeakStatusMask  = 0x8F;

        /// <summary>
        /// Defines the detected water-leak status used by the Gigabyte/AORUS Intel MMIO profile.
        /// </summary>
        private const byte   GigabyteAorusIntelMmioWaterLeakDetectedStatus = 0x80;

        /// <summary>
        /// Defines the stable prefix used when creating sensor ID prefix identifiers.
        /// </summary>
        private const string SensorIDPrefix                             = "ACPI.EC";

        /// <summary>
        /// Defines the Dell/Alienware SMI sensor raw profile ID.
        /// </summary>
        private const uint ProfileDellAlienwareSmi                      = 0xF0EC0101;

        /// <summary>
        /// Defines the Compal notebook raw profile ID.
        /// </summary>
        private const uint ProfileCompalNotebook                        = 0xF0EC0201;

        /// <summary>
        /// Defines the Compal/Lenovo notebook raw profile ID.
        /// </summary>
        private const uint ProfileCompalLenovoNotebook                  = 0xF0EC0301;

        /// <summary>
        /// Defines the Clevo/ODM notebook raw profile ID.
        /// </summary>
        private const uint ProfileClevoOdmNotebook                      = 0xF0EC0401;

        /// <summary>
        /// Defines the ASUS P7P55D raw profile ID.
        /// </summary>
        private const uint ProfileAsusP7P55D                            = 0xF0EC0501;

        /// <summary>
        /// Defines the ASUS WMI raw profile ID.
        /// </summary>
        private const uint ProfileAsusWmi                               = 0xF0EC0502;

        /// <summary>
        /// Defines the Sony VAIO VGN raw profile ID.
        /// </summary>
        private const uint ProfileSonyVaioVgn                           = 0xF0EC0601;

        /// <summary>
        /// Defines the Sony VAIO VGN-Z raw profile ID.
        /// </summary>
        private const uint ProfileSonyVaioVgnZ                          = 0xF0EC0602;

        /// <summary>
        /// Defines the Sony VAIO VGN-F raw profile ID.
        /// </summary>
        private const uint ProfileSonyVaioVgnF                          = 0xF0EC0603;

        /// <summary>
        /// Defines the BIOS mailbox temperature-and-fan raw profile ID.
        /// </summary>
        private const uint ProfileBiosMailboxTemperatureAndFan          = 0xF0EC0750;

        /// <summary>
        /// Defines the scaled fan-and-temperature raw profile ID.
        /// </summary>
        private const uint ProfileScaledFanTemperature                  = 0xF0EC0770;

        /// <summary>
        /// Defines the BIOS mailbox temperature-and-divisor-fan raw profile ID.
        /// </summary>
        private const uint ProfileBiosMailboxTemperatureAndDivisorFan   = 0xF0EC0771;

        /// <summary>
        /// Defines the BIOS mailbox fan raw profile ID.
        /// </summary>
        private const uint ProfileBiosMailboxFan                        = 0xF0EC0772;

        /// <summary>
        /// Defines the HP EliteBook 8740w raw profile ID.
        /// </summary>
        private const uint ProfileHpEliteBook8740W                      = 0xF0EC0801;

        /// <summary>
        /// Defines the HP Envy 17/Pavilion dv6/dv7 raw profile ID.
        /// </summary>
        private const uint ProfileHpEnvy17AndPavilionDv6Dv7             = 0xF0EC0802;

        /// <summary>
        /// Defines the HP Envy 15 raw profile ID.
        /// </summary>
        private const uint ProfileHpEnvy15                              = 0xF0EC0803;

        /// <summary>
        /// Defines the HP business notebook raw profile ID.
        /// </summary>
        private const uint ProfileHpBusinessNotebook                    = 0xF0EC0804;

        /// <summary>
        /// Defines the HP OMEN raw profile ID.
        /// </summary>
        private const uint ProfileHpOmen                                = 0xF0EC0805;

        /// <summary>
        /// Defines the ASUS notebook raw profile ID.
        /// </summary>
        private const uint ProfileAsusNotebook                          = 0xF0EC0975;

        /// <summary>
        /// Defines the Toshiba TVALZ raw profile ID.
        /// </summary>
        private const uint ProfileToshibaTvalz                          = 0xF0EC0A00;

        /// <summary>
        /// Defines the MSI notebook single-fan raw profile ID.
        /// </summary>
        private const uint ProfileMsiNotebookSingleFan                  = 0xF0EC0B00;

        /// <summary>
        /// Defines the MSI notebook dual-fan raw profile ID.
        /// </summary>
        private const uint ProfileMsiNotebookDualFan                    = 0xF0EC0B01;

        /// <summary>
        /// Defines the MSI notebook triple-fan raw profile ID.
        /// </summary>
        private const uint ProfileMsiNotebookTripleFan                  = 0xF0EC0B02;

        /// <summary>
        /// Defines the MSI GT notebook quad-fan raw profile ID.
        /// </summary>
        private const uint ProfileMsiGtNotebookQuadFan                  = 0xF0EC0B03;

        /// <summary>
        /// Defines the HP Z440 Workstation raw profile ID.
        /// </summary>
        private const uint ProfileHpZ440Workstation                     = 0xF0EC0C01;

        /// <summary>
        /// Defines the Acer Nitro/Predator raw profile ID.
        /// </summary>
        private const uint ProfileAcerNitroPredator                     = 0xF0EC0D01;

        /// <summary>
        /// Defines the AXIS S22 raw profile ID.
        /// </summary>
        private const uint ProfileAxisS22                               = 0xFE00A101;

        /// <summary>
        /// Defines the MAXSUN MS-iCraft Z890 raw profile ID.
        /// </summary>
        private const uint ProfileMaxsunMsICraftZ890                    = 0xFE00A201;

        /// <summary>
        /// Defines the PC-Farm B660I/B760I/H770I raw profile ID.
        /// </summary>
        private const uint ProfilePcFarmB660IB760IH770I                 = 0xFE00A202;

        /// <summary>
        /// Defines the Gigabyte/AORUS Intel MMIO mailbox raw profile ID.
        /// </summary>
        private const uint ProfileGigabyteAorusIntelMmioMailbox         = 0xFE00C101;

        /// <summary>
        /// Defines the Gigabyte/AORUS AMD MMIO mailbox raw profile ID.
        /// </summary>
        private const uint ProfileGigabyteAorusAmdMmioMailbox           = 0xFE00C102;

        /// <summary>
        /// Defines the Gigabyte/AORUS ITE H2RAM mailbox raw profile ID.
        /// </summary>
        private const uint ProfileGigabyteAorusIteH2RamMailbox          = 0xFE00C103;

        /// <summary>
        /// Defines the Gigabyte EC mailbox fan raw profile ID.
        /// </summary>
        private const uint ProfileGigabyteEcMailboxFan                  = 0xFE00C106;

        /// <summary>
        /// Defines the Gigabyte EC mailbox sensor raw profile ID.
        /// </summary>
        private const uint ProfileGigabyteEcMailboxSensor               = 0xFE00C107;

        /// <summary>
        /// Defines the EVGA Z390 DARK raw profile ID.
        /// </summary>
        private const uint ProfileEvgaZ390Dark                          = 0xFE00EA01;

        /// <summary>
        /// Defines the EVGA SR-3 DARK raw profile ID.
        /// </summary>
        private const uint ProfileEvgaSr3Dark                           = 0xFE00EA02;

        /// <summary>
        /// Defines the EVGA Z490 FTW raw profile ID.
        /// </summary>
        private const uint ProfileEvgaZ490Ftw                           = 0xFE00EA03;

        /// <summary>
        /// Defines the EVGA Z490 DARK raw profile ID.
        /// </summary>
        private const uint ProfileEvgaZ490Dark                          = 0xFE00EA04;

        /// <summary>
        /// Defines the EVGA Z590 FTW raw profile ID.
        /// </summary>
        private const uint ProfileEvgaZ590Ftw                           = 0xFE00EA05;

        /// <summary>
        /// Defines the EVGA Z590 DARK raw profile ID.
        /// </summary>
        private const uint ProfileEvgaZ590Dark                          = 0xFE00EA06;

        /// <summary>
        /// Defines the EVGA Z690 CLASSIFIED raw profile ID.
        /// </summary>
        private const uint ProfileEvgaZ690Classified                    = 0xFE00EA10;

        /// <summary>
        /// Defines the EVGA Z690 DARK raw profile ID.
        /// </summary>
        private const uint ProfileEvgaZ690Dark                          = 0xFE00EA11;

        /// <summary>
        /// Defines the EVGA X570 FTW raw profile ID.
        /// </summary>
        private const uint ProfileEvgaX570Ftw                           = 0xFE00EA20;

        /// <summary>
        /// Defines the EVGA X570 DARK raw profile ID.
        /// </summary>
        private const uint ProfileEvgaX570Dark                          = 0xFE00EA21;

        /// <summary>
        /// Defines the EVGA Z790 CLASSIFIED raw profile ID.
        /// </summary>
        private const uint ProfileEvgaZ790Classified                    = 0xFE00EA30;

        /// <summary>
        /// Defines the EVGA Z790 DARK raw profile ID.
        /// </summary>
        private const uint ProfileEvgaZ790Dark                          = 0xFE00EA31;

        /// <summary>
        /// Defines the Intel NUC Kaby Lake-Y raw profile ID.
        /// </summary>
        private const uint ProfileIntelNucKabyLakeY                     = 0xFEC86001;

        /// <summary>
        /// Defines the Intel NUC6 CAY raw profile ID.
        /// </summary>
        private const uint ProfileIntelNuc6Cay                          = 0xFEC86002;

        /// <summary>
        /// Defines the Intel NUC7 BN raw profile ID.
        /// </summary>
        private const uint ProfileIntelNuc7Bn                           = 0xFEC86003;

        /// <summary>
        /// Defines the Intel NUC 8 Home raw profile ID.
        /// </summary>
        private const uint ProfileIntelNuc8Home                         = 0xFEC86004;

        /// <summary>
        /// Defines the Intel NUC 8 Hades Canyon raw profile ID.
        /// </summary>
        private const uint ProfileIntelNuc8HadesCanyon                  = 0xFEC86005;

        /// <summary>
        /// Defines the Intel NUC 7 Business raw profile ID.
        /// </summary>
        private const uint ProfileIntelNuc7Business                     = 0xFEC86006;

        /// <summary>
        /// Defines the Intel NUC 7 Essential raw profile ID.
        /// </summary>
        private const uint ProfileIntelNuc7Essential                    = 0xFEC86007;

        /// <summary>
        /// Defines the Intel NUC 8 BE raw profile ID.
        /// </summary>
        private const uint ProfileIntelNuc8Be                           = 0xFEC86008;

        /// <summary>
        /// Defines the Intel NUC three-fan layout raw profile ID.
        /// </summary>
        private const uint ProfileIntelNucThreeFanLayout                = 0xFEC86009;

        /// <summary>
        /// Defines the Intel NUC six-fan layout raw profile ID.
        /// </summary>
        private const uint ProfileIntelNucSixFanLayout                  = 0xFEC8600A;

        /// <summary>
        /// Defines the Intel NUC 8 Mainstream-G raw profile ID.
        /// </summary>
        private const uint ProfileIntelNuc8MainstreamG                  = 0xFEC8600B;

        /// <summary>
        /// Defines the Valve Steam Deck raw profile ID.
        /// </summary>
        private const uint ProfileValveSteamDeck                        = 0xFE0DEC01;

        /// <summary>
        /// Defines the fixed profile BIOS mailbox preset value used by this component.
        /// </summary>
        private const uint ProfileBiosMailboxPreset                     = 0x000000AB;

        /// <summary>
        /// Stores the firmware signatures for the ELM and SPG controller layouts.
        /// </summary>
        private static readonly string[] s_intelNucElmSignatures = { "ELM EC", "SPG EC" };

        /// <summary>
        /// Stores the firmware signatures for the NUC controller layout.
        /// </summary>
        private static readonly string[] s_intelNucSignatures = { "NUC EC", "NUE EC" };

        /// <summary>
        /// Stores the known ASUS vendor patterns entries used by this component.
        /// </summary>
        private static readonly string[] s_asusVendorPatterns  = { "ASUS", "ASUSTeK" };

        /// <summary>
        /// Stores the known ASUS platform definitions entries used by this component.
        /// </summary>
        private static readonly AsusPlatformDefinition[]   s_asusPlatformDefinitions =
        {
            new(AsusBoardIDs.MaximusZ790Extreme         , 1, "MAXIMUS Z790 EXTREME"         ),
            new(AsusBoardIDs.MaximusZ790ApexEncore      , 0, "MAXIMUS Z790 APEX ENCORE"     ),
            new(AsusBoardIDs.MaximusZ790                , 1, "MAXIMUS Z790 APEX"            ),
            new(AsusBoardIDs.MaximusZ790                , 0, "MAXIMUS Z790"                 ),
            new(AsusBoardIDs.StrixZ790I                 , 0, "STRIX Z790-I"                 ),
            new(AsusBoardIDs.StrixZ790AGamingWifiD4     , 0, "STRIX Z790-A GAMING WIFI D4"  ),
            new(AsusBoardIDs.StrixProArtZ790            , 0, "STRIX Z790"                   ),
            new(AsusBoardIDs.StrixProArtZ790            , 0, "ProArt Z790"                  ),
            new(AsusBoardIDs.MaximusZ690Extreme         , 1, "MAXIMUS Z690 EXTREME"         ),
            new(AsusBoardIDs.MaximusZ690                , 1, "MAXIMUS Z690 APEX"            ),
            new(AsusBoardIDs.MaximusZ690                , 0, "MAXIMUS Z690"                 ),
            new(AsusBoardIDs.PrimeZ690A                 , 0, "PRIME Z690-A"                 ),
            new(0x0872                                  , 0, "PRIME Z690-P D4"              ),
            new(0x0872                                  , 0, "PRIME Z690-P WIFI D4"         ),
            new(0x0871                                  , 0, "PRIME Z690-P"                 ),
            new(0x0872                                  , 0, "PRIME Z690M-PLUS D4"          ),
            new(AsusBoardIDs.StrixZ690I                 , 0, "STRIX Z690-I"                 ),
            new(AsusBoardIDs.StrixZ690AGamingWifiD4     , 0, "STRIX Z690-A GAMING WIFI D4"  ),
            new(AsusBoardIDs.StrixProArtW680Z690        , 0, "STRIX Z690"                   ),
            new(AsusBoardIDs.StrixProArtW680Z690        , 0, "ProArt Z690"                  ),
            new(0x086D                                  , 0, "TUF GAMING Z690-PLUS D4"      ),
            new(0x086D                                  , 0, "TUF GAMING Z690-PLUS WIFI D4" ),
            new(0x0870                                  , 0, "TUF GAMING Z690-PLUS"         ),
            new(0x086D                                  , 0, "TUF GAMING H670-PRO WIFI D4"  ),
            new(0x086E                                  , 0, "ProArt B660-CREATOR D4"       ),
            new(0x0873                                  , 0, "TUF GAMING B660M-PLUS WIFI D4"),
            new(0x0873                                  , 0, "TUF GAMING B660M-PLUS D4"     ),
            new(0x0874                                  , 0, "TUF GAMING B660M-PLUS"        ),
            new(0x0875                                  , 0, "TUF GAMING B660-PLUS WIFI D4" ),
            new(0x0875                                  , 0, "TUF GAMING B660-PLUS D4"      ),
            new(0x0877                                  , 0, "STRIX B660-A GAMING WIFI D4"  ),
            new(0x0878                                  , 0, "STRIX B660-I GAMING"          ),
            new(0x0876                                  , 0, "STRIX B660"                   ),
            new(0x0873                                  , 0, "H670"                         ),
            new(0x0873                                  , 0, "B660"                         ),
            new(0x0873                                  , 0, "H610"                         ),
            new(AsusBoardIDs.StrixProArtW680Z690        , 0, "W680"                         ),
            new(AsusBoardIDs.StrixProArtW680Z690        , 0, "Z690"                         ),
            new(AsusBoardIDs.CrosshairX870EExtreme      , 0, "CROSSHAIR X870E EXTREME"      ),
            new(AsusBoardIDs.CrosshairX870              , 1, "CROSSHAIR X870E APEX"         ),
            new(AsusBoardIDs.CrosshairX870              , 2, "CROSSHAIR X870E HERO BTF"     ),
            new(AsusBoardIDs.CrosshairX870              , 0, "CROSSHAIR X870"               ),
            new(AsusBoardIDs.StrixX870I                 , 0, "STRIX X870-I"                 ),
            new(AsusBoardIDs.StrixProArtX870E           , 0, "STRIX X870E"                  ),
            new(AsusBoardIDs.StrixX870                  , 0, "STRIX X870"                   ),
            new(AsusBoardIDs.StrixProArtX870E           , 0, "ProArt X870E"                 ),
            new(AsusBoardIDs.TufGamingX870              , 0, "TUF GAMING X870"              ),
            new(0x0A55                                  , 0, "PRIME X870"                   ),
            new(AsusBoardIDs.StrixB850E                 , 0, "STRIX B850-E"                 ),
            new(AsusBoardIDs.StrixB850I                 , 0, "STRIX B850-I"                 ),
            new(0x0A57                                  , 0, "STRIX B850"                   ),
            new(0x0A5A                                  , 0, "B850M"                        ),
            new(0x0A56                                  , 0, "B850"                         ),
            new(0x0A5A                                  , 0, "B840"                         ),
            new(AsusBoardIDs.MaximusZ890Extreme         , 0, "MAXIMUS Z890 EXTREME"         ),
            new(AsusBoardIDs.MaximusZ890Apex            , 0, "MAXIMUS Z890 APEX"            ),
            new(AsusBoardIDs.MaximusZ890                , 0, "MAXIMUS Z890"                 ),
            new(AsusBoardIDs.StrixZ890I                 , 0, "STRIX Z890-I"                 ),
            new(AsusBoardIDs.StrixProArtZ890            , 0, "STRIX Z890"                   ),
            new(AsusBoardIDs.StrixProArtZ890            , 0, "ProArt Z890"                  ),
            new(AsusBoardIDs.TufGamingZ890Pro           , 0, "TUF GAMING Z890-PRO"          ),
            new(AsusBoardIDs.WsZ890Ace                  , 0, "WS Z890-ACE"                  ),
            new(0x08A0                                  , 0, "Z890"                         ),
            new(AsusBoardIDs.Wrx90                      , 0, "WRX90"                        ),
            new(AsusBoardIDs.Trx50                      , 1, "TRX50-SAGE WIFI II"           ),
            new(AsusBoardIDs.Trx50                      , 0, "TRX50"                        ),
            new(AsusBoardIDs.CrosshairX670EExtreme      , 0, "CROSSHAIR X670E EXTREME"      ),
            new(AsusBoardIDs.CrosshairX670              , 0, "CROSSHAIR X670"               ),
            new(AsusBoardIDs.StrixProArtX670            , 0, "ProArt X670"                  ),
            new(AsusBoardIDs.StrixX670EIAndB650EI       , 0, "STRIX X670E-I"                ),
            new(AsusBoardIDs.StrixProArtX670            , 0, "STRIX X670E"                  ),
            new(AsusBoardIDs.TufPrimeX670EAndStrixB650EE, 0, "TUF GAMING X670E"             ),
            new(AsusBoardIDs.TufPrimeX670EAndStrixB650EE, 0, "PRIME X670E-PRO"              ),
            new(0x0A31                                  , 0, "PRIME X670-P"                 ),
            new(AsusBoardIDs.StrixX670EIAndB650EI       , 0, "STRIX B650E-I"                ),
            new(AsusBoardIDs.TufPrimeX670EAndStrixB650EE, 0, "STRIX B650E-E"                ),
            new(0x0A32                                  , 0, "STRIX B650"                   ),
            new(0x0A32                                  , 0, "ProArt B650"                  ),
            new(0x0A2F                                  , 0, "B650M"                        ),
            new(0x0A30                                  , 0, "B650"                         ),
            new(0x0A30                                  , 0, "A620"                         ),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channel for VRM.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiVrmOnlyTemperatureTable                   =
        {
            new(0x33, "VRM"),
        };

        /// <summary>
        /// Stores the ASUS EC VRM temperature channel at register <c>0x3E</c>.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiVrmAt3ETemperatureTable                   =
        {
            new(0x3E, "VRM"),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for high-end Z690 boards.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiZ690HighEndTemperatureTable               =
        {
            new(0x3E, "VRM"      ),
            new(0x3D, "T_Sensor1"),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the Z890 Extreme layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiZ890ExtremeTemperatureTable               =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x0C, "T_Sensor"       , 1),
            new(0x03, "DIMM.2 Sensor 1", 1),
            new(0x04, "DIMM.2 Sensor 2", 1),
            new(0x02, "WB"             , 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the Z890 Apex layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiZ890ApexTemperatureTable                  =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x0C, "T_Sensor"       , 1),
            new(0x03, "DIMM.2 Sensor 1", 1),
            new(0x04, "DIMM.2 Sensor 2", 1),
            new(0x0D, "DIMM Thermistor", 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for Z890 boards with one T_SENSOR header.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiZ890SingleTSensorTemperatureTable         =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x0C, "T_Sensor", 1),
        };

        /// <summary>
        /// Stores the paged ASUS EC temperature channels for Z890 boards with one T_SENSOR header.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiZ890PageOnlySingleTSensorTemperatureTable =
        {
            default,
            default,
            default,
            default,
            default,
            default,
            new(0x0C, "T_Sensor", 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the Z890 Strix-I layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiZ890StrixITemperatureTable                =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x0C, "T_Sensor", 1),
            default,
            default,
            new(0x0D, "DIMM Thermistor", 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the Z890 Ace layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiZ890AceTemperatureTable                   =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x11, "Chipset" , 1),
            new(0x0C, "T_Sensor", 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the shared X670 layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiX670TemperatureTable                      =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x00, "Water In T Sensor" , 1),
            new(0x01, "Water Out T Sensor", 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the X670 Extreme layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiX670ExtremeTemperatureTable               =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x00, "Water In T Sensor" , 1),
            new(0x01, "Water Out T Sensor", 1),
            new(0x02, "WB"                , 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the TRX50 layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiTrx50TemperatureTable                     =
        {
            new(0x34, "VRM1"),
            new(0x33, "VRM2"),
            default,
            default,
            default,
            default,
            new(0x08, "T_Sensor", 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the WRX90 layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiWrx90TemperatureTable                     =
        {
            new(0x34, "VRM1"),
            new(0x33, "VRM2"),
            default,
            default,
            default,
            default,
            new(0x08, "T_Sensor"      , 1),
            new(0x0E, "USB Thermistor", 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the X870 Apex layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiX870ApexTemperatureTable                  =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x0C, "DIMM.2 Sensor 1", 1),
            new(0x0D, "DIMM.2 Sensor 2", 1),
            new(0x07, "DIMM Thermistor", 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the X870 Extreme layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiX870ExtremeTemperatureTable               =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x0C, "DIMM.2 Sensor 1", 1),
            new(0x0D, "DIMM.2 Sensor 2", 1),
        };

        /// <summary>
        /// Stores the ASUS EC temperature channels for the B850-I layout.
        /// </summary>
        private static readonly AsusWmiTemperatureEntry[] s_asusWmiB850ITemperatureTable                     =
        {
            new(0x33, "VRM"),
            default,
            default,
            default,
            default,
            default,
            new(0x07, "DIMM Thermistor", 1),
        };

        /// <summary>
        /// Stores the ASUS EC flow channels for the Z890 Extreme layout.
        /// </summary>
        private static readonly AsusWmiFlowEntry[]        s_asusWmiZ890ExtremeFlowTable                      =
        {
            new(0xBA, "WB Flow Rate", AsusWmiFlowScale),
        };

        /// <summary>
        /// Stores the ASUS EC flow-rate channel.
        /// </summary>
        private static readonly AsusWmiFlowEntry[]        s_asusWmiFlowRateTable                             =
        {
            new(0xBC, "Flow Rate", AsusWmiFlowScale),
        };

        /// <summary>
        /// Stores the ASUS EC flow-rate and water-block channels.
        /// </summary>
        private static readonly AsusWmiFlowEntry[]        s_asusWmiFlowRateWithWbTable                       =
        {
            new(0xBC, "Flow Rate"   , AsusWmiFlowScale),
            new(0xBE, "WB Flow Rate", AsusWmiFlowScale),
        };

        /// <summary>
        /// Stores the known profiles entries used by this component.
        /// </summary>
        private static readonly EmbeddedControllerProfile<AcpiEcDescriptor>[] s_profiles =
        {
            AsusNotebookProfile(),
            BoardProfile(
                "Alienware/ODM EC fan table",
                Array.Empty<string>(),
                new[] { "W840DI" },
                ScaledByteFan(0, "CPU Fan", 0x70, 45),
                ScaledByteFan(1, "GPU Fan", 0x72, 45)),
            BoardProfile(
                "HP 8740w EC fan table",
                new[] { "Hewlett-Packard", "HP" },
                new[] { "8740w" },
                StandardWordFan(0, "CPU Fan", 0xB2, 9000)),
            BoardProfile(
                "HP Envy 17 EC fan table",
                new[] { "Hewlett-Packard", "HP" },
                new[] { "Envy 17", "ENVY 17", "Pavilion dv6", "Pavilion dv7" },
                LittleEndianDivisorWordFan(0, "CPU", 0xB2, 480000)),
            BoardProfile(
                "HP Envy 15 EC fan table",
                new[] { "Hewlett-Packard", "HP" },
                new[] { "Envy 15", "ENVY 15" },
                LittleEndianDivisorWordFan(0, "CPU1", 0xB2, 480000),
                LittleEndianDivisorWordFan(1, "CPU2", 0xD2, 480000),
                ByteDivisorFan(2, "GPU", 0xBF, 480000)),
            BoardProfile(
                "HP business notebook EC fan table",
                new[] { "Hewlett-Packard", "HP" },
                new[] { "4230s", "4330s", "4331s", "4430s", "4431s", "4530s", "4730s", "8460p" },
                ByteDivisorFan(0, "Fan", 0x2E, 245760)),
            BoardProfile(
                "HP Omen EC fan table",
                new[] { "Hewlett-Packard", "HP" },
                new[] { "OMEN by HP", "Omen by HP" },
                StandardWordFan(0, "CPU Fan", 0xB2, 9000)),
            BoardProfile(
                "Acer notebook EC fan table",
                new[] { "Acer" },
                new[] { "Nitro AN515", "Predator G3-572" },
                StandardWordFan(0, "CPU Fan", 0x13, DirectFanMaximumRpm),
                StandardWordFan(1, "GPU Fan", 0x15, DirectFanMaximumRpm)),
            BoardProfile(
                "Nbook HX ACPI EC sensor table",
                Array.Empty<string>(),
                new[] { "EM_APX938_V2.0" },
                ByteTemperature (0, "CPU"   , 0x70),
                BigEndianWordFan(0, "Fan #1", 0x76, DirectFanMaximumRpm),
                BigEndianWordFan(1, "Fan #2", 0x79, DirectFanMaximumRpm)),
            BoardProfile(
                "MSI GT notebook EC fan table",
                new[] { "Micro-Star", "MSI" },
                new[] { "A13VK", "A13VM", "GT76", "GT77" },
                BigEndianDivisorWordFan(0, "Fan1 CPU", 0xC8, 478000, 0x29),
                BigEndianDivisorWordFan(1, "Fan2 GPU", 0xCA, 478000, 0x29),
                BigEndianDivisorWordFan(2, "Fan3 GPU", 0xCC, 478000, 0x29),
                BigEndianDivisorWordFan(3, "Fan4"    , 0xCE, 478000, 0x29)),
            BoardProfile(
                "MSI notebook EC fan table",
                new[] { "Micro-Star", "MSI" },
                new[]
                {
                    "GS65", "GS75", "GS76", "A10S", "A10U", "A11U", "B11U", "GE67", "GE76",
                    "B12U", "A12U", "A12MT", "A13U", "A13V", "WS65", "WS66", "WS75", "WS76", "A12M", "B12M",
                },
                BigEndianDivisorWordFan(0, "Fan1 CPU", 0xC8, 478000, 0x29),
                BigEndianDivisorWordFan(1, "Fan2 GPU", 0xCA, 478000, 0x29),
                BigEndianDivisorWordFan(2, "Fan3 GPU", 0xCC, 478000, 0x29)),
            BoardProfile(
                "EVGA SR-3 DARK EC fan table",
                new[] { "EVGA" },
                new[] { "SR-3 DARK" },
                StandardWordFan(0, "CPU1", 0xA0, DirectFanMaximumRpm),
                StandardWordFan(1, "CPU2", 0xA2, DirectFanMaximumRpm),
                StandardWordFan(2, "CHA" , 0xA4, DirectFanMaximumRpm),
                StandardWordFan(3, "PWR" , 0xA8, DirectFanMaximumRpm),
                StandardWordFan(4, "AUX" , 0xAA, DirectFanMaximumRpm),
                StandardWordFan(5, "SYS1", 0xA6, DirectFanMaximumRpm),
                StandardWordFan(6, "SYS2", 0xAC, DirectFanMaximumRpm),
                StandardWordFan(7, "SYS3", 0xAE, DirectFanMaximumRpm)),
            BoardProfile(
                "EVGA Z490/Z590 FTW EC fan table",
                new[] { "EVGA" },
                new[] { "Z490 FTW", "Z590 FTW" },
                StandardWordFan(0, "CPU1", 0xA0, DirectFanMaximumRpm),
                StandardWordFan(1, "CPU2", 0xA2, DirectFanMaximumRpm),
                StandardWordFan(2, "CHA" , 0xA4, DirectFanMaximumRpm),
                StandardWordFan(3, "SYS1", 0xA6, DirectFanMaximumRpm),
                StandardWordFan(4, "PWR" , 0xA8, DirectFanMaximumRpm),
                StandardWordFan(5, "AUX" , 0xAA, DirectFanMaximumRpm),
                StandardWordFan(6, "PUMP", 0xAC, DirectFanMaximumRpm),
                StandardWordFan(7, "SYS2", 0xAE, DirectFanMaximumRpm)),
            BoardProfile(
                "EVGA DARK/CLASSIFIED EC fan table",
                new[] { "EVGA" },
                new[] { "Z490 DARK", "Z590 DARK", "Z690 CLASS", "Z690 DARK", "Z790 CLASS", "Z790 DARK" },
                StandardWordFan(0, "CPU1" , 0xA0, DirectFanMaximumRpm),
                StandardWordFan(1, "CPU2" , 0xA2, DirectFanMaximumRpm),
                StandardWordFan(2, "CHA"  , 0xA4, DirectFanMaximumRpm),
                StandardWordFan(3, "SYS"  , 0xA6, DirectFanMaximumRpm),
                StandardWordFan(4, "PWR"  , 0xA8, DirectFanMaximumRpm),
                StandardWordFan(5, "AUX"  , 0xAA, DirectFanMaximumRpm),
                StandardWordFan(6, "PUMP1", 0xAC, DirectFanMaximumRpm),
                StandardWordFan(7, "PUMP2", 0xAE, DirectFanMaximumRpm)),
            BoardProfile(
                "EVGA X570 FTW/DARK EC fan table",
                new[] { "EVGA" },
                new[] { "X570 FTW", "X570 DARK" },
                StandardWordFan(0, "CPU1", 0xA0, DirectFanMaximumRpm),
                StandardWordFan(1, "CPU2", 0xA2, DirectFanMaximumRpm),
                StandardWordFan(2, "CHA" , 0xA4, DirectFanMaximumRpm),
                StandardWordFan(3, "SYS1", 0xA6, DirectFanMaximumRpm),
                StandardWordFan(4, "PWR" , 0xA8, DirectFanMaximumRpm),
                StandardWordFan(5, "AUX" , 0xAA, DirectFanMaximumRpm),
                StandardWordFan(6, "PUMP", 0xAC, DirectFanMaximumRpm),
                StandardWordFan(7, "SYS2", 0xAE, DirectFanMaximumRpm)),
            ClevoNotebookProfile(),
            RawChipProfile(
                "ASUS P7P55D ACPI EC sensor table",
                ProfileAsusP7P55D,
                BigEndianWordFan(0, "Chassis1", 0x5A, ushort.MaxValue),
                BigEndianWordFan(1, "CPU"     , 0x5C, ushort.MaxValue),
                BigEndianWordFan(2, "Power"   , 0x5E, ushort.MaxValue),
                BigEndianWordFan(3, "Chassis2", 0x60, ushort.MaxValue),
                BigEndianWordFan(4, "Chassis3", 0x62, ushort.MaxValue),
                ByteTemperatureWithHalfFlag(0, "CPU", 0x55, 0x56),
                ByteTemperature(1, "Motherboard", 0x57, byte.MaxValue, 0),
                ScaledByteVoltage(0, "Vcore", 0x64, AsusP7P55DVcoreVoltageScaleMilli),
                ScaledByteVoltage(1, "+3.3V", 0x65, AsusP7P55DPlus33VoltageScaleMilli),
                ScaledByteVoltage(2, "+5V"  , 0x66, AsusP7P55DPlus5VoltageScaleMilli),
                ScaledByteVoltage(3, "+12V" , 0x67, AsusP7P55DPlus12VoltageScaleMilli),
                ByteWithLowBitsVoltage(4, "PCH Core", 0x3A, 0x39),
                ByteWithLowBitsVoltage(5, "IMC"     , 0x3C, 0x3B),
                ByteWithLowBitsVoltage(6, "CPU PLL" , 0x3E, 0x3D),
                ByteWithLowBitsVoltage(7, "DIMM"    , 0x42, 0x41)),
            RawChipProfile(
                "ASUS WMI ACPI EC platform sensor table",
                ProfileAsusWmi,
                AsusWmiByteTemperature(0),
                AsusWmiByteTemperature(1),
                AsusWmiByteTemperature(2),
                AsusWmiByteTemperature(3),
                AsusWmiByteTemperature(4),
                AsusWmiByteTemperature(5),
                AsusWmiByteTemperature(6),
                AsusWmiByteTemperature(7),
                AsusWmiByteTemperature(8),
                AsusWmiByteTemperature(9),
                AsusWmiFlow(0),
                AsusWmiFlow(1)),
            RawChipProfile(
                "ACPI EC BIOS mailbox temperature and word fan table",
                ProfileBiosMailboxTemperatureAndFan,
                BiosMailboxByteTemperature(0),
                BiosMailboxByteTemperature(1),
                BiosMailboxByteTemperature(2),
                BiosMailboxByteTemperature(3),
                BiosMailboxByteTemperature(4),
                BiosMailboxByteTemperature(5),
                BiosMailboxByteTemperature(6),
                BiosMailboxByteTemperature(7),
                BiosMailboxByteTemperature(8),
                BiosMailboxByteTemperature(9),
                BiosMailboxWordFan(0, "CPU Fan" ),
                BiosMailboxWordFan(1, "GPU1 Fan"),
                BiosMailboxWordFan(2, "GPU2 Fan")),
            RawChipProfile(
                "ACPI EC BIOS mailbox temperature and divisor-based fan table",
                ProfileBiosMailboxTemperatureAndDivisorFan,
                BiosMailboxByteTemperature(0),
                BiosMailboxByteTemperature(1),
                BiosMailboxByteTemperature(2),
                BiosMailboxByteTemperature(3),
                BiosMailboxByteTemperature(4),
                BiosMailboxByteTemperature(5),
                BiosMailboxByteTemperature(6),
                BiosMailboxByteTemperature(7),
                BiosMailboxByteTemperature(8),
                BiosMailboxByteTemperature(9),
                BiosMailboxDivisorFan(0, "Fan 1"),
                BiosMailboxDivisorFan(1, "Fan 2"),
                BiosMailboxDivisorFan(2, "Fan 3")),
            RawChipProfile(
                "ACPI EC BIOS mailbox word fan table",
                ProfileBiosMailboxFan,
                BiosMailboxWordFan(0, "CPU Fan" ),
                BiosMailboxWordFan(1, "GPU1 Fan"),
                BiosMailboxWordFan(2, "GPU2 Fan")),
            RawChipProfile(
                "ACPI EC BIOS mailbox preset fan table",
                ProfileBiosMailboxPreset,
                BiosMailboxWordFan(0, "Fan 1"),
                BiosMailboxWordFan(1, "Fan 2"),
                BiosMailboxWordFan(2, "Fan 3"),
                BiosMailboxWordFan(3, "Fan 4")),
            RawChipProfile(
                "Dell/Alienware ACPI EC SMI sensor table",
                ProfileDellAlienwareSmi,
                SmiWordPower("AC Adapter Rating"),
                SmiWordFan(0, "CPU Fan"         ),
                SmiWordFan(1, "Mainboard Fan"   ),
                SmiWordFan(2, "GPU Fan"         ),
                SmiWordFan(3, "Power Supply Fan"),
                SmiWordFan(4, "Chipset Fan"     ),
                SmiWordFan(5, "Memory Fan"      ),
                SmiWordFan(6, "PCI Fan"         ),
                SmiWordFan(7, "HDD Fan"         ),
                SmiByteTemperature(0),
                SmiByteTemperature(1),
                SmiByteTemperature(2),
                SmiByteTemperature(3),
                SmiByteTemperature(4),
                SmiByteTemperature(5),
                SmiByteTemperature(6),
                SmiByteTemperature(7)),
            RawChipProfile(
                "HP EliteBook 8740w ACPI EC temperature table",
                ProfileHpEliteBook8740W,
                ByteTemperature(0, "Temp0", 0x26, byte.MaxValue, 0),
                LittleEndianDeciKelvinTemperature(1, "Battery", 0xE0)),
            RawChipProfile(
                "Toshiba TVALZ ACPI EC fan table",
                ProfileToshibaTvalz,
                ToshibaTvalzFan(0),
                ToshibaTvalzFan(1)),
            RawChipProfile<AcpiEcDescriptor>(
                "HP Z440 Workstation ACPI EC firmware sensor table",
                ProfileHpZ440Workstation),
            RawChipProfile(
                "AXIS S22 ACPI EC port mailbox sensor table",
                ProfileAxisS22,
                PortMailboxWordFan(0, "Fan1", 0x010030),
                PortMailboxWordFan(1, "Fan2", 0x010032),
                PortMailboxWordFan(2, "Fan3", 0x010034),
                PortMailboxWordFan(3, "Fan4", 0x010036),
                PortMailboxWordTemperature(0, "M.2 Temperature", 0x010044),
                PortMailboxWordTemperature(1, "PCH Temperature", 0x010046),
                PortMailboxByteVoltage(0, "VCC Core", 0x010024, AsusPortMailboxVoltageReferenceMilli),
                PortMailboxByteVoltage(1, "+12V"    , 0x010025, AsusPortMailboxVoltage12VScaleMilli ),
                PortMailboxByteVoltage(2, "+5V"     , 0x010026, AsusPortMailboxVoltage5VScaleMilli  ),
                PortMailboxByteVoltage(3, "+3.3V"   , 0x010027, AsusPortMailboxVoltage33VScaleMilli ),
                PortMailboxByteVoltage(4, "VDD2"    , 0x010028, AsusPortMailboxVoltageReferenceMilli)),
            RawChipProfile(
                "Gigabyte/AORUS ACPI EC Intel MMIO mailbox fan table",
                ProfileGigabyteAorusIntelMmioMailbox,
                ExcludedOnProducts(MmioWordFan(0, "System 7 Pump", 0x000C0A, EmbeddedControllerMmioReadKind.IntelPciBar), "Z890", "W790 AI"),
                ExcludedOnProducts(MmioWordFan(1, "System 8 Pump", 0x000C0C, EmbeddedControllerMmioReadKind.IntelPciBar), "Z890", "W790 AI"),
                AvailableOnProducts(MmioWordFan(0, "System 7 Pump", 0x000C10, EmbeddedControllerMmioReadKind.IntelPciBar), "Z890"),
                AvailableOnProducts(MmioWordFan(1, "System 8 Pump", 0x000C12, EmbeddedControllerMmioReadKind.IntelPciBar), "Z890"),
                AvailableOnProducts(MmioWordFan(2, "DDR Fan" , 0x000C14, EmbeddedControllerMmioReadKind.IntelPciBar), "Z890"),
                AvailableOnProducts(MmioWordFan(0, "VRM_FAN1", 0x000C10, EmbeddedControllerMmioReadKind.IntelPciBar), "W790 AI"),
                AvailableOnProducts(MmioWordFan(1, "VRM_FAN2", 0x000C12, EmbeddedControllerMmioReadKind.IntelPciBar), "W790 AI"),
                AvailableOnProducts(IntelCs1Gir1WaterLeakStatus(), "WATERFORCE", "XTREME WB")),
            RawChipProfile(
                "Gigabyte/AORUS ACPI EC AMD MMIO mailbox fan table",
                ProfileGigabyteAorusAmdMmioMailbox,
                ExcludedOnProducts(MmioWordFan(0, "System 7 Pump", 0x010C0A, EmbeddedControllerMmioReadKind.AmdPciConfigRange), "X870"),
                ExcludedOnProducts(MmioWordFan(1, "System 8 Pump", 0x010C0C, EmbeddedControllerMmioReadKind.AmdPciConfigRange), "X870"),
                AvailableOnProducts(MmioWordFan(0, "System 7 Pump", 0x010C10, EmbeddedControllerMmioReadKind.AmdPciConfigRange), "X870"),
                AvailableOnProducts(MmioWordFan(1, "System 8 Pump", 0x010C12, EmbeddedControllerMmioReadKind.AmdPciConfigRange), "X870"),
                AvailableOnProducts(MmioWordFan(2, "DDR Fan", 0x010C14, EmbeddedControllerMmioReadKind.AmdPciConfigRange), "X870E AORUS XTREME"),
                AvailableOnProducts(MmioWordFan(3, "M.2 Fan", 0x010C16, EmbeddedControllerMmioReadKind.AmdPciConfigRange), "X870E AORUS XTREME")),
            RawChipProfile(
                "Gigabyte/AORUS ACPI EC ITE H2RAM mailbox fan table",
                ProfileGigabyteAorusIteH2RamMailbox,
                ExcludedOnProducts(MmioWordFan(0, "System 7 Pump", 0x000C0A, EmbeddedControllerMmioReadKind.IteH2Ram), "Z890", "X870"),
                ExcludedOnProducts(MmioWordFan(1, "System 8 Pump", 0x000C0C, EmbeddedControllerMmioReadKind.IteH2Ram), "Z890", "X870"),
                AvailableOnProducts(MmioWordFan(0, "System 7 Pump", 0x000C10, EmbeddedControllerMmioReadKind.IteH2Ram), "Z890", "X870"),
                AvailableOnProducts(MmioWordFan(1, "System 8 Pump", 0x000C12, EmbeddedControllerMmioReadKind.IteH2Ram), "Z890", "X870")),
            RawChipProfile(
                "Gigabyte ACPI EC mailbox fan table",
                ProfileGigabyteEcMailboxFan,
                GigabyteEcMailboxWordFan(0, "System 7 Pump", 0x0C0A),
                GigabyteEcMailboxWordFan(1, "System 8 Pump", 0x0C0C)),
            RawChipProfile(
                "Gigabyte ACPI EC mailbox sensor table",
                ProfileGigabyteEcMailboxSensor,
                GigabyteEcMailboxByteTemperature(0, "PCIEX4"  , 0x0908),
                GigabyteEcMailboxByteTemperature(1, "EC_TEMP2", 0x0909),
                GigabyteEcMailboxByteTemperature(2, "System2" , 0x090A),
                GigabyteEcMailboxWordFan(0, "System5/Pump1", 0x0916),
                GigabyteEcMailboxWordFan(1, "System6/Pump2", 0x0918),
                GigabyteEcMailboxWordFan(2, "System4"      , 0x091A),
                GigabyteEcMailboxWordFan(3, "System 7 Pump", 0x0C0A),
                GigabyteEcMailboxWordFan(4, "System 8 Pump", 0x0C0C)),
            RawChipProfile(
                "EVGA Z390 DARK/Z490 FTW/Z490 DARK ACPI EC sensor table",
                new[] { ProfileEvgaZ390Dark, ProfileEvgaZ490Ftw, ProfileEvgaZ490Dark },
                CombineDescriptors(EvgaStandardFanTable(), EvgaPrimaryTemperatureTable(), EvgaIntelVoltageTable())),
            RawChipProfile(
                "EVGA SR-3 DARK ACPI EC sensor table",
                ProfileEvgaSr3Dark,
                CombineDescriptors(EvgaStandardFanTable(), EvgaPrimaryTemperatureTable(3), EvgaSr3DarkVoltageTable())),
            RawChipProfile(
                "EVGA Z590 FTW ACPI EC sensor table",
                ProfileEvgaZ590Ftw,
                CombineDescriptors(EvgaPumpFanTable(), EvgaPrimaryTemperatureTable(), EvgaZ590FtwVoltageTable())),
            RawChipProfile(
                "EVGA X570 FTW/DARK ACPI EC sensor table",
                new[] { ProfileEvgaX570Ftw, ProfileEvgaX570Dark },
                CombineDescriptors(EvgaPumpFanTable(), EvgaPrimaryTemperatureTable(), EvgaAmdVoltageTable())),
            RawChipProfile(
                "EVGA Z590 DARK ACPI EC sensor table",
                ProfileEvgaZ590Dark,
                CombineDescriptors(EvgaDualPumpFanTable(), EvgaPrimaryTemperatureTable(), EvgaZ590DarkVoltageTable())),
            RawChipProfile(
                "EVGA Z690 CLASSIFIED/DARK ACPI EC sensor table",
                new[] { ProfileEvgaZ690Classified, ProfileEvgaZ690Dark },
                CombineDescriptors(EvgaDualPumpFanTable(), EvgaPrimaryTemperatureTable(), EvgaHighEndVoltageTable())),
            RawChipProfile(
                "EVGA Z790 CLASSIFIED/DARK ACPI EC sensor table",
                new[] { ProfileEvgaZ790Classified, ProfileEvgaZ790Dark },
                CombineDescriptors(EvgaDualPumpFanTable(), EvgaHighEndTemperatureTable(), EvgaHighEndVoltageTable())),
            RawChipProfile(
                "Intel NUC Kaby Lake-Y ACPI EC cached-firmware sensor table",
                ProfileIntelNucKabyLakeY,
                CombineDescriptors(IntelNucKabyLakeYFanTable(), IntelNucKabyLakeYTemperatureTable(), IntelNucKabyLakeYVoltageTable())),
            RawChipProfile(
                "Intel NUC6 CAY ACPI EC cached-firmware sensor table",
                ProfileIntelNuc6Cay,
                CombineDescriptors(IntelNucSharedFanTable(), IntelNuc6CayTemperatureTable(), IntelNuc6CayVoltageTable())),
            RawChipProfile(
                "Intel NUC7 BN ACPI EC cached-firmware sensor table",
                ProfileIntelNuc7Bn,
                CombineDescriptors(IntelNucSharedFanTable(), IntelNuc7BnTemperatureTable(), IntelNuc7BnVoltageTable())),
            RawChipProfile(
                "Intel NUC 8 Home ACPI EC cached-firmware sensor table",
                ProfileIntelNuc8Home,
                CombineDescriptors(IntelNucHomeBusinessMainstreamGFanTable(), IntelNuc8HomeTemperatureTable(), IntelNuc8HomeVoltageTable())),
            RawChipProfile(
                "Intel NUC 8 Hades Canyon ACPI EC cached-firmware sensor table",
                ProfileIntelNuc8HadesCanyon,
                CombineDescriptors(IntelNuc8HadesCanyonFanTable(), IntelNuc8HadesCanyonTemperatureTable(), IntelNuc8HadesCanyonVoltageTable())),
            RawChipProfile(
                "Intel NUC 7 Business ACPI EC cached-firmware sensor table",
                ProfileIntelNuc7Business,
                CombineDescriptors(IntelNucHomeBusinessMainstreamGFanTable(), IntelNuc8HomeTemperatureTable(), IntelNuc8HomeVoltageTable())),
            RawChipProfile(
                "Intel NUC 7 Essential ACPI EC cached-firmware sensor table",
                ProfileIntelNuc7Essential,
                CombineDescriptors(IntelNucSharedFanTable(), IntelNuc7EssentialTemperatureTable(), IntelNuc7EssentialVoltageTable())),
            RawChipProfile(
                "Intel NUC 8 BE ACPI EC cached-firmware sensor table",
                ProfileIntelNuc8Be,
                CombineDescriptors(IntelNucSharedFanTable(), IntelNuc8BeTemperatureTable(), IntelNuc8BeVoltageTable())),
            RawChipProfile(
                "Intel NUC cached-firmware sensor table with three fan channels",
                ProfileIntelNucThreeFanLayout,
                CombineDescriptors(IntelNucThreeFanLayoutFanTable(), IntelNucThreeFanLayoutTemperatureTable(), IntelNucThreeFanLayoutVoltageTable())),
            RawChipProfile(
                "Intel NUC cached-firmware sensor table with six fan channels",
                ProfileIntelNucSixFanLayout,
                CombineDescriptors(IntelNucSixFanLayoutFanTable(), IntelNucSixFanLayoutTemperatureTable(), IntelNucSixFanLayoutVoltageTable())),
            RawChipProfile(
                "Intel NUC 8 Mainstream-G ACPI EC cached-firmware sensor table",
                ProfileIntelNuc8MainstreamG,
                CombineDescriptors(IntelNucHomeBusinessMainstreamGFanTable(), IntelNuc8MainstreamGTemperatureTable(), IntelNuc8MainstreamGVoltageTable())),
            RawChipProfile(
                "Compal notebook ACPI EC sensor table",
                ProfileCompalNotebook,
                false,
                AvailableOnProducts(
                    IndexedByteFan(0, "CPU", 0x81),
                    "ISRAA", "IALAA", "BCL50", "EDL71", "HDL75", "HDL76",
                    "IBL80", "NAP00", "NAP10", "PAP00", "PALB0", "QBLB0", "VAR00", "PAR00", "QBR00", "VAS00",
                    "ZAP00", "AAP01", "BAP00", "BAP01", "AAP10", "AAP11", "BAP10", "BAP11", "DDR51", "VAS10",
                    "PAR10", "QBR10"),
                AvailableOnProducts(
                    IndexedByteFan(1, "GPU1", 0x82),
                    "QBLB0", "VAR00", "PAR00", "QBR00", "VAS00", "ZAP00", "AAP01", "BAP00", "BAP01", "AAP10",
                    "AAP11", "BAP10", "BAP11", "DDR51", "PAR10", "QBR10", "VAS10"),
                AvailableOnProducts(IndexedByteFan(2, "GPU2", 0x83), "PAR10", "QBR10"),
                ExcludedOnProducts(
                    ByteTemperature(0, "CPU", 0xB0, byte.MaxValue, 0),
                    "PAP00", "PALB0", "VAS00", "VAS10", "ZAP00", "AAP10"),
                AvailableOnProducts(
                    ByteTemperature(1, "CPU Local", 0xB1, byte.MaxValue, 0),
                    "IBL80", "ISRAA", "IALAA", "NAP10"),
                AvailableOnProducts(
                    ByteTemperature(2, "Temp2", 0xB2, byte.MaxValue, 0),
                    "ISRAA", "PAR00", "NAP10", "QIQYX", "VIQYX"),
                AvailableOnProducts(
                    ByteTemperature(3, "Temp3", 0xB3, byte.MaxValue, 0),
                    "NAP10", "IALAA", "QIQYX", "VIQYX"),
                AvailableOnProducts(
                    ByteTemperature(4, "GPU", 0xB4, byte.MaxValue, 0),
                    "IBL80", "NAP10", "QBLB0", "VAR00", "PAR00", "QBR00", "VAS00", "PAR10", "QBR10", "VAS10",
                    "QIQYX", "VIQYX"),
                AvailableOnProducts(
                    ByteTemperature(5, "GPU2", 0xB5, byte.MaxValue, 0),
                    "QBR00", "VAS00", "PAR10", "QBR10", "VAS10", "QIQYX", "VIQYX"),
                AvailableOnProducts(ByteTemperature(6, "Northbridge", 0xB6, byte.MaxValue, 0), "IBL80", "QIQYX", "VIQYX")),
            RawChipProfile(
                "Compal/Lenovo notebook ACPI EC sensor table",
                ProfileCompalLenovoNotebook,
                StandardWordFan(0, "CPU", 0x84, 10000),
                ByteTemperature(0, "CPU", 0x78, CompalTemperatureMaximumRaw, 1),
                ExcludedOnVendors(ByteTemperature(1, "APS"        , 0x79, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(2, "PCMCIA"     , 0x7A, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(3, "GPU"        , 0x7B, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(4, "Battery"    , 0x7C, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(5, "Temp6"      , 0x7D, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(6, "Battery2"   , 0x7E, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(7, "Temp8"      , 0x7F, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(8, "Northbridge", 0xC0, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(9, "MiniPCI"    , 0xC1, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(10, "PSU"       , 0xC2, CompalTemperatureMaximumRaw, 1), "LENOVO"),
                ExcludedOnVendors(ByteTemperature(11, "Temp12"    , 0xC3, CompalTemperatureMaximumRaw, 1), "LENOVO")),
            RawChipProfile(
                "Sony VAIO VGN ACPI EC temperature table",
                ProfileSonyVaioVgn,
                ByteTemperature(0, "CPU"      , 0xC1, AsusTableTemperatureMaximumRaw, 1, InvalidAsusTableTemperatureRaw),
                ByteTemperature(1, "Mainboard", 0xC9, AsusTableTemperatureMaximumRaw, 1, InvalidAsusTableTemperatureRaw)),
            RawChipProfile(
                "Sony VAIO VGN-Z ACPI EC temperature table",
                ProfileSonyVaioVgnZ,
                ByteTemperature(0, "CPU"        , 0x00, AsusTableTemperatureMaximumRaw, 1, InvalidAsusTableTemperatureRaw),
                ByteTemperature(1, "Motherboard", 0x01, AsusTableTemperatureMaximumRaw, 1, InvalidAsusTableTemperatureRaw),
                ByteTemperature(2, "Memory"     , 0x02, AsusTableTemperatureMaximumRaw, 1, InvalidAsusTableTemperatureRaw),
                ByteTemperature(3, "GPU"        , 0x03, AsusTableTemperatureMaximumRaw, 1, InvalidAsusTableTemperatureRaw)),
            RawChipProfile(
                "Sony VAIO VGN-F ACPI EC sensor table",
                ProfileSonyVaioVgnF,
                ByteTemperature(0, "CPU"      , 0x40, AsusTableTemperatureMaximumRaw, 1, InvalidAsusTableTemperatureRaw),
                ByteTemperature(1, "Mainboard", 0x42, AsusTableTemperatureMaximumRaw, 1, InvalidAsusTableTemperatureRaw),
                ByteTemperature(2, "Temp3"    , 0x44, AsusTableTemperatureMaximumRaw, 1, InvalidAsusTableTemperatureRaw),
                SmiWordFan(0, "CPU Fan"         ),
                SmiWordFan(1, "Mainboard Fan"   ),
                SmiWordFan(2, "GPU Fan"         ),
                SmiWordFan(3, "Power Supply Fan"),
                SmiWordFan(4, "Chipset Fan"     ),
                SmiWordFan(5, "Memory Fan"      ),
                SmiWordFan(6, "PCI Fan"         ),
                SmiWordFan(7, "HDD Fan"         )),
            RawChipProfile(
                "ACPI EC temperature and scaled fan table",
                ProfileScaledFanTemperature,
                ScaledByteFan(0, "CPU Fan", 0x70, 45),
                ScaledByteFan(1, "GPU Fan", 0x72, 45),
                ByteTemperature(0, "Temp1", 0xE5, byte.MaxValue, 0, InvalidAsusGSeriesTemperatureRaw),
                ByteTemperature(1, "Temp2", 0x7D, byte.MaxValue, 0, InvalidAsusGSeriesTemperatureRaw),
                ByteTemperature(2, "GPU0" , 0xD9, byte.MaxValue, 0, InvalidAsusGSeriesTemperatureRaw),
                ByteTemperature(3, "GPU1" , 0xDA, byte.MaxValue, 0, InvalidAsusGSeriesTemperatureRaw)),
            RawChipProfile(
                "HP Envy 17/Pavilion dv6/dv7 ACPI EC sensor table",
                ProfileHpEnvy17AndPavilionDv6Dv7,
                ByteTemperature(0, "Mainboard", 0x55, byte.MaxValue, 0),
                ByteTemperature(1, "GPU"      , 0x56, byte.MaxValue, 0),
                ByteTemperature(2, "CPU"      , 0x58, byte.MaxValue, 0),
                ByteTemperature(3, "PCH"      , 0x59, byte.MaxValue, 0),
                ByteTemperature(4, "MCH"      , 0x5A, byte.MaxValue, 0),
                LittleEndianDivisorWordFan(0, "CPU", 0xB2, 480000)),
            RawChipProfile(
                "HP Envy 15 ACPI EC sensor table",
                ProfileHpEnvy15,
                ByteTemperature(0, "CPU"        , 0x58, byte.MaxValue, 0),
                ByteTemperature(1, "Mainboard"  , 0x5E, byte.MaxValue, 0),
                ByteTemperature(2, "GPU"        , 0xB7, byte.MaxValue, 0),
                ByteTemperature(3, "Skin (DxP1)", 0xBC, byte.MaxValue, 0),
                ByteTemperature(4, "Skin (DxP2)", 0xBD, byte.MaxValue, 0),
                ByteTemperature(5, "Skin (DxP3)", 0xBE, byte.MaxValue, 0),
                LittleEndianDivisorWordFan(0, "CPU1", 0xB2, 480000),
                LittleEndianDivisorWordFan(1, "CPU2", 0xD2, 480000),
                ByteDivisorFan(2, "GPU", 0xBF, 480000)),
            RawChipProfile("HP business notebook ACPI EC fan table", ProfileHpBusinessNotebook, ByteDivisorFan (0, "Fan", 0x2E, 245760)),
            RawChipProfile("HP OMEN ACPI EC fan table", ProfileHpOmen, StandardWordFan(0, "CPU", 0xB2,   9000)),
            RawChipProfile(
                "MSI notebook ACPI EC single-fan sensor table",
                ProfileMsiNotebookSingleFan,
                ByteTemperature(0, "CPU"   , 0x68, AsusLowRangeTemperatureMaximumRaw, 0),
                ByteTemperature(1, "System", 0x80, AsusLowRangeTemperatureMaximumRaw, 0),
                BigEndianDivisorWordFan(0, "Fan1 CPU", 0xC8, 478000, 0x29)),
            RawChipProfile(
                "MSI notebook ACPI EC dual-fan sensor table",
                ProfileMsiNotebookDualFan,
                ByteTemperature(0, "CPU"   , 0x68, AsusLowRangeTemperatureMaximumRaw, 0),
                ByteTemperature(1, "System", 0x80, AsusLowRangeTemperatureMaximumRaw, 0),
                BigEndianDivisorWordFan(0, "Fan1 CPU", 0xCC, 478000, 0x29),
                BigEndianDivisorWordFan(1, "Fan2 GPU", 0xCA, 478000, 0x29)),
            RawChipProfile(
                "MSI notebook ACPI EC triple-fan sensor table",
                ProfileMsiNotebookTripleFan,
                ByteTemperature(0, "CPU"   , 0x68, AsusLowRangeTemperatureMaximumRaw, 0),
                ByteTemperature(1, "System", 0x80, AsusLowRangeTemperatureMaximumRaw, 0),
                BigEndianDivisorWordFan(0, "Fan1 CPU", 0xC8, 478000, 0x29),
                BigEndianDivisorWordFan(1, "Fan2 GPU", 0xCA, 478000, 0x29),
                BigEndianDivisorWordFan(2, "Fan3 GPU", 0xCC, 478000, 0x29)),
            RawChipProfile(
                "MSI GT notebook ACPI EC quad-fan sensor table",
                ProfileMsiGtNotebookQuadFan,
                ByteTemperature(0, "CPU"   , 0x68, AsusLowRangeTemperatureMaximumRaw, 0),
                ByteTemperature(1, "System", 0x80, AsusLowRangeTemperatureMaximumRaw, 0),
                BigEndianDivisorWordFan(0, "Fan1 CPU", 0xC8, 478000, 0x29),
                BigEndianDivisorWordFan(1, "Fan2 GPU", 0xCA, 478000, 0x29),
                BigEndianDivisorWordFan(2, "Fan3 GPU", 0xCC, 478000, 0x29),
                BigEndianDivisorWordFan(3, "Fan4"    , 0xCE, 478000, 0x29)),
            RawChipProfile(
                "Acer Nitro/Predator ACPI EC fan table",
                ProfileAcerNitroPredator,
                StandardWordFan(0, "CPU", 0x13, ushort.MaxValue),
                StandardWordFan(1, "GPU", 0x15, ushort.MaxValue)),
            RawChipProfile(
                "MAXSUN MS-iCraft Z890 ACPI EC sensor table",
                ProfileMaxsunMsICraftZ890,
                false,
                BigEndianWordFan(0, "System 2 Fan", 0x10, ushort.MaxValue),
                BigEndianWordFan(1, "System 3 Fan", 0x20, ushort.MaxValue),
                BigEndianWordFan(2, "System 4 Fan", 0x40, ushort.MaxValue),
                ByteTemperature(0, "CPU Temperature", 0x32, byte.MaxValue, 0),
                ByteTemperature(1, "MOS Temperature", 0x50, byte.MaxValue, 0),
                ByteVoltage(0, "CPU +1.8V" , 0x52),
                ByteVoltage(1, "CPU VNNAON", 0x54),
                ByteVoltage(2, "CPU VCCIO" , 0x55),
                ByteVoltage(3, "PCH +0.82V", 0x56)),
            RawChipProfile(
                "PC-Farm B660I/B760I/H770I ACPI EC sensor table",
                ProfilePcFarmB660IB760IH770I,
                false,
                BigEndianWordFan(0, "CPU Fan"   , 0x10, ushort.MaxValue),
                BigEndianWordFan(1, "System Fan", 0x20, ushort.MaxValue),
                ByteTemperature(0, "CPU Temperature"   , 0x32, byte.MaxValue, 0),
                ByteTemperature(1, "System Temperature", 0x50, byte.MaxValue, 0),
                ByteTemperature(2, "PCH Temperature", 0x51, byte.MaxValue, 0),
                ByteTemperature(3, "MOS Temperature", 0x52, byte.MaxValue, 0),
                ByteVoltage(0, "CPU Vcore", 0x53),
                ByteVoltage(1, "DDR"      , 0x54)),
            RawChipProfile(
                "Valve Steam Deck ACPI EC fan table",
                ProfileValveSteamDeck,
                StandardWordFan(0, "Fan", 0xB0, ushort.MaxValue)),
            new(
                "Compal EC indexed fan table",
                Array.Empty<uint>(),
                Array.Empty<string>(),
                new[] { "ISRAA", "IALAA", "BCL50", "EDL71", "HDL75", "HDL76" },
                new[]
                {
                    IndexedByteFan(0, "CPU", 0x81),
                }),
            new(
                "Compal EC indexed fan table",
                Array.Empty<uint>(),
                Array.Empty<string>(),
                new[]
                {
                    "IBL80", "NAP00", "NAP10", "PAP00", "PALB0", "QBLB0", "VAR00", "PAR00", "QBR00", "VAS00",
                    "ZAP00", "AAP01", "BAP00", "BAP01", "AAP10", "AAP11", "BAP10", "BAP11", "DDR51", "VAS10",
                },
                new[]
                {
                    IndexedByteFan(0, "CPU" , 0x81),
                    IndexedByteFan(1, "GPU1", 0x82),
                }),
            new(
                "Compal EC indexed fan table",
                Array.Empty<uint>(),
                Array.Empty<string>(),
                new[] { "PAR10", "QBR10" },
                new[]
                {
                    IndexedByteFan(0, "CPU" , 0x81),
                    IndexedByteFan(1, "GPU1", 0x82),
                    IndexedByteFan(2, "GPU2", 0x83),
                }),
        };

        /// <summary>
        /// Stores the known SMI fan availability by chip entries used by this component.
        /// </summary>
        private readonly Dictionary<uint, bool[]> _smiFanAvailabilityByChip = new();

        /// <summary>
        /// Stores the known SMI fan types by chip entries used by this component.
        /// </summary>
        private readonly Dictionary<uint, byte[]> _smiFanTypesByChip        = new();

        #endregion

        #region Public

        /// <inheritdoc/>
        public bool Supports(MainboardChipDevice chip)
        {
            return chip.Identity.Vendor == MainboardChipVendor.AcpiEmbeddedController
                && chip.Info.AccessKind == MainboardChipAccessKind.AcpiEc;
        }

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(IMainboardChipAccess access, MainboardChipDevice chip)
        {
            return Array.Empty<MainboardSensorReading>();
        }

        /// <summary>
        /// Reads sensors from the underlying device or platform.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns>The sensors entries read from the underlying device or platform.</returns>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip)
        {
            return ReadSensors(access, mainboard, chip, null);
        }

        /// <inheritdoc/>
        public IReadOnlyList<MainboardSensorReading> ReadSensors(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            EmbeddedControllerReaderOptions options)
        {
            // Resolve one profile before touching registers because its descriptors define both addressing and decoding.
            var profile = EmbeddedControllerProfileSelector.Find(
                mainboard,
                chip,
                options?.ProfileIDs,
                options?.SmiAccess,
                s_profiles);

            if (profile == null)
            {
                return Array.Empty<MainboardSensorReading>();
            }

            if (profile.MatchesProfileID(ProfileHpZ440Workstation))
            {
                profile = ResolveHpZ440Profile(access, options, chip, profile.Name);

                if (profile == null)
                {
                    return Array.Empty<MainboardSensorReading>();
                }
            }

            EnsureSmiFanMetadata(access, options, chip, profile);

            var readings           = new List<MainboardSensorReading>();
            var readDellFanPresets = profile.MatchesProfileID(ProfileDellAlienwareSmi);

            // Descriptor failures are isolated: optional channels and firmware-dependent registers commonly coexist in
            // the same profile.
            foreach (var descriptor in profile.Descriptors)
            {
                if (!DescriptorSupports(mainboard, descriptor))
                {
                    continue;
                }

                if (!TryReadDescriptor(access, options, mainboard, chip, descriptor, out var raw, out var value))
                {
                    continue;
                }

                var reading = new MainboardSensorReading
                {
                    ChipIndex   = chip.Index,
                    Vendor      = chip.Identity.Vendor,
                    Chip        = chip.Identity.Chip,
                    VendorName  = chip.Identity.VendorName,
                    ChipName    = chip.Identity.ChipName,
                    ProfileName = profile.Name,
                    BoardVendor = mainboard.Manufacturer,
                    BoardName   = mainboard.ProductName,
                    SensorType  = descriptor.SensorType,
                    SensorID    = descriptor.SensorID,
                    Name        = ResolveDescriptorName(access, options, mainboard, chip, descriptor),
                    Register    = descriptor.EncodedRegister,
                    RawValue    = raw,
                    Value       = value,
                    Unit        = descriptor.Unit,
                };

                readings.Add(reading);

                if (readDellFanPresets && descriptor.DecodeMode == AcpiEcDecodeMode.SmiWordFan)
                {
                    AddSmiFanPresetReadings(access, options, descriptor.Index, reading, readings);
                }
            }

            return readings;
        }

        #endregion

        #region Private

        /// <summary>
        /// Resolves descriptor name.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>The resolved descriptor name value.</returns>
        private string ResolveDescriptorName(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor)
        {
            // Several EC protocols publish the sensor type at runtime. Prefer that firmware-provided
            // identity before falling back to the static board-profile label.
            if (descriptor.DecodeMode == AcpiEcDecodeMode.SmiByteTemperature
             && TryReadSmiTemperatureType(access, options, descriptor.Index, out var temperatureType))
            {
                return GetSmiTemperatureName(temperatureType, descriptor.Index);
            }

            if (descriptor.DecodeMode == AcpiEcDecodeMode.SmiWordFan
             && TryGetSmiFanType(chip.Index, descriptor.Index, out var fanType))
            {
                return GetSmiFanName(mainboard, fanType, descriptor.Index, descriptor.Name);
            }

            if (IsIntelNucDynamicFanMode(descriptor.DecodeMode)
             && TryReadIntelNucFirmwareDynamicType(access, options, descriptor, out var dynamicFanType))
            {
                return GetIntelNucDynamicFanName(dynamicFanType);
            }

            if (IsIntelNucDynamicTemperatureMode(descriptor.DecodeMode)
             && TryReadIntelNucFirmwareDynamicType(access, options, descriptor, out var dynamicTemperatureType))
            {
                return GetIntelNucDynamicTemperatureName(descriptor.DecodeMode, dynamicTemperatureType);
            }

            if (IsIntelNucDynamicVoltageMode(descriptor.DecodeMode)
             && TryReadIntelNucFirmwareDynamicType(access, options, descriptor, out var dynamicVoltageType))
            {
                return GetIntelNucDynamicVoltageName(dynamicVoltageType);
            }

            if (descriptor.DecodeMode == AcpiEcDecodeMode.AsusWmiByteTemperature
             && TryGetAsusWmiTemperatureEntry(mainboard, descriptor.Index, out var temperatureEntry))
            {
                return temperatureEntry.Name;
            }

            if (descriptor.DecodeMode == AcpiEcDecodeMode.AsusWmiFlow
             && TryGetAsusWmiFlowEntry(mainboard, descriptor.Index, out var flowEntry))
            {
                return flowEntry.Name;
            }

            return descriptor.Name;
        }

        /// <summary>
        /// Retrieves SMI temperature name.
        /// </summary>
        /// <param name="temperatureType">The temperature type used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The requested SMI temperature name.</returns>
        private static string GetSmiTemperatureName(byte temperatureType, byte index)
        {
            // These numeric types are firmware protocol values rather than indices into the descriptor list.
            switch (temperatureType)
            {
                case 0:
                    return "CPU";
                case 1:
                    return "GPU";
                case 2:
                    return "SODIMM";
                case 3:
                    return SensorNameTranslation.GetText(SensorNameKey.Other);
                case 4:
                    return SensorNameTranslation.GetText(SensorNameKey.Ambient);
                case 5:
                    return "HDD";
                case 6:
                    return SensorNameTranslation.GetText(SensorNameKey.CpuInternal);
                case 7:
                    return "SODIMM2";
                case 8:
                    return SensorNameTranslation.GetText(SensorNameKey.Chipset);
                case 9:
                    return SensorNameTranslation.GetText(SensorNameKey.Charger);
                case 10:
                    return SensorNameTranslation.GetText(SensorNameKey.Backlight);
                case 11:
                    return SensorNameTranslation.GetText(SensorNameKey.Memory);
                default:
                    return SensorNameTranslation.GetText(SensorNameKey.TemperatureNumber, index);
            }
        }

        /// <summary>
        /// Retrieves SMI fan name.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="fanType">The fan type used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="fallbackName">The fallback name used by the operation.</param>
        /// <returns>The requested SMI fan name.</returns>
        private static string GetSmiFanName(MainboardIdentity mainboard, byte fanType, byte index, string fallbackName)
        {
            // SMI fan codes overlap between vendors, so platform identity and channel index refine the firmware label.
            var type = (byte)(fanType & SmiFanTypeMask);
            var isAlienwareAurora = mainboard.ProductName.ContainsAny(StringComparison.OrdinalIgnoreCase, "Alienware Aurora");
            string name;

            switch (type)
            {
                case 0:
                {
                    name = "CPU";
                } break;
                case 1:
                {
                    name = isAlienwareAurora
                        ? SensorNameTranslation.GetText(SensorNameKey.TopFan)
                        : SensorNameTranslation.GetText(SensorNameKey.Motherboard);
                } break;
                case 2:
                {
                    name = isAlienwareAurora ? SensorNameTranslation.GetText(SensorNameKey.FrontFan) : "GPU";
                } break;
                case 3:
                {
                    name = "PSU";
                } break;
                case 4:
                {
                    name = SensorNameTranslation.GetText(SensorNameKey.Chipset);
                } break;
                case 5:
                {
                    name = SensorNameTranslation.GetText(SensorNameKey.Memory);
                } break;
                case 6:
                {
                    name = "PCI";
                } break;
                case 7:
                {
                    name = "HDD";
                } break;
                case 15:
                {
                    name = SensorNameTranslation.GetText(SensorNameKey.Other);
                } break;
                default:
                {
                    name = string.IsNullOrWhiteSpace(fallbackName)
                        ? SensorNameTranslation.GetText(SensorNameKey.FanNumber, index)
                        : fallbackName;
                } break;
            }

            return (fanType & SmiFanDockingFlag) != 0
                 ? SensorNameTranslation.GetText(SensorNameKey.DockingFormat, name)
                 : name;
        }

        /// <summary>
        /// Checks whether the decode mode represents a dynamic Intel NUC fan channel.
        /// </summary>
        /// <param name="decodeMode">The decode mode used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIntelNucDynamicFanMode(AcpiEcDecodeMode decodeMode)
        {
            return decodeMode == AcpiEcDecodeMode.IntelNucElmDynamicFan
                || decodeMode == AcpiEcDecodeMode.IntelNucDynamicFan;
        }

        /// <summary>
        /// Checks whether the decode mode represents a dynamic Intel NUC temperature channel.
        /// </summary>
        /// <param name="decodeMode">The decode mode used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIntelNucDynamicTemperatureMode(AcpiEcDecodeMode decodeMode)
        {
            return decodeMode == AcpiEcDecodeMode.IntelNucElmDynamicTemperature
                || decodeMode == AcpiEcDecodeMode.IntelNucDynamicTemperature;
        }

        /// <summary>
        /// Checks whether the decode mode represents a dynamic Intel NUC voltage channel.
        /// </summary>
        /// <param name="decodeMode">The decode mode used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsIntelNucDynamicVoltageMode(AcpiEcDecodeMode decodeMode)
        {
            return decodeMode == AcpiEcDecodeMode.IntelNucElmDynamicVoltage
                || decodeMode == AcpiEcDecodeMode.IntelNucDynamicVoltage;
        }

        /// <summary>
        /// Selects the Intel NUC firmware signatures for the decode mode.
        /// </summary>
        /// <param name="decodeMode">The decode mode used by the operation.</param>
        /// <returns>The firmware signatures.</returns>
        private static IReadOnlyList<string> GetIntelNucFirmwareSignatures(AcpiEcDecodeMode decodeMode)
        {
            return decodeMode == AcpiEcDecodeMode.IntelNucDynamicFan
                || decodeMode == AcpiEcDecodeMode.IntelNucDynamicTemperature
                || decodeMode == AcpiEcDecodeMode.IntelNucDynamicVoltage
                || decodeMode == AcpiEcDecodeMode.IntelNucSignedByteTemperature
                 ? s_intelNucSignatures
                 : s_intelNucElmSignatures;
        }

        /// <summary>
        /// Gets the display name for an Intel NUC fan channel type.
        /// </summary>
        /// <param name="fanType">The fan type used by the operation.</param>
        /// <returns>The fan name.</returns>
        private static string GetIntelNucDynamicFanName(byte fanType)
        {
            // Map the firmware channel type to its sensor name.
            switch (fanType)
            {
                case 1:
                    return SensorNameTranslation.GetText(SensorNameKey.CpuFan);
                case 2:
                    return SensorNameTranslation.GetText(SensorNameKey.DiscreteGpuFan);
                case 3:
                    return SensorNameTranslation.GetText(SensorNameKey.SystemFanNumber, 1);
                case 4:
                    return SensorNameTranslation.GetText(SensorNameKey.SystemFanNumber, 2);
                case 5:
                    return SensorNameTranslation.GetText(SensorNameKey.LiquidCoolerPump);
                case 6:
                    return SensorNameTranslation.GetText(SensorNameKey.ThermalSolutionFan);
                case 7:
                    return SensorNameTranslation.GetText(SensorNameKey.CpuFanNumber, 2);
                default:
                    return FormatUnknownType(fanType);
            }
        }

        /// <summary>
        /// Gets the display name for an Intel NUC temperature channel type.
        /// </summary>
        /// <param name="decodeMode">The decode mode used by the operation.</param>
        /// <param name="temperatureType">The temperature type used by the operation.</param>
        /// <returns>The temperature name.</returns>
        private static string GetIntelNucDynamicTemperatureName(AcpiEcDecodeMode decodeMode, byte temperatureType)
        {
            // Select the label for the channel type and controller variant.
            if (decodeMode == AcpiEcDecodeMode.IntelNucDynamicTemperature)
            {
                switch (temperatureType)
                {
                    case 1:

                        return SensorNameTranslation.GetText(SensorNameKey.InternalAmbient);
                    case 2:

                        return SensorNameTranslation.GetText(SensorNameKey.CpuVrm);
                    case 3:

                        return SensorNameTranslation.GetText(SensorNameKey.DiscreteGpuVrm);
                    case 4:

                        return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientM2);
                    case 5:

                        return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientM2SlotFormat, 3);
                    case 6:

                        return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientMemory);
                    case 8:

                        return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientFanAirVent);
                    case 9:

                        return SensorNameTranslation.GetText(SensorNameKey.BaseboardAmbient);
                    case 10:

                        return SensorNameTranslation.GetText(SensorNameKey.Motherboard);
                    default:

                        return FormatUnknownType(temperatureType);
                }
            }

            switch (temperatureType)
            {
                case 1:
                    return SensorNameTranslation.GetText(SensorNameKey.InternalAmbient);
                case 2:
                    return SensorNameTranslation.GetText(SensorNameKey.CpuVrm);
                case 3:
                    return SensorNameTranslation.GetText(SensorNameKey.DiscreteGpuVrm);
                case 4:
                    return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientM2SlotFormat, 1);
                case 6:
                    return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientMemory);
                case 8:
                    return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientFanAirVent);
                case 9:
                    return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientM2SlotFormat, 2);
                case 0x10:
                    return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientM2SlotFormat, 3);
                case 0x11:
                    return SensorNameTranslation.GetText(SensorNameKey.MotherboardAmbientM2SlotFormat, 4);
                default:
                    return FormatUnknownType(temperatureType);
            }
        }

        /// <summary>
        /// Gets the display name for an Intel NUC voltage channel type.
        /// </summary>
        /// <param name="voltageType">The voltage type used by the operation.</param>
        /// <returns>The voltage name.</returns>
        private static string GetIntelNucDynamicVoltageName(byte voltageType)
        {
            // The voltage type map is defined by the firmware and is intentionally sparse.
            switch (voltageType)
            {
                case 1:
                    return SensorNameTranslation.GetText(SensorNameKey.CpuVccin);
                case 2:
                    return SensorNameTranslation.GetText(SensorNameKey.CpuIo);
                case 3:
                    return SensorNameTranslation.GetText(SensorNameKey.PositiveVoltage3Point3Standby);
                case 4:
                    return SensorNameTranslation.GetText(SensorNameKey.PositiveVoltage3Point3);
                case 5:
                    return SensorNameTranslation.GetText(SensorNameKey.PositiveVoltage5Standby);
                case 6:
                    return SensorNameTranslation.GetText(SensorNameKey.PositiveVoltage5);
                case 7:
                    return SensorNameTranslation.GetText(SensorNameKey.Dimm);
                case 0x0A:
                    return SensorNameTranslation.GetText(SensorNameKey.DirectCurrentInput);
                case 0x0B:
                    return SensorNameTranslation.GetText(SensorNameKey.CpuCoreVoltage);
                case 0x0C:
                    return SensorNameTranslation.GetText(SensorNameKey.IntegratedGpu);
                case 0x0D:
                    return SensorNameTranslation.GetText(SensorNameKey.GpuCore);
                case 0x0E:
                    return SensorNameTranslation.GetText(SensorNameKey.GpuSystemAgent);
                case 0x0F:
                    return SensorNameTranslation.GetText(SensorNameKey.GpuSystemAgentController);
                case 0x10:
                    return SensorNameTranslation.GetText(SensorNameKey.GpuMemory);
                default:
                    return FormatUnknownType(voltageType);
            }
        }

        /// <summary>
        /// Formats unknown type.
        /// </summary>
        /// <param name="type">The type used by the operation.</param>
        /// <returns>The formatted unknown type text.</returns>
        private static string FormatUnknownType(byte type)
        {
            return HardwareTextTranslation.GetText(HardwareTextKey.Unknown) + $" ({type:x})";
        }

        /// <summary>
        /// Ensures SMI fan metadata.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        private void EnsureSmiFanMetadata(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            EmbeddedControllerProfile<AcpiEcDescriptor> profile)
        {
            // Probe this metadata once per chip. SMI discovery is comparatively expensive and fan availability remains
            // stable until the controller is reinitialized.
            if (_smiFanAvailabilityByChip.ContainsKey(chip.Index)
             || !profile.Descriptors.Any(descriptor => descriptor.DecodeMode == AcpiEcDecodeMode.SmiWordFan)
             || !AcpiEmbeddedControllerAccessUtilities.TryGetSmiAccess(access, options?.SmiAccess, out var smiAccess))
            {
                return;
            }

            var availability = new bool[SmiFanChannelCount];

            var  types                        = Enumerable.Repeat(SmiFanUnknownType, SmiFanChannelCount).ToArray();
            bool receivedAvailabilityResponse = false;

            // Probe every Dell SMI fan slot and record the type reported for available channels.
            for (byte index = 0; index < SmiFanChannelCount; ++index)
            {
                if (!smiAccess.TryExecuteSmiCall(SmiFanAvailabilityCommand, index, out var availabilityResult))
                {
                    continue;
                }

                receivedAvailabilityResponse = true;

                if (availabilityResult == ushort.MaxValue)
                {
                    continue;
                }

                availability[index] = true;

                if (smiAccess.TryExecuteSmiCall(SmiFanTypeCommand, index, out var typeResult)
                 && typeResult != ushort.MaxValue)
                {
                    types[index] = (byte)(typeResult & 0xFF);
                }
            }

            if (!receivedAvailabilityResponse)
            {
                return;
            }

            _smiFanAvailabilityByChip[chip.Index] = availability;
            _smiFanTypesByChip[chip.Index]        = types;
        }

        /// <summary>
        /// Determines whether SMI fan available.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private bool IsSmiFanAvailable(uint chipIndex, byte fanIndex)
        {
            return _smiFanAvailabilityByChip.TryGetValue(chipIndex, out var availability)
                && fanIndex < availability.Length
                && availability[fanIndex];
        }

        /// <summary>
        /// Attempts to get SMI fan type.
        /// </summary>
        /// <param name="chipIndex">The chip index used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="fanType">When this method returns, contains the fan type result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryGetSmiFanType(uint chipIndex, byte fanIndex, out byte fanType)
        {
            fanType = SmiFanUnknownType;

            if (!_smiFanTypesByChip.TryGetValue(chipIndex, out var types)
             || fanIndex >= types.Length
             || types[fanIndex] == SmiFanUnknownType)
            {
                return false;
            }

            fanType = types[fanIndex];

            return true;
        }

        /// <summary>
        /// Attempts to read descriptor.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadDescriptor(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            // A single inaccessible descriptor must not abort the remaining profile. Native and firmware access failures
            // are therefore converted to the normal unavailable-channel result.
            try
            {
                // Decode modes select complete wire protocols, not merely scale factors. Keep their dispatch centralized
                // so each helper owns the required register ordering and validation.
                switch (descriptor.DecodeMode)
                {
                    case AcpiEcDecodeMode.ClevoWordFan:
                        return TryReadClevoWordFan(access, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.AsusNotebookWordFan:
                    case AcpiEcDecodeMode.AsusNotebookInvertedWordFan:
                    case AcpiEcDecodeMode.AsusNotebookZeroFFFFWordFan:
                    case AcpiEcDecodeMode.AsusNotebookPortWordFan:
                        return TryReadAsusNotebookWordFan(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.ToshibaTvalzFan:
                        return TryReadToshibaTvalzFan(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.HpZ440Fan:
                    case AcpiEcDecodeMode.HpZ440Temperature:
                        return TryReadHpZ440Sensor(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.ByteTemperature:
                        return TryReadByteValue(access, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.ByteTemperatureWithHalfFlag:
                        return TryReadByteTemperatureWithHalfFlag(access, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.ByteVoltage:
                        return TryReadByteVoltage(access, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.ScaledByteVoltage:
                        return TryReadScaledByteVoltage(access, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.ByteWithLowBitsVoltage:
                        return TryReadByteWithLowBitsVoltage(access, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.LittleEndianWordVoltage:
                        return TryReadLittleEndianWordVoltage(access, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.LittleEndianDeciKelvinTemperature:
                        return TryReadLittleEndianDeciKelvinTemperature(access, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.AsusWmiByteTemperature:
                        return TryReadAsusWmiByteTemperature(access, mainboard, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.AsusWmiFlow:
                        return TryReadAsusWmiFlow(access, mainboard, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.ExternalByteTemperature:
                        return TryReadExternalByteValue(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.StandardWordFan:
                        return TryReadWordFan(access, chip, descriptor, false, false, out raw, out value);
                    case AcpiEcDecodeMode.BigEndianWordFan:
                        return TryReadWordFan(access, chip, descriptor, true, false, out raw, out value);
                    case AcpiEcDecodeMode.ExternalBigEndianWordFan:
                        return TryReadExternalWordFan(access, options, chip, descriptor, true, out raw, out value);
                    case AcpiEcDecodeMode.BiosMailboxWordFan:
                        return TryReadBiosMailboxWordFan(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.BiosMailboxDivisorWordFan:
                        return TryReadBiosMailboxDivisorWordFan(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.BiosMailboxByteTemperature:
                        return TryReadBiosMailboxByteTemperature(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.PortMailboxWordFan:
                        return TryReadPortMailboxWordFan(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.PortMailboxWordTemperature:
                        return TryReadPortMailboxWordTemperature(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.PortMailboxByteVoltage:
                        return TryReadPortMailboxByteVoltage(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.GigabyteEcMailboxWordFan:
                        return TryReadGigabyteEcMailboxWordFan(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.GigabyteEcMailboxByteTemperature:
                        return TryReadGigabyteEcMailboxByteTemperature(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.MmioWordFan:
                        return TryReadMmioWordFan(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.IntelCs1Gir1WaterLeakStatus:
                        return TryReadIntelCs1Gir1WaterLeakStatus(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.MmioFirmwareByteTemperature:
                        return TryReadMmioFirmwareByteTemperature(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.IntelNucElmSignedByteTemperature:
                    case AcpiEcDecodeMode.IntelNucSignedByteTemperature:
                        return TryReadIntelNucFirmwareSignedByteTemperature(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.MmioFirmwareBigEndianWordFan:
                        return TryReadMmioFirmwareBigEndianWordFan(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.MmioFirmwareBigEndianWordVoltage:
                        return TryReadMmioFirmwareBigEndianWordVoltage(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.IntelNucElmDynamicFan:
                    case AcpiEcDecodeMode.IntelNucDynamicFan:
                        return TryReadIntelNucFirmwareDynamicFan(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.IntelNucElmDynamicTemperature:
                    case AcpiEcDecodeMode.IntelNucDynamicTemperature:
                        return TryReadIntelNucFirmwareDynamicTemperature(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.IntelNucElmDynamicVoltage:
                    case AcpiEcDecodeMode.IntelNucDynamicVoltage:
                        return TryReadIntelNucFirmwareDynamicVoltage(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.LittleEndianDivisorWordFan:
                        return TryReadWordFan(access, chip, descriptor, false, true, out raw, out value);
                    case AcpiEcDecodeMode.IndexedLittleEndianDivisorWordFan:
                        return TryReadIndexedLittleEndianDivisorWordFan(access, chip, descriptor, false, out raw, out value);
                    case AcpiEcDecodeMode.IndexedInvertedLittleEndianDivisorWordFan:
                        return TryReadIndexedLittleEndianDivisorWordFan(access, chip, descriptor, true, out raw, out value);
                    case AcpiEcDecodeMode.BigEndianDivisorWordFan:
                        return TryReadWordFan(access, chip, descriptor, true, true, out raw, out value);
                    case AcpiEcDecodeMode.ScaledByteFan:
                    {
                        byte scaledRegister;

                        if (!TryGetByteRegister(descriptor, out scaledRegister))
                        {
                            return false;
                        }

                        if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, scaledRegister, 0, MainboardChipRegisterAccessFlags.None, out var scaledRaw, out _))
                        {
                            return false;
                        }

                        if (!IsValidRawValue(scaledRaw, descriptor) || scaledRaw == InvalidScaledFanRaw)
                        {
                            return false;
                        }

                        raw   = scaledRaw;
                        value = scaledRaw * descriptor.Scale;

                        return true;
                    }
                    case AcpiEcDecodeMode.ByteDivisorFan:
                    {
                        byte divisorRegister;

                        if (!TryGetByteRegister(descriptor, out divisorRegister))
                        {
                            return false;
                        }

                        if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, divisorRegister, 0, MainboardChipRegisterAccessFlags.None, out var divisorRaw, out _))
                        {
                            return false;
                        }

                        if (!IsValidRawValue(divisorRaw, descriptor) || divisorRaw == InvalidIndexedByteFanRaw)
                        {
                            return false;
                        }

                        raw   = divisorRaw;
                        value = descriptor.DivisorClock / (double)divisorRaw;

                        return true;
                    }
                    case AcpiEcDecodeMode.IndexedByteFan:
                    {
                        byte indexedRegister;

                        if (!TryGetByteRegister(descriptor, out indexedRegister))
                        {
                            return false;
                        }

                        if (!access.TryReadRegister(
                            chip.Index,
                            MainboardChipRegisterSpace.Runtime,
                            indexedRegister,
                            descriptor.Index,
                            MainboardChipRegisterAccessFlags.UseIndexByte,
                            out var byteRaw,
                            out _))
                        {
                            return false;
                        }

                        if (!IsValidRawValue(byteRaw, descriptor) || byteRaw == InvalidIndexedByteFanRaw)
                        {
                            return false;
                        }

                        raw   = byteRaw;
                        value = byteRaw * IndexedByteFanRpmMultiplier;

                        return true;
                    }
                    case AcpiEcDecodeMode.SmiWordPower:
                        return TryReadSmiWordPower(access, options, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.SmiWordFan:
                        return TryReadSmiWordFan(access, options, chip, descriptor, out raw, out value);
                    case AcpiEcDecodeMode.SmiByteTemperature:
                        return TryReadSmiByteTemperature(access, options, descriptor, out raw, out value);
                    default:
                        return false;
                }
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// Attempts to read byte value.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadByteValue(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetByteRegister(descriptor, out var register))
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, register, 0, MainboardChipRegisterAccessFlags.None, out var byteValue, out _))
            {
                return false;
            }

            if (!IsValidRawValue(byteValue, descriptor))
            {
                return false;
            }

            raw   = byteValue;
            value = byteValue * descriptor.Scale;

            return true;
        }

        /// <summary>
        /// Attempts to read byte temperature with half flag.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadByteTemperatureWithHalfFlag(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetByteRegister(descriptor, out var register))
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, register, 0, MainboardChipRegisterAccessFlags.None, out var byteValue, out _))
            {
                return false;
            }

            if (!IsValidRawValue(byteValue, descriptor))
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, descriptor.Index, 0, MainboardChipRegisterAccessFlags.None, out var flagValue, out _))
            {
                return false;
            }

            raw   = byteValue;
            value = byteValue + ((flagValue & 0x80) != 0 ? 0.5 : 0.0);

            return true;
        }

        /// <summary>
        /// Attempts to read byte voltage.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadByteVoltage(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetByteRegister(descriptor, out var register))
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, register, 0, MainboardChipRegisterAccessFlags.None, out var byteValue, out _))
            {
                return false;
            }

            if (!IsValidRawValue(byteValue, descriptor))
            {
                return false;
            }

            raw   = byteValue;
            value = byteValue / (double)descriptor.Scale;

            return true;
        }

        /// <summary>
        /// Attempts to read scaled byte voltage.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadScaledByteVoltage(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetByteRegister(descriptor, out var register))
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, register, 0, MainboardChipRegisterAccessFlags.None, out var byteValue, out _))
            {
                return false;
            }

            if (!IsValidRawValue(byteValue, descriptor))
            {
                return false;
            }

            raw   = byteValue;
            value = byteValue * descriptor.Scale / (double)descriptor.DivisorClock;

            return true;
        }

        /// <summary>
        /// Attempts to read byte with low bits voltage.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadByteWithLowBitsVoltage(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetByteRegister(descriptor, out var register))
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, register        , 0, MainboardChipRegisterAccessFlags.None, out var highValue   , out _)
             || !access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, descriptor.Index, 0, MainboardChipRegisterAccessFlags.None, out var lowBitsValue, out _))
            {
                return false;
            }

            var combinedValue = (uint)((2 * highValue) | (lowBitsValue & 0x03));

            if (!IsValidRawValue(combinedValue, descriptor))
            {
                return false;
            }

            raw   = combinedValue;
            value = combinedValue / (double)descriptor.Scale;

            return true;
        }

        /// <summary>
        /// Attempts to read little endian word voltage.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadLittleEndianWordVoltage(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetByteRegister(descriptor, out var register) || register == byte.MaxValue)
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime,        register     , 0, MainboardChipRegisterAccessFlags.None, out var low , out _)
             || !access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, (byte)(register + 1), 0, MainboardChipRegisterAccessFlags.None, out var high, out _))
            {
                return false;
            }

            var word = (ushort)(low | (high << 8));

            if (!IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = word / (double)descriptor.Scale;

            return true;
        }

        /// <summary>
        /// Attempts to read little endian deci kelvin temperature.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadLittleEndianDeciKelvinTemperature(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetByteRegister(descriptor, out var register) || register == byte.MaxValue)
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime,        register     , 0, MainboardChipRegisterAccessFlags.None, out var low , out _)
             || !access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, (byte)(register + 1), 0, MainboardChipRegisterAccessFlags.None, out var high, out _))
            {
                return false;
            }

            var word = (ushort)(low | (high << 8));

            if (word == DeciKelvinInvalidRaw || !IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = (word - DeciKelvinZeroCelsius) / DeciKelvinScale;

            return true;
        }

        /// <summary>
        /// Attempts to read a temperature channel from the ASUS EC.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadAsusWmiByteTemperature(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetAsusWmiTemperatureEntry(mainboard, descriptor.Index, out var temperatureEntry))
            {
                return false;
            }

            // The board table supplies both the EC byte location and the signed/unsigned conversion required for this channel.
            byte temperatureRaw;

            if (temperatureEntry.HasPageSelector)
            {
                if (!_accessLocks.TryAcquireEmbeddedControllerAccess(out var guard))
                {
                    return false;
                }

                using (guard)
                {
                    if (!access.TryWriteRegister(
                        chip.Index,
                        MainboardChipRegisterSpace.Runtime,
                        AsusWmiPageSelectorRegister,
                        temperatureEntry.PageSelector,
                        0,
                        MainboardChipRegisterAccessFlags.None,
                        out _))
                    {
                        return false;
                    }

                    bool readSucceeded;
                    bool restoreSucceeded = false;

                    try
                    {
                        readSucceeded = access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, temperatureEntry.Register, 0, MainboardChipRegisterAccessFlags.None, out temperatureRaw, out _);
                    }
                    finally
                    {
                        restoreSucceeded = access.TryWriteRegister(
                            chip.Index,
                            MainboardChipRegisterSpace.Runtime,
                            AsusWmiPageSelectorRegister,
                            0,
                            0,
                            MainboardChipRegisterAccessFlags.None,
                            out _);
                    }

                    if (!readSucceeded || !restoreSucceeded)
                    {
                        return false;
                    }
                }
            }
            else
            {
                if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, temperatureEntry.Register, 0, MainboardChipRegisterAccessFlags.None, out temperatureRaw, out _))
                {
                    return false;
                }
            }

            if (IsInvalidAsusWmiTemperatureRaw(temperatureRaw, temperatureEntry.HasPageSelector))
            {
                return false;
            }

            raw   = temperatureRaw;
            value = (sbyte)temperatureRaw;

            return true;
        }

        /// <summary>
        /// Attempts to find the ASUS EC temperature entry for the channel.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="temperatureEntry">When this method returns, contains the temperature entry result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetAsusWmiTemperatureEntry(
            MainboardIdentity mainboard,
            byte index,
            out AsusWmiTemperatureEntry temperatureEntry)
        {
            temperatureEntry = default;

            if (!TryResolveAsusPlatform(mainboard, out var platform))
            {
                return false;
            }

            var table = GetAsusWmiTemperatureTable(platform);

            if (table == null || index >= table.Length || string.IsNullOrEmpty(table[index].Name))
            {
                return false;
            }

            temperatureEntry = table[index];

            return true;
        }

        /// <summary>
        /// Checks whether the raw ASUS EC temperature is invalid for the selected layout.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <param name="paged">The paged used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsInvalidAsusWmiTemperatureRaw(byte raw, bool paged)
        {
            if (raw == AsusWmiUnavailableDirectTemperatureRaw)
            {
                return true;
            }

            if (!paged)
            {
                return raw == AsusWmiInvalidDirectTemperatureRaw;
            }

            switch (raw)
            {
                case 0x6E:
                case 0x70:
                case 0x80:
                case 0x8D:
                case 0xFF:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>
        /// Attempts to read a flow channel from the ASUS EC.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadAsusWmiFlow(
            IMainboardChipAccess access,
            MainboardIdentity mainboard,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetAsusWmiFlowEntry(mainboard, descriptor.Index, out var flowEntry)
             || flowEntry.Register == byte.MaxValue)
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime,        flowEntry.Register     , 0, MainboardChipRegisterAccessFlags.None, out var high, out _)
             || !access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, (byte)(flowEntry.Register + 1), 0, MainboardChipRegisterAccessFlags.None, out var low , out _))
            {
                return false;
            }

            var word = (ushort)((high << 8) | low);

            if (word < AsusWmiMinimumFlowRaw)
            {
                return false;
            }

            raw   = word;
            value = word * flowEntry.Scale;

            return true;
        }

        /// <summary>
        /// Attempts to find the ASUS EC flow entry for the channel.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="flowEntry">When this method returns, contains the flow entry result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetAsusWmiFlowEntry(MainboardIdentity mainboard, byte index, out AsusWmiFlowEntry flowEntry)
        {
            flowEntry = default;

            if (!TryResolveAsusPlatform(mainboard, out var platform))
            {
                return false;
            }

            var table = GetAsusWmiFlowTable(platform);

            if (table == null || index >= table.Length)
            {
                return false;
            }

            flowEntry = table[index];

            return true;
        }

        /// <summary>
        /// Selects the ASUS EC temperature table for the platform.
        /// </summary>
        /// <param name="platform">The platform used by the operation.</param>
        /// <returns>The temperature entries for the selected platform.</returns>
        private static AsusWmiTemperatureEntry[] GetAsusWmiTemperatureTable(AsusPlatform platform)
        {
            // ASUS board IDs select the EC register map; closely related boards still reorder VRM, DIMM, and M.2 channels.
            switch (platform.BoardID)
            {
                case AsusBoardIDs.MaximusZ690:
                case AsusBoardIDs.MaximusZ690Extreme:
                case AsusBoardIDs.PrimeZ690A:
                case AsusBoardIDs.StrixZ690AGamingWifiD4:
                case AsusBoardIDs.StrixProArtW680Z690:
                    return s_asusWmiZ690HighEndTemperatureTable;
                case AsusBoardIDs.StrixZ690I:
                    return s_asusWmiVrmAt3ETemperatureTable;
                case AsusBoardIDs.MaximusZ890Extreme:
                    return s_asusWmiZ890ExtremeTemperatureTable;
                case AsusBoardIDs.MaximusZ890Apex:
                    return s_asusWmiZ890ApexTemperatureTable;
                case AsusBoardIDs.MaximusZ890:
                case AsusBoardIDs.StrixProArtZ890:
                    return s_asusWmiZ890SingleTSensorTemperatureTable;
                case AsusBoardIDs.StrixZ890I:
                    return s_asusWmiZ890StrixITemperatureTable;
                case AsusBoardIDs.TufGamingZ890Pro:
                    return s_asusWmiZ890PageOnlySingleTSensorTemperatureTable;
                case AsusBoardIDs.WsZ890Ace:
                    return s_asusWmiZ890AceTemperatureTable;
                case AsusBoardIDs.CrosshairX670:
                    return s_asusWmiX670TemperatureTable;
                case AsusBoardIDs.CrosshairX670EExtreme:
                    return s_asusWmiX670ExtremeTemperatureTable;
                case AsusBoardIDs.Trx50:
                    return s_asusWmiTrx50TemperatureTable;
                case AsusBoardIDs.Wrx90:
                    return s_asusWmiWrx90TemperatureTable;
                case AsusBoardIDs.CrosshairX870:
                    return platform.Variant == 1
                         ? s_asusWmiX870ApexTemperatureTable
                         : s_asusWmiVrmOnlyTemperatureTable;
                case AsusBoardIDs.CrosshairX870EExtreme:
                    return s_asusWmiX870ExtremeTemperatureTable;
                case AsusBoardIDs.StrixB850I:
                    return s_asusWmiB850ITemperatureTable;
                case AsusBoardIDs.MaximusZ790:
                case AsusBoardIDs.MaximusZ790Extreme:
                case AsusBoardIDs.StrixProArtZ790:
                case AsusBoardIDs.StrixZ790AGamingWifiD4:
                case 0x0882:
                case AsusBoardIDs.StrixZ790I:
                case AsusBoardIDs.StrixProArtX670:
                case AsusBoardIDs.StrixX670EIAndB650EI:
                case AsusBoardIDs.TufPrimeX670EAndStrixB650EE:
                case AsusBoardIDs.StrixProArtX870E:
                case AsusBoardIDs.TufGamingX870:
                case AsusBoardIDs.StrixB850E:
                case AsusBoardIDs.StrixX870I:
                case AsusBoardIDs.StrixX870:
                    return s_asusWmiVrmOnlyTemperatureTable;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Selects the ASUS EC flow table for the platform.
        /// </summary>
        /// <param name="platform">The platform used by the operation.</param>
        /// <returns>The flow entries for the selected platform.</returns>
        private static AsusWmiFlowEntry[] GetAsusWmiFlowTable(AsusPlatform platform)
        {
            switch (platform.BoardID)
            {
                case AsusBoardIDs.MaximusZ690Extreme:
                case AsusBoardIDs.MaximusZ790Extreme:
                case AsusBoardIDs.CrosshairX670EExtreme:
                    return s_asusWmiFlowRateWithWbTable;
                case AsusBoardIDs.MaximusZ690:
                case AsusBoardIDs.MaximusZ790:
                case AsusBoardIDs.MaximusZ790ApexEncore:
                case AsusBoardIDs.CrosshairX670:
                    return s_asusWmiFlowRateTable;
                case AsusBoardIDs.MaximusZ890Extreme:
                    return s_asusWmiZ890ExtremeFlowTable;
                default:
                    return null;
            }
        }

        /// <summary>
        /// Attempts to resolve ASUS platform.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="platform">When this method returns, contains the platform result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryResolveAsusPlatform(MainboardIdentity mainboard, out AsusPlatform platform)
        {
            platform = default;

            var board = mainboard ?? MainboardIdentity.Empty;

            if (!MatchesAny(board.Manufacturer, s_asusVendorPatterns))
            {
                return false;
            }

            // Match the mainboard identity against each ASUS platform definition in specificity order.
            foreach (var definition in s_asusPlatformDefinitions)
            {
                if (board.ProductName.ContainsAny(StringComparison.OrdinalIgnoreCase, definition.ProductPattern))
                {
                    platform = new AsusPlatform(definition.BoardID, definition.Variant);

                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to read external byte value.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadExternalByteValue(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            // External-byte descriptors use the auxiliary EC transport rather than the primary
            // indexed register window and reserve ushort.MaxValue as an unavailable address.
            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null || descriptor.Register == ushort.MaxValue)
            {
                return false;
            }

            byte byteValue;

            if (!externalAccess.TryReadEmbeddedControllerByte(chip, chip.Info.RawChipID, descriptor.Register, descriptor.Index, descriptor.ExternalAccessKind, out byteValue)
             || !IsValidRawValue(byteValue, descriptor))
            {
                return false;
            }

            raw   = byteValue;
            value = byteValue * descriptor.Scale;

            return true;
        }

        /// <summary>
        /// Attempts to read word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="bigEndian">The big endian used by the operation.</param>
        /// <param name="divisor">The divisor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadWordFan(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            bool bigEndian,
            bool divisor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            byte register;

            if (!TryGetByteRegister(descriptor, out register) || register == byte.MaxValue)
            {
                return false;
            }

            if (!access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime,        register     , 0, MainboardChipRegisterAccessFlags.None, out var first , out _)
             || !access.TryReadRegister(chip.Index, MainboardChipRegisterSpace.Runtime, (byte)(register + 1), 0, MainboardChipRegisterAccessFlags.None, out var second, out _))
            {
                return false;
            }

            // Controller families disagree on byte order; the descriptor makes that difference explicit.
            var word   = bigEndian ? (ushort)((first << 8) | second) : (ushort)(first | (second << 8));

            if (!IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = divisor ? descriptor.DivisorClock / (double)word : word;

            return true;
        }

        /// <summary>
        /// Attempts to read indexed little endian divisor word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="invertRawWord">The invert raw word used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadIndexedLittleEndianDivisorWordFan(
            IMainboardChipAccess access,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            bool invertRawWord,
            out uint raw,
            out double value)
        {
            // Read the raw EC value first, then apply scaling after register-width and sentinel checks pass.
            raw   = 0;
            value = 0;

            if (!TryGetByteRegister(descriptor, out var commandRegister))
            {
                return false;
            }

            if (!access.TryReadRegister(
                chip.Index,
                MainboardChipRegisterSpace.Runtime,
                commandRegister,
                descriptor.Index,
                MainboardChipRegisterAccessFlags.UseIndexByte,
                out var first,
                out _))
            {
                return false;
            }

            if (!access.TryReadRegister(
                chip.Index,
                MainboardChipRegisterSpace.Runtime,
                commandRegister,
                (byte)(descriptor.Index + 1),
                MainboardChipRegisterAccessFlags.UseIndexByte,
                out var second,
                out _))
            {
                return false;
            }

            var  word       = (ushort)(first | (second << 8));
            uint decodedRaw = invertRawWord ? (ushort)~word : word;

            if (!IsValidRawValue(decodedRaw, descriptor))
            {
                return false;
            }

            raw   = decodedRaw;
            value = descriptor.DivisorClock / (double)decodedRaw;

            if (descriptor.Scale > 1)
            {
                value /= descriptor.Scale;
            }

            return true;
        }

        /// <summary>
        /// Retrieves external access.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <returns>The requested external access.</returns>
        private static IAcpiEmbeddedControllerExternalAccess GetExternalAccess(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options)
        {
            return options != null && options.ExternalAccess != null
                 ? options.ExternalAccess
                 : access as IAcpiEmbeddedControllerExternalAccess;
        }

        /// <summary>
        /// Attempts to read external word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="bigEndian">The big endian used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadExternalWordFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            bool bigEndian,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            // External-word fan descriptors read a two-byte tachometer through the auxiliary EC
            // transport and reserve ushort.MaxValue as an unavailable address.
            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null || descriptor.Register == ushort.MaxValue)
            {
                return false;
            }

            byte first;
            byte second;

            if (!externalAccess.TryReadEmbeddedControllerByte(chip, chip.Info.RawChipID,          descriptor.Register     , descriptor.Index, descriptor.ExternalAccessKind, out first )
             || !externalAccess.TryReadEmbeddedControllerByte(chip, chip.Info.RawChipID, (ushort)(descriptor.Register + 1), descriptor.Index, descriptor.ExternalAccessKind, out second))
            {
                return false;
            }

            var word = bigEndian ? (ushort)((first << 8) | second) : (ushort)(first | (second << 8));

            if (!IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = word;

            return true;
        }

        /// <summary>
        /// Attempts to read port mailbox word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadPortMailboxWordFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null
             || !TryReadPortMailboxWord(externalAccess, chip, descriptor, out var word)
             || !IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = word;

            return true;
        }

        /// <summary>
        /// Attempts to read port mailbox word temperature.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadPortMailboxWordTemperature(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null
             || !TryReadPortMailboxWord(externalAccess, chip, descriptor, out var word)
             || !IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = word / (double)descriptor.Scale;

            return true;
        }

        /// <summary>
        /// Attempts to read port mailbox byte voltage.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadPortMailboxByteVoltage(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null
             || !TryReadPortMailboxWord(externalAccess, chip, descriptor, out var word))
            {
                return false;
            }

            var byteValue = (byte)word;

            if (!IsValidRawValue(byteValue, descriptor))
            {
                return false;
            }

            raw   = byteValue;
            value = byteValue * descriptor.Scale / (double)descriptor.DivisorClock;

            return true;
        }

        /// <summary>
        /// Attempts to read port mailbox word.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="word">When this method returns, contains the word result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadPortMailboxWord(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out ushort word)
        {
            word = 0;

            // ASUS encodes the descriptor index as the high command byte and exposes adjacent result bytes through one
            // data port. The high byte must be read before advancing to the next command.
            var command = ((uint)descriptor.Index << 16) | descriptor.Register;

            if (!TryWritePortIoByte(externalAccess, chip, AsusPortMailboxCommandLowPort   , (byte)command)
             || !TryWritePortIoByte(externalAccess, chip, AsusPortMailboxCommandMiddlePort, (byte)(command >> 8))
             || !TryWritePortIoByte(externalAccess, chip, AsusPortMailboxCommandHighPort  , (byte)(command >> 16))
             || !TryReadPortIoByte(externalAccess, chip, AsusPortMailboxDataPort, out var high)
             || !TryWritePortIoByte(externalAccess, chip, AsusPortMailboxCommandLowPort   , (byte)(command + 1))
             || !TryReadPortIoByte(externalAccess, chip, AsusPortMailboxDataPort, out var low))
            {
                return false;
            }

            word = (ushort)((high << 8) | low);

            return true;
        }

        /// <summary>
        /// Attempts to read port I/O byte.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="port">The port used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadPortIoByte(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            MainboardChipDevice chip,
            ushort port,
            out byte value)
        {
            return externalAccess.TryReadEmbeddedControllerByte(
                chip,
                0,
                port,
                0,
                AcpiEmbeddedControllerExternalAccessKind.PortIo,
                out value);
        }

        /// <summary>
        /// Attempts to write port I/O byte.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="port">The port used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWritePortIoByte(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            MainboardChipDevice chip,
            ushort port,
            byte value)
        {
            return externalAccess.TryWriteEmbeddedControllerByte(
                chip,
                0,
                port,
                0,
                AcpiEmbeddedControllerExternalAccessKind.PortIo,
                value);
        }

        /// <summary>
        /// Attempts to read GIGABYTE EC mailbox word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadGigabyteEcMailboxWordFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null
             || !TryReadGigabyteEcMailboxByte(externalAccess, chip,          descriptor.Register     , out var low)
             || !TryReadGigabyteEcMailboxByte(externalAccess, chip, (ushort)(descriptor.Register + 1), out var high))
            {
                return false;
            }

            var word = (ushort)(low | (high << 8));

            if (!IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = word;

            return true;
        }

        /// <summary>
        /// Attempts to read GIGABYTE EC mailbox byte temperature.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadGigabyteEcMailboxByteTemperature(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null
             || !TryReadGigabyteEcMailboxByte(externalAccess, chip, descriptor.Register, out var temperatureRaw)
             || !IsValidRawValue(temperatureRaw, descriptor))
            {
                return false;
            }

            raw   = temperatureRaw;
            value = temperatureRaw;

            return true;
        }

        /// <summary>
        /// Attempts to read MMIO word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadMmioWordFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetMmioAccess(access, options, out var mmioAccess)
             || descriptor.MmioReadKind == EmbeddedControllerMmioReadKind.Unknown)
            {
                return false;
            }

            var registerOffset = GetMmioRegisterOffset(descriptor);

            // The descriptor selects both the MMIO transport and the width; mask the native result after the complete
            // transaction so upper bytes from a wider platform read never leak into the sensor value.

            if (!mmioAccess.TryReadEmbeddedControllerMmioValue(
                    descriptor.MmioReadKind,
                    registerOffset,
                    sizeof(ushort),
                    out var mmioValue))
            {
                return false;
            }

            var word = (ushort)(mmioValue & 0xFFFF);

            if (!IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = word;

            return true;
        }

        /// <summary>
        /// Attempts to read Intel CS1GIR1 water leak status.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadIntelCs1Gir1WaterLeakStatus(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetMmioAccess(access, options, out var mmioAccess)
             || !mmioAccess.TryReadEmbeddedControllerMmioValue(
                    EmbeddedControllerMmioReadKind.IntelCs1Gir1IndexedIo,
                    GetMmioRegisterOffset(descriptor),
                    sizeof(byte),
                    out var mmioValue))
            {
                return false;
            }

            var status = (byte)(mmioValue & 0xFF);

            raw   = status;
            value = (status & GigabyteAorusIntelMmioWaterLeakStatusMask) == GigabyteAorusIntelMmioWaterLeakDetectedStatus ? 1 : 0;

            return true;
        }

        /// <summary>
        /// Attempts to read MMIO firmware byte temperature.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadMmioFirmwareByteTemperature(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryReadMmioFirmwareByte(access, options, descriptor, out var temperatureRaw)
             || !IsValidRawValue(temperatureRaw, descriptor))
            {
                return false;
            }

            raw   = temperatureRaw;
            value = temperatureRaw;

            return true;
        }

        /// <summary>
        /// Attempts to read an Intel NUC firmware signed byte temperature.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadIntelNucFirmwareSignedByteTemperature(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryGetMmioAccess(access, options, out var mmioAccess)
             || !TryMatchIntelNucFirmwareSignature(mmioAccess, GetIntelNucFirmwareSignatures(descriptor.DecodeMode))
             || !TryReadMmioByte(
                    mmioAccess,
                    EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                    GetMmioRegisterOffset(descriptor),
                    out var temperatureRaw)
             || !IsValidRawValue(temperatureRaw, descriptor))
            {
                return false;
            }

            raw   = temperatureRaw;
            value = temperatureRaw;

            return true;
        }

        /// <summary>
        /// Attempts to read MMIO firmware big endian word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadMmioFirmwareBigEndianWordFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryReadMmioFirmwareBigEndianWord(access, options, descriptor, out var word)
             || !IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = word;

            return true;
        }

        /// <summary>
        /// Attempts to read MMIO firmware big endian word voltage.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadMmioFirmwareBigEndianWordVoltage(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryReadMmioFirmwareBigEndianWord(access, options, descriptor, out var word)
             || !IsValidRawValue(word, descriptor))
            {
                return false;
            }

            raw   = word;
            value = word / (double)descriptor.Scale;

            return true;
        }

        /// <summary>
        /// Attempts to read an Intel NUC firmware dynamic fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadIntelNucFirmwareDynamicFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryReadIntelNucFirmwareDynamicType(access, options, descriptor, out var fanType)
             || fanType == 0
             || !TryGetMmioAccess(access, options, out var mmioAccess)
             || !TryReadMmioBigEndianWord(
                    mmioAccess,
                    EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                    GetMmioRegisterOffset(descriptor) + 1,
                    out var fanRaw)
             || !IsValidRawValue(fanRaw, descriptor))
            {
                return false;
            }

            raw   = fanRaw;
            value = fanRaw;

            return true;
        }

        /// <summary>
        /// Attempts to read an Intel NUC firmware dynamic temperature.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadIntelNucFirmwareDynamicTemperature(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryReadIntelNucFirmwareDynamicType(access, options, descriptor, out var temperatureType)
             || temperatureType == 0
             || !TryGetMmioAccess(access, options, out var mmioAccess)
             || !TryReadMmioByte(
                    mmioAccess,
                    EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                    GetMmioRegisterOffset(descriptor) + 1,
                    out var temperatureRaw)
             || !IsValidRawValue(temperatureRaw, descriptor))
            {
                return false;
            }

            raw   = temperatureRaw;
            value = temperatureRaw;

            return true;
        }

        /// <summary>
        /// Attempts to read an Intel NUC firmware dynamic voltage.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadIntelNucFirmwareDynamicVoltage(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!TryReadIntelNucFirmwareDynamicType(access, options, descriptor, out var voltageType)
             || voltageType == 0
             || !TryGetMmioAccess(access, options, out var mmioAccess)
             || !TryReadMmioBigEndianWord(
                    mmioAccess,
                    EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                    GetMmioRegisterOffset(descriptor) + 1,
                    out var voltageRaw)
             || !IsValidRawValue(voltageRaw, descriptor))
            {
                return false;
            }

            raw   = voltageRaw;
            value = voltageRaw / (double)descriptor.Scale;

            return true;
        }

        /// <summary>
        /// Attempts to read an Intel NUC firmware dynamic type.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="type">When this method returns, contains the type result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadIntelNucFirmwareDynamicType(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out byte type)
        {
            type = 0;

            if (!TryGetMmioAccess(access, options, out var mmioAccess)
             || !TryMatchIntelNucFirmwareSignature(mmioAccess, GetIntelNucFirmwareSignatures(descriptor.DecodeMode))
             || !TryReadMmioByte(
                    mmioAccess,
                    EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                    GetMmioRegisterOffset(descriptor),
                    out type))
            {
                return false;
            }

            return type != 0;
        }

        /// <summary>
        /// Attempts to read MMIO firmware byte.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadMmioFirmwareByte(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out byte value)
        {
            value = 0;

            return TryGetMmioAccess(access, options, out var mmioAccess)
                && descriptor.MmioReadKind == EmbeddedControllerMmioReadKind.IntelFirmwareBar
                && TryReadMmioByte(mmioAccess, descriptor.MmioReadKind, GetMmioRegisterOffset(descriptor), out value);
        }

        /// <summary>
        /// Attempts to read MMIO firmware big endian word.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadMmioFirmwareBigEndianWord(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out ushort value)
        {
            value = 0;

            return TryGetMmioAccess(access, options, out var mmioAccess)
                && descriptor.MmioReadKind == EmbeddedControllerMmioReadKind.IntelFirmwareBar
                && TryReadMmioBigEndianWord(
                       mmioAccess,
                       descriptor.MmioReadKind,
                       GetMmioRegisterOffset(descriptor),
                       out value);
        }

        /// <summary>
        /// Attempts to read MMIO byte.
        /// </summary>
        /// <param name="mmioAccess">The MMIO access used by the operation.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="registerOffset">The register offset used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadMmioByte(
            IEmbeddedControllerMmioAccess mmioAccess,
            EmbeddedControllerMmioReadKind kind,
            uint registerOffset,
            out byte value)
        {
            value = 0;

            if (!mmioAccess.TryReadEmbeddedControllerMmioValue(kind, registerOffset, sizeof(byte), out var mmioValue))
            {
                return false;
            }

            value = (byte)(mmioValue & 0xFF);

            return true;
        }

        /// <summary>
        /// Attempts to read MMIO big endian word.
        /// </summary>
        /// <param name="mmioAccess">The MMIO access used by the operation.</param>
        /// <param name="kind">The kind used by the operation.</param>
        /// <param name="registerOffset">The register offset used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadMmioBigEndianWord(
            IEmbeddedControllerMmioAccess mmioAccess,
            EmbeddedControllerMmioReadKind kind,
            uint registerOffset,
            out ushort value)
        {
            value = 0;

            if (!TryReadMmioByte(mmioAccess, kind, registerOffset, out var high)
             || !TryReadMmioByte(mmioAccess, kind, registerOffset + 1, out var low))
            {
                return false;
            }

            value = (ushort)((high << 8) | low);

            return true;
        }

        /// <summary>
        /// Attempts to match the Intel NUC firmware signature.
        /// </summary>
        /// <param name="mmioAccess">The MMIO access used by the operation.</param>
        /// <param name="signatures">The signatures used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryMatchIntelNucFirmwareSignature(IEmbeddedControllerMmioAccess mmioAccess, IReadOnlyList<string> signatures)
        {
            // Check each firmware signature against the bytes exposed by the controller BAR.
            foreach (var signature in signatures)
            {
                bool matches = true;

                // Compare each byte with the expected firmware signature.
                for (int index = 0; index < signature.Length; ++index)
                {
                    if (!TryReadMmioByte(
                            mmioAccess,
                            EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                            IntelNucFirmwareMmioBaseOffset + (uint)index,
                            out var value)
                     || value != (byte)signature[index])
                    {
                        matches = false;
                        break;
                    }
                }

                if (matches)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Retrieves MMIO register offset.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>The requested MMIO register offset.</returns>
        private static uint GetMmioRegisterOffset(AcpiEcDescriptor descriptor)
        {
            return descriptor.MmioRegisterOffset ?? (((uint)descriptor.Index << 16) | descriptor.Register);
        }

        /// <summary>
        /// Attempts to read GIGABYTE EC mailbox byte.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadGigabyteEcMailboxByte(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            MainboardChipDevice chip,
            ushort command,
            out byte value)
        {
            value = 0;

            // The mailbox is half-duplex: drain stale output, send the command bytes only while input is clear, then wait
            // for the controller to publish exactly one response byte.
            return TryWaitGigabyteEcMailboxInputClear(externalAccess, chip)
                && TryFlushGigabyteEcMailboxOutput(externalAccess, chip)
                && TryWritePortIoByte(externalAccess, chip, GigabyteEcMailboxStatusPort, GigabyteEcMailboxCommand)
                && TryWaitGigabyteEcMailboxInputClear(externalAccess, chip)
                && TryWritePortIoByte(externalAccess, chip, GigabyteEcMailboxDataPort, (byte)(command >> 8))
                && TryWaitGigabyteEcMailboxInputClear(externalAccess, chip)
                && TryWritePortIoByte(externalAccess, chip, GigabyteEcMailboxDataPort, (byte)command)
                && TryWaitGigabyteEcMailboxOutputReady(externalAccess, chip)
                && TryReadPortIoByte(externalAccess, chip, GigabyteEcMailboxDataPort, out value);
        }

        /// <summary>
        /// Attempts to wait GIGABYTE EC mailbox input clear.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWaitGigabyteEcMailboxInputClear(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            MainboardChipDevice chip)
        {
            // Poll until the input-busy flag clears or the input retry count is reached.
            for (int i = 0; i < GigabyteEcMailboxInputClearWaitLimit; ++i)
            {
                if (!TryReadPortIoByte(externalAccess, chip, GigabyteEcMailboxStatusPort, out var status))
                {
                    return false;
                }

                if ((status & GigabyteEcMailboxInputBusyFlag) == 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to flush GIGABYTE EC mailbox output.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryFlushGigabyteEcMailboxOutput(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            MainboardChipDevice chip)
        {
            // Drain pending mailbox output bytes until the ready flag clears or the flush limit is reached.
            for (int i = 0; i < GigabyteEcMailboxOutputFlushWaitLimit; ++i)
            {
                if (!TryReadPortIoByte(externalAccess, chip, GigabyteEcMailboxStatusPort, out var status))
                {
                    return false;
                }

                if ((status & GigabyteEcMailboxOutputReadyFlag) == 0)
                {
                    return true;
                }

                if (!TryReadPortIoByte(externalAccess, chip, GigabyteEcMailboxDataPort, out _))
                {
                    return false;
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to wait GIGABYTE EC mailbox output ready.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryWaitGigabyteEcMailboxOutputReady(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            MainboardChipDevice chip)
        {
            // Poll until firmware publishes an output byte or the output retry count is reached.
            for (int i = 0; i < GigabyteEcMailboxOutputReadyWaitLimit; ++i)
            {
                if (!TryReadPortIoByte(externalAccess, chip, GigabyteEcMailboxStatusPort, out var status))
                {
                    return false;
                }

                if ((status & GigabyteEcMailboxOutputReadyFlag) != 0)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Attempts to read SMI word power.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmiWordPower(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!AcpiEmbeddedControllerAccessUtilities.TryGetSmiAccess(access, options?.SmiAccess, out var smiAccess)
             || !smiAccess.TryExecuteSmiCall(descriptor.Register, SmiAcAdapterRatingArgument, out var result)
             || !IsValidRawValue(result, descriptor))
            {
                return false;
            }

            raw   = result;
            value = result;

            return true;
        }

        /// <summary>
        /// Attempts to read SMI word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryReadSmiWordFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!IsSmiFanAvailable(chip.Index, descriptor.Index)
             || !AcpiEmbeddedControllerAccessUtilities.TryGetSmiAccess(access, options?.SmiAccess, out var smiAccess)
             || !smiAccess.TryExecuteSmiCall(SmiFanRpmCommand, descriptor.Index, out var result))
            {
                return false;
            }

            uint rpm = result;

            if (rpm == ushort.MaxValue)
            {
                return false;
            }

            if (rpm > 0 && rpm < SmiFanMinimumDirectRpm)
            {
                // Older Dell SMI implementations return low RPM values in 10-RPM units while newer ones return RPM.
                rpm *= SmiFanLowRawMultiplier;
            }

            if (!IsValidRawValue(rpm, descriptor))
            {
                return false;
            }

            raw   = rpm;
            value = rpm;

            return true;
        }

        /// <summary>
        /// Attempts to read SMI byte temperature.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmiByteTemperature(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            if (!AcpiEmbeddedControllerAccessUtilities.TryGetSmiAccess(access, options?.SmiAccess, out var smiAccess)
             || !smiAccess.TryExecuteSmiCall(SmiTemperatureValueCommand, descriptor.Index, out var result))
            {
                return false;
            }

            var temperatureRaw = result & 0xFF;

            if (temperatureRaw == SmiInvalidTemperatureRaw || temperatureRaw > SmiTemperatureMaximum)
            {
                return false;
            }

            raw   = (uint)temperatureRaw;
            value = temperatureRaw;

            return true;
        }

        /// <summary>
        /// Attempts to read SMI temperature type.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="temperatureType">When this method returns, contains the temperature type result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSmiTemperatureType(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            byte index,
            out byte temperatureType)
        {
            temperatureType = 0;

            if (!AcpiEmbeddedControllerAccessUtilities.TryGetSmiAccess(access, options?.SmiAccess, out var smiAccess)
             || !smiAccess.TryExecuteSmiCall(SmiTemperatureTypeCommand, index, out var result)
             || result == 0xFFFF)
            {
                return false;
            }

            temperatureType = (byte)(result & 0xFF);

            return true;
        }

        /// <summary>
        /// Attempts to get MMIO access.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="mmioAccess">When this method returns, contains the MMIO access result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetMmioAccess(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            out IEmbeddedControllerMmioAccess mmioAccess)
        {
            mmioAccess = (options?.ExternalAccess as IEmbeddedControllerMmioAccess) ?? (access as IEmbeddedControllerMmioAccess);

            if (mmioAccess == null && access is DriverMainboardChipAccess driverAccess)
            {
                mmioAccess = new DriverHardwareAccess(driverAccess.Device);
            }

            return mmioAccess != null;
        }

        /// <summary>
        /// Attempts to get byte register.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="register">When this method returns, contains the register result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryGetByteRegister(AcpiEcDescriptor descriptor, out byte register)
        {
            if (descriptor.Register > byte.MaxValue)
            {
                register = 0;

                return false;
            }

            register = (byte)descriptor.Register;

            return true;
        }

        /// <summary>
        /// Attempts to read BIOS mailbox word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadBiosMailboxWordFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null
             || !TryReadBiosMailboxRawFan(externalAccess, descriptor.Index, out var rpm)
             || !IsValidRawValue(rpm, descriptor))
            {
                return false;
            }

            raw   = rpm;
            value = rpm;

            return true;
        }

        /// <summary>
        /// Attempts to read BIOS mailbox divisor word fan.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadBiosMailboxDivisorWordFan(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null
             || !TryReadBiosMailboxDivisorFan(externalAccess, descriptor.Index, out var rpm)
             || !IsValidRawValue(rpm, descriptor))
            {
                return false;
            }

            raw   = rpm;
            value = rpm;

            return true;
        }

        /// <summary>
        /// Attempts to read BIOS mailbox byte temperature.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <param name="options">The options that control the operation.</param>
        /// <param name="chip">The detected hardware chip model.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="raw">When this method returns, contains the raw result.</param>
        /// <param name="value">When this method returns, contains the value result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadBiosMailboxByteTemperature(
            IMainboardChipAccess access,
            EmbeddedControllerReaderOptions options,
            MainboardChipDevice chip,
            AcpiEcDescriptor descriptor,
            out uint raw,
            out double value)
        {
            raw   = 0;
            value = 0;

            var externalAccess = GetExternalAccess(access, options);

            if (externalAccess == null
             || !TryReadBiosMailboxTemperature(externalAccess, descriptor.Index, out var temperatureRaw)
             || !IsValidRawValue(temperatureRaw, descriptor))
            {
                return false;
            }

            raw   = temperatureRaw;
            value = temperatureRaw;

            return true;
        }

        /// <summary>
        /// Attempts to read BIOS mailbox raw fan.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="rpm">When this method returns, contains the RPM result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadBiosMailboxRawFan(IAcpiEmbeddedControllerExternalAccess externalAccess, byte fanIndex, out uint rpm)
        {
            rpm = 0;

            if (!TryBiosMailboxIsFanAvailable(externalAccess, fanIndex)
             || !TryExecuteBiosMailboxCommand(externalAccess, BiosMailboxRawFanCommand, fanIndex, out var first, out var second))
            {
                return false;
            }

            rpm = (uint)(first | (second << 8));

            return rpm != 0 && rpm != ushort.MaxValue;
        }

        /// <summary>
        /// Attempts to read BIOS mailbox divisor fan.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="rpm">When this method returns, contains the RPM result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadBiosMailboxDivisorFan(IAcpiEmbeddedControllerExternalAccess externalAccess, byte fanIndex, out uint rpm)
        {
            rpm = 0;

            if (!TryBiosMailboxIsFanAvailable(externalAccess, fanIndex)
             || !TryExecuteBiosMailboxCommand(externalAccess, BiosMailboxDivisorFanCommand, fanIndex, out var first, out var second)
             || first == 0
             || second == 0)
            {
                return false;
            }

            rpm = (uint)(BiosMailboxDivisorFanClock / (first * second));

            return rpm != 0;
        }

        /// <summary>
        /// Attempts to BIOS mailbox is fan available.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryBiosMailboxIsFanAvailable(IAcpiEmbeddedControllerExternalAccess externalAccess, byte fanIndex)
        {
            return TryExecuteBiosMailboxCommand(externalAccess, BiosMailboxAvailabilityCommand, fanIndex, out var status, out _)
                && status != 0
                && status != byte.MaxValue;
        }

        /// <summary>
        /// Attempts to read BIOS mailbox temperature.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="temperatureIndex">The temperature index used by the operation.</param>
        /// <param name="temperatureRaw">When this method returns, contains the temperature raw result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadBiosMailboxTemperature(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            byte temperatureIndex,
            out byte temperatureRaw)
        {
            temperatureRaw = 0;

            if (!AcpiEmbeddedControllerAccessUtilities.TryWaitBiosMailboxReady    (externalAccess)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(externalAccess, BiosMailboxArgument0Register, (byte)(temperatureIndex + 1))
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(externalAccess, BiosMailboxStatusRegister, BiosMailboxTemperatureCommand)
             || !AcpiEmbeddedControllerAccessUtilities.TryWaitBiosMailboxReady    (externalAccess)
             || !AcpiEmbeddedControllerAccessUtilities.TryReadBiosMailboxRegister (externalAccess, BiosMailboxTemperatureStatusRegister, out var status)
             || status == byte.MaxValue
             || !AcpiEmbeddedControllerAccessUtilities.TryReadBiosMailboxRegister(externalAccess , BiosMailboxArgument1Register, out temperatureRaw))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Attempts to execute BIOS mailbox command.
        /// </summary>
        /// <param name="externalAccess">The external access used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="fanIndex">The fan index used by the operation.</param>
        /// <param name="first">When this method returns, contains the first result.</param>
        /// <param name="second">When this method returns, contains the second result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryExecuteBiosMailboxCommand(
            IAcpiEmbeddedControllerExternalAccess externalAccess,
            byte command,
            byte fanIndex,
            out byte first,
            out byte second)
        {
            first  = 0;
            second = 0;

            if (!AcpiEmbeddedControllerAccessUtilities.TryWaitBiosMailboxReady(externalAccess)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(externalAccess, BiosMailboxArgument0Register, command)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(externalAccess, BiosMailboxArgument1Register, fanIndex)
             || !AcpiEmbeddedControllerAccessUtilities.TryWriteBiosMailboxRegister(externalAccess, BiosMailboxStatusRegister   , BiosMailboxExecuteCommand)
             || !AcpiEmbeddedControllerAccessUtilities.TryWaitBiosMailboxReady(externalAccess)
             || !AcpiEmbeddedControllerAccessUtilities.TryReadBiosMailboxRegister (externalAccess, BiosMailboxArgument0Register, out first)
             || !AcpiEmbeddedControllerAccessUtilities.TryReadBiosMailboxRegister (externalAccess, BiosMailboxArgument1Register, out second))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Determines whether valid raw value.
        /// </summary>
        /// <param name="raw">The raw used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsValidRawValue(uint raw, AcpiEcDescriptor descriptor)
        {
            return raw >= descriptor.MinimumRawValue
                && raw <= descriptor.MaximumRawValue
                && (!descriptor.InvalidRawValue.HasValue || raw != descriptor.InvalidRawValue.Value);
        }

        /// <summary>
        /// Processes combine descriptors for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="descriptorGroups">The descriptor groups used by the operation.</param>
        /// <returns>The combine descriptors entries.</returns>
        private static AcpiEcDescriptor[] CombineDescriptors(params AcpiEcDescriptor[][] descriptorGroups)
        {
            int descriptorCount = 0;

            foreach (var descriptorGroup in descriptorGroups)
            {
                descriptorCount += descriptorGroup.Length;
            }

            var descriptors = new AcpiEcDescriptor[descriptorCount];
            int offset      = 0;

            foreach (var descriptorGroup in descriptorGroups)
            {
                Array.Copy(descriptorGroup, 0, descriptors, offset, descriptorGroup.Length);

                offset += descriptorGroup.Length;
            }

            return descriptors;
        }

        /// <summary>
        /// Processes limit descriptors for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="descriptors">The descriptors used by the operation.</param>
        /// <param name="descriptorCount">The descriptor count used by the operation.</param>
        /// <returns>The limit descriptors entries.</returns>
        private static AcpiEcDescriptor[] LimitDescriptors(AcpiEcDescriptor[] descriptors, int descriptorCount)
        {
            if (descriptorCount >= descriptors.Length)
            {
                return descriptors;
            }

            var limitedDescriptors = new AcpiEcDescriptor[descriptorCount];

            Array.Copy(descriptors, limitedDescriptors, descriptorCount);

            return limitedDescriptors;
        }

        /// <summary>
        /// Processes available on products for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="productPatterns">The product patterns used by the operation.</param>
        /// <returns>The value produced by available on products.</returns>
        private static AcpiEcDescriptor AvailableOnProducts(AcpiEcDescriptor descriptor, params string[] productPatterns)
        {
            return descriptor.WithAvailability(requiredProductPatterns: productPatterns);
        }

        /// <summary>
        /// Processes excluded on products for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="productPatterns">The product patterns used by the operation.</param>
        /// <returns>The value produced by excluded on products.</returns>
        private static AcpiEcDescriptor ExcludedOnProducts(AcpiEcDescriptor descriptor, params string[] productPatterns)
        {
            return descriptor.WithAvailability(excludedProductPatterns: productPatterns);
        }

        /// <summary>
        /// Processes excluded on vendors for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <param name="vendorPatterns">The vendor patterns used by the operation.</param>
        /// <returns>The value produced by excluded on vendors.</returns>
        private static AcpiEcDescriptor ExcludedOnVendors(AcpiEcDescriptor descriptor, params string[] vendorPatterns)
        {
            return descriptor.WithAvailability(excludedVendorPatterns: vendorPatterns);
        }

        /// <summary>
        /// Creates the standard fan table for EVGA.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaStandardFanTable()
        {
            return new[]
            {
                StandardWordFan(0, "CPU1", 0xA0, ushort.MaxValue),
                StandardWordFan(1, "CPU2", 0xA2, ushort.MaxValue),
                StandardWordFan(2, "CHA" , 0xA4, ushort.MaxValue),
                StandardWordFan(3, "PWR" , 0xA8, ushort.MaxValue),
                StandardWordFan(4, "AUX" , 0xAA, ushort.MaxValue),
                StandardWordFan(5, "SYS1", 0xA6, ushort.MaxValue),
                StandardWordFan(6, "SYS2", 0xAC, ushort.MaxValue),
                StandardWordFan(7, "SYS3", 0xAE, ushort.MaxValue),
            };
        }

        /// <summary>
        /// Creates the pump fan table for EVGA.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaPumpFanTable()
        {
            return new[]
            {
                StandardWordFan(0, "CPU1", 0xA0, ushort.MaxValue),
                StandardWordFan(1, "CPU2", 0xA2, ushort.MaxValue),
                StandardWordFan(2, "CHA" , 0xA4, ushort.MaxValue),
                StandardWordFan(3, "SYS1", 0xA6, ushort.MaxValue),
                StandardWordFan(4, "PWR" , 0xA8, ushort.MaxValue),
                StandardWordFan(5, "AUX" , 0xAA, ushort.MaxValue),
                StandardWordFan(6, "PUMP", 0xAC, ushort.MaxValue),
                StandardWordFan(7, "SYS2", 0xAE, ushort.MaxValue),
            };
        }

        /// <summary>
        /// Creates the dual pump fan table for EVGA.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaDualPumpFanTable()
        {
            return new[]
            {
                StandardWordFan(0, "CPU1" , 0xA0, ushort.MaxValue),
                StandardWordFan(1, "CPU2" , 0xA2, ushort.MaxValue),
                StandardWordFan(2, "CHA"  , 0xA4, ushort.MaxValue),
                StandardWordFan(3, "SYS"  , 0xA6, ushort.MaxValue),
                StandardWordFan(4, "PWR"  , 0xA8, ushort.MaxValue),
                StandardWordFan(5, "AUX"  , 0xAA, ushort.MaxValue),
                StandardWordFan(6, "PUMP1", 0xAC, ushort.MaxValue),
                StandardWordFan(7, "PUMP2", 0xAE, ushort.MaxValue),
            };
        }

        /// <summary>
        /// Creates the primary temperature table for EVGA.
        /// </summary>
        /// <param name="descriptorCount">The descriptor count used by the operation.</param>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaPrimaryTemperatureTable(int descriptorCount = 8)
        {
            return LimitDescriptors(
                new[]
                {
                    ByteTemperature(0, "CPU"         , 0x7D, byte.MaxValue, 0),
                    ByteTemperature(1, "VREG PWM"    , 0x7E, byte.MaxValue, 0),
                    ByteTemperature(2, "System"      , 0x7F, byte.MaxValue, 0),
                    ByteTemperature(3, "ATX 6P/PCIe" , 0x80, byte.MaxValue, 0),
                    ByteTemperature(4, "M.2 KEY-M(1)", 0x81, byte.MaxValue, 0),
                    ByteTemperature(5, "M.2 KEY-M(2)", 0x82, byte.MaxValue, 0),
                    ByteTemperature(6, "VDIMM VRM"   , 0x83, byte.MaxValue, 0),
                    ByteTemperature(7, "PCH"         , 0x84, byte.MaxValue, 0),
                },
                descriptorCount);
        }

        /// <summary>
        /// Creates the high-end temperature table for EVGA.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaHighEndTemperatureTable()
        {
            return new[]
            {
                ByteTemperature(0, "CPU"         , 0x7D, byte.MaxValue, 0),
                ByteTemperature(1, "VREG PWM"    , 0x7E, byte.MaxValue, 0),
                ByteTemperature(2, "System"      , 0x7F, byte.MaxValue, 0),
                ByteTemperature(3, "Ext. Thermal", 0x80, byte.MaxValue, 0),
                ByteTemperature(4, "VDIMM VRM"   , 0x83, byte.MaxValue, 0),
                ByteTemperature(5, "PCH"         , 0x84, byte.MaxValue, 0),
            };
        }

        /// <summary>
        /// Creates the Intel voltage table for EVGA.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaIntelVoltageTable()
        {
            return new[]
            {
                LittleEndianWordVoltage( 0, "CPU VCore"        , 0x54),
                LittleEndianWordVoltage( 1, "VSA"              , 0x60),
                LittleEndianWordVoltage( 2, "VCCIO"            , 0x62),
                LittleEndianWordVoltage( 3, "+1.8V"            , 0x52),
                LittleEndianWordVoltage( 4, "+3.3V"            , 0x5E),
                LittleEndianWordVoltage( 5, "3.3V EC"          , 0x50),
                LittleEndianWordVoltage( 6, "+5V"              , 0x58),
                LittleEndianWordVoltage( 7, "+5V Standby"      , 0x74),
                LittleEndianWordVoltage( 8, "+12V"             , 0x5C),
                LittleEndianWordVoltage( 9, "+12V FLT CPU"     , 0x76),
                LittleEndianWordVoltage(10, "VGT"              , 0x6A),
                LittleEndianWordVoltage(11, "PCH"              , 0x5A),
                LittleEndianWordVoltage(12, "VCCST"            , 0x64),
                LittleEndianWordVoltage(13, "VCCPLL"           , 0x66),
                LittleEndianWordVoltage(14, "VCCPLL_OC"        , 0x68),
                LittleEndianWordVoltage(15, "DIMM"             , 0x56),
                LittleEndianWordVoltage(16, "DIMM VTT"         , 0x6C),
                LittleEndianWordVoltage(17, "DMI PLL"          , 0x6E),
                LittleEndianWordVoltage(18, "USB/PCIe PLL"     , 0x70),
                LittleEndianWordVoltage(19, "BCLK PLL"         , 0x72),
                LittleEndianWordVoltage(20, "DIMM CA CPU VrefA", 0x78),
                LittleEndianWordVoltage(21, "DIMM DQ CPU VrefB", 0x7A),
            };
        }

        /// <summary>
        /// Creates the voltage table for EVGA SR-3 DARK.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaSr3DarkVoltageTable()
        {
            return new[]
            {
                LittleEndianWordVoltage( 0, "CPU VCore"   , 0x54),
                LittleEndianWordVoltage( 1, "VSA"         , 0x60),
                LittleEndianWordVoltage( 2, "VCCIO"       , 0x62),
                LittleEndianWordVoltage( 3, "+1.8V"       , 0x52),
                LittleEndianWordVoltage( 4, "+3.3V"       , 0x5E),
                LittleEndianWordVoltage( 5, "3.3V EC"     , 0x50),
                LittleEndianWordVoltage( 6, "+5V"         , 0x58),
                LittleEndianWordVoltage( 7, "+5V Standby" , 0x74),
                LittleEndianWordVoltage( 8, "+12V"        , 0x5C),
                LittleEndianWordVoltage( 9, "+12V_FLT CPU", 0x76),
                LittleEndianWordVoltage(10, "PCH"         , 0x5A),
                LittleEndianWordVoltage(11, "DIMM 0/1/2"  , 0x56),
                LittleEndianWordVoltage(12, "DIMM 3/4/5"  , 0x6E),
                LittleEndianWordVoltage(13, "USB/PCIe PLL", 0x70),
                LittleEndianWordVoltage(14, "VCCACLK"     , 0x72),
            };
        }

        /// <summary>
        /// Creates the voltage table for EVGA Z590 FTW.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaZ590FtwVoltageTable()
        {
            return new[]
            {
                LittleEndianWordVoltage( 0, "CPU VCore", 0x54),
                LittleEndianWordVoltage( 1, "VSA"      , 0x60),
                LittleEndianWordVoltage( 2, "VCCIO"    , 0x62),
                LittleEndianWordVoltage( 3, "+1.8V"    , 0x52),
                LittleEndianWordVoltage( 4, "+3.3V"    , 0x5E),
                LittleEndianWordVoltage( 5, "3.3V EC"  , 0x50),
                LittleEndianWordVoltage( 6, "+5V"      , 0x58),
                LittleEndianWordVoltage( 7, "+12V"     , 0x5C),
                LittleEndianWordVoltage( 8, "VGT"      , 0x6A),
                LittleEndianWordVoltage( 9, "PCH"      , 0x5A),
                LittleEndianWordVoltage(10, "VCCST"    , 0x64),
                LittleEndianWordVoltage(11, "VCCPLL"   , 0x66),
                LittleEndianWordVoltage(12, "VCCPLL_OC", 0x68),
                LittleEndianWordVoltage(13, "DIMM"     , 0x56),
                LittleEndianWordVoltage(14, "VCCIO AUX", 0x6C),
            };
        }

        /// <summary>
        /// Creates the voltage table for EVGA Z590 DARK.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaZ590DarkVoltageTable()
        {
            return new[]
            {
                LittleEndianWordVoltage( 0, "CPU VCore" , 0x54),
                LittleEndianWordVoltage( 1, "VSA"       , 0x60),
                LittleEndianWordVoltage( 2, "VCCIO"     , 0x62),
                LittleEndianWordVoltage( 3, "+1.8V"     , 0x52),
                LittleEndianWordVoltage( 4, "+3.3V"     , 0x5E),
                LittleEndianWordVoltage( 5, "3.3V EC"   , 0x50),
                LittleEndianWordVoltage( 6, "+5V"       , 0x58),
                LittleEndianWordVoltage( 7, "+12V"      , 0x5C),
                LittleEndianWordVoltage( 8, "VGT"       , 0x6A),
                LittleEndianWordVoltage( 9, "PCH"       , 0x5A),
                LittleEndianWordVoltage(10, "VCCST"     , 0x64),
                LittleEndianWordVoltage(11, "VCCPLL"    , 0x66),
                LittleEndianWordVoltage(12, "VCCPLL_OC" , 0x68),
                LittleEndianWordVoltage(13, "DIMM"      , 0x56),
                LittleEndianWordVoltage(14, "VSM_VTTC01", 0x6C),
                LittleEndianWordVoltage(15, "VCCIO AUX" , 0x74),
                LittleEndianWordVoltage(16, "VCCSTG"    , 0x76),
            };
        }

        /// <summary>
        /// Creates the AMD voltage table for EVGA.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaAmdVoltageTable()
        {
            return new[]
            {
                LittleEndianWordVoltage( 0, "CPU VCore"    , 0x54),
                LittleEndianWordVoltage( 1, "CPU_SOC"      , 0x6A),
                LittleEndianWordVoltage( 2, "DIMM"         , 0x56),
                LittleEndianWordVoltage( 3, "1.8V PLL"     , 0x76),
                LittleEndianWordVoltage( 4, "CPU 1.8V ALW" , 0x60),
                LittleEndianWordVoltage( 5, "SB 1.8V_ALW"  , 0x5A),
                LittleEndianWordVoltage( 6, "SB_CLDO"      , 0x64),
                LittleEndianWordVoltage( 7, "SB_SOC_ALW"   , 0x68),
                LittleEndianWordVoltage( 8, "SB_SOC"       , 0x70),
                LittleEndianWordVoltage( 9, "VDDP"         , 0x62),
                LittleEndianWordVoltage(10, "VDDP_ALW"     , 0x66),
                LittleEndianWordVoltage(11, "MEM_VTT"      , 0x6C),
                LittleEndianWordVoltage(12, "MEM_VPP"      , 0x6E),
                LittleEndianWordVoltage(13, "MEM_VREF_A"   , 0x78),
                LittleEndianWordVoltage(14, "MEM_VREF_B"   , 0x7A),
                LittleEndianWordVoltage(15, "+3.3V"        , 0x5E),
                LittleEndianWordVoltage(16, "+3.3V EC"     , 0x50),
                LittleEndianWordVoltage(17, "+3.3V Chipset", 0x52),
                LittleEndianWordVoltage(18, "CPU 3.3V ALW" , 0x74),
                LittleEndianWordVoltage(19, "+5V"          , 0x58),
                LittleEndianWordVoltage(20, "+12V"         , 0x5C),
            };
        }

        /// <summary>
        /// Creates the high-end voltage table for EVGA.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] EvgaHighEndVoltageTable()
        {
            return new[]
            {
                LittleEndianWordVoltage( 0, "CPU VCore"    , 0x54),
                LittleEndianWordVoltage( 1, "CPU VCCIN AUX", 0x60),
                LittleEndianWordVoltage( 2, "CPU 1.8V"     , 0x62),
                LittleEndianWordVoltage( 3, "CPU 1.05V"    , 0x64),
                LittleEndianWordVoltage( 4, "CPU VDD2"     , 0x56),
                LittleEndianWordVoltage( 5, "PCH 0.82V"    , 0x66),
                LittleEndianWordVoltage( 6, "PCH 1.8V"     , 0x52),
                LittleEndianWordVoltage( 7, "PCH 1.05V"    , 0x5A),
                LittleEndianWordVoltage( 8, "+3.3V"        , 0x5E),
                LittleEndianWordVoltage( 9, "+3.3V EC"     , 0x50),
                LittleEndianWordVoltage(10, "+5V"          , 0x58),
                LittleEndianWordVoltage(11, "+12V"         , 0x5C),
                LittleEndianWordVoltage(12, "VGT"          , 0x6A),
            };
        }

        /// <summary>
        /// Creates the fan table for Intel NUC Kaby Lake-Y.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucKabyLakeYFanTable()
        {
            return new[]
            {
                IntelNucFirmwareBigEndianWordFan(0, "Slot Fan", 18),
            };
        }

        /// <summary>
        /// Creates the fan table shared by the applicable Intel NUC models.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucSharedFanTable()
        {
            return new[]
            {
                IntelNucFirmwareBigEndianWordFan(0, "CPU", 264),
            };
        }

        /// <summary>
        /// Creates the fan table for Intel NUC Home, Business and Mainstream-G models.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucHomeBusinessMainstreamGFanTable()
        {
            return new[]
            {
                IntelNucFirmwareBigEndianWordFan(0, "Fan", 17),
            };
        }

        /// <summary>
        /// Creates the fan table for Intel NUC 8 Hades Canyon.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc8HadesCanyonFanTable()
        {
            return new[]
            {
                IntelNucFirmwareBigEndianWordFan(0, "Fan1", 18),
                IntelNucFirmwareBigEndianWordFan(1, "Fan2", 20),
            };
        }

        /// <summary>
        /// Creates the fan table for the Intel NUC three-fan layout.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucThreeFanLayoutFanTable()
        {
            return new[]
            {
                IntelNucFirmwareDynamicFan(0, false),
                IntelNucFirmwareDynamicFan(1, false),
                IntelNucFirmwareDynamicFan(2, false),
            };
        }

        /// <summary>
        /// Creates the fan table for the Intel NUC six-fan layout.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucSixFanLayoutFanTable()
        {
            return new[]
            {
                IntelNucFirmwareDynamicFan(0, true),
                IntelNucFirmwareDynamicFan(1, true),
                IntelNucFirmwareDynamicFan(2, true),
                IntelNucFirmwareDynamicFan(3, true),
                IntelNucFirmwareDynamicFan(4, true),
                IntelNucFirmwareDynamicFan(5, true),
            };
        }

        /// <summary>
        /// Creates the temperature table for Intel NUC Kaby Lake-Y.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucKabyLakeYTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareByteTemperature(0, "CPU" , 2),
                IntelNucFirmwareByteTemperature(1, "PCH" , 3),
                IntelNucFirmwareByteTemperature(2, "HDD" , 4),
                IntelNucFirmwareByteTemperature(3, "DIMM", 5),
            };
        }

        /// <summary>
        /// Creates the temperature table for Intel NUC6 CAY.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc6CayTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareByteTemperature(0, "VR"         , 260),
                IntelNucFirmwareByteTemperature(1, "Motherboard", 261),
            };
        }

        /// <summary>
        /// Creates the temperature table for Intel NUC7 BN.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc7BnTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareByteTemperature(0, "CPU"        , 258),
                IntelNucFirmwareByteTemperature(1, "PCH"        , 259),
                IntelNucFirmwareByteTemperature(2, "Memory"     , 260),
                IntelNucFirmwareByteTemperature(3, "Motherboard", 261),
            };
        }

        /// <summary>
        /// Creates the temperature table for Intel NUC 8 Home.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc8HomeTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareByteTemperature(0, "CPU"        , 19),
                IntelNucFirmwareByteTemperature(1, "PCH"        , 20),
                IntelNucFirmwareByteTemperature(2, "Motherboard", 28),
                IntelNucFirmwareByteTemperature(3, "CPU VR"     , 29),
                IntelNucFirmwareByteTemperature(4, "GPU"        , 30),
            };
        }

        /// <summary>
        /// Creates the temperature table for Intel NUC 8 Hades Canyon.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc8HadesCanyonTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareByteTemperature(0, "CPU"             , 22),
                IntelNucFirmwareByteTemperature(1, "PCH"             , 23),
                IntelNucFirmwareByteTemperature(2, "SSD1/Memory"     , 24),
                IntelNucFirmwareByteTemperature(3, "SSD2/Motherboard", 25),
            };
        }

        /// <summary>
        /// Creates the temperature table for Intel NUC 7 Essential.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc7EssentialTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareByteTemperature(0, "VR"         , 260),
                IntelNucFirmwareByteTemperature(1, "DIMM"       , 261),
                IntelNucFirmwareByteTemperature(2, "Motherboard", 262),
            };
        }

        /// <summary>
        /// Creates the temperature table for Intel NUC 8 BE.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc8BeTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareByteTemperature(0, "VR"         , 260),
                IntelNucFirmwareByteTemperature(1, "DIMM"       , 261),
                IntelNucFirmwareByteTemperature(2, "Motherboard", 262),
                IntelNucFirmwareByteTemperature(4, "PCH"        , 259),
            };
        }

        /// <summary>
        /// Creates the temperature table for the Intel NUC three-fan layout.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucThreeFanLayoutTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareDynamicTemperature(0, false),
                IntelNucFirmwareDynamicTemperature(1, false),
                IntelNucFirmwareDynamicTemperature(2, false),
                IntelNucFirmwareSignedByteTemperature(20, "CPU" , 11, false),
                IntelNucFirmwareSignedByteTemperature(21, "dGPU", 10, false),
                IntelNucFirmwareSignedByteTemperature(22, "PCH" , 12, false),
            };
        }

        /// <summary>
        /// Creates the temperature table for the Intel NUC six-fan layout.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucSixFanLayoutTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareDynamicTemperature(0, true),
                IntelNucFirmwareDynamicTemperature(1, true),
                IntelNucFirmwareDynamicTemperature(2, true),
                IntelNucFirmwareDynamicTemperature(3, true),
                IntelNucFirmwareDynamicTemperature(4, true),
                IntelNucFirmwareDynamicTemperature(5, true),
                IntelNucFirmwareSignedByteTemperature(20, "CPU" , 14, true),
                IntelNucFirmwareSignedByteTemperature(21, "dGPU", 13, true),
                IntelNucFirmwareSignedByteTemperature(22, "PCH" , 15, true),
            };
        }

        /// <summary>
        /// Creates the temperature table for Intel NUC 8 Mainstream-G.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc8MainstreamGTemperatureTable()
        {
            return new[]
            {
                IntelNucFirmwareByteTemperature(0, "CPU"        , 19),
                IntelNucFirmwareByteTemperature(1, "PCH"        , 20),
                IntelNucFirmwareByteTemperature(2, "Motherboard", 28),
                IntelNucFirmwareByteTemperature(3, "CPU VR"     , 29),
                IntelNucFirmwareByteTemperature(4, "GPU"        , 30),
                IntelNucFirmwareByteTemperature(5, "GPU VR"     , 4 ),
            };
        }

        /// <summary>
        /// Creates the voltage table for Intel NUC Kaby Lake-Y.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucKabyLakeYVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareWordVoltage(0, "VIN"  , 6 ),
                IntelNucFirmwareWordVoltage(1, "Vcore", 8 ),
                IntelNucFirmwareWordVoltage(2, "VDIMM", 10),
                IntelNucFirmwareWordVoltage(3, "Vcc3" , 12),
                IntelNucFirmwareWordVoltage(4, "VCCIO", 14),
            };
        }

        /// <summary>
        /// Creates the voltage table for Intel NUC6 CAY.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc6CayVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareWordVoltage(0, "CPU1 INPUT", 274),
                IntelNucFirmwareWordVoltage(1, "SDRAM"     , 276),
                IntelNucFirmwareWordVoltage(2, "+3.3V"     , 278),
                IntelNucFirmwareWordVoltage(3, "+5.0V"     , 280),
            };
        }

        /// <summary>
        /// Creates the voltage table for Intel NUC7 BN.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc7BnVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareWordVoltage(0, "CPU1 INPUT", 274),
                IntelNucFirmwareWordVoltage(1, "SDRAM"     , 276),
                IntelNucFirmwareWordVoltage(2, "CPU I/O"   , 280),
            };
        }

        /// <summary>
        /// Creates the voltage table for Intel NUC 8 Home.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc8HomeVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareWordVoltage(0, "CPU Core", 8 ),
                IntelNucFirmwareWordVoltage(1, "DIMM"    , 10),
                IntelNucFirmwareWordVoltage(2, "DC In"   , 12),
            };
        }

        /// <summary>
        /// Creates the voltage table for Intel NUC 8 Hades Canyon.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc8HadesCanyonVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareWordVoltage(0, "CPU"  , 6 ),
                IntelNucFirmwareWordVoltage(1, "DIMM" , 8 ),
                IntelNucFirmwareWordVoltage(2, "DC In", 10),
            };
        }

        /// <summary>
        /// Creates the voltage table for Intel NUC 7 Essential.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc7EssentialVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareWordVoltage(0, "VIN"      , 272),
                IntelNucFirmwareWordVoltage(1, "Vcore"    , 274),
                IntelNucFirmwareWordVoltage(2, "VDIMM"    , 276),
                IntelNucFirmwareWordVoltage(3, "+3.3V"    , 278),
                IntelNucFirmwareWordVoltage(4, "Vcc +5.0V", 280),
            };
        }

        /// <summary>
        /// Creates the voltage table for Intel NUC 8 BE.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc8BeVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareWordVoltage(0, "V5VSB", 272),
                IntelNucFirmwareWordVoltage(1, "Vcore", 274),
                IntelNucFirmwareWordVoltage(2, "VDIMM", 276),
                IntelNucFirmwareWordVoltage(3, "+3.3V", 278),
                IntelNucFirmwareWordVoltage(4, "VCCIO", 280),
            };
        }

        /// <summary>
        /// Creates the voltage table for the Intel NUC three-fan layout.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucThreeFanLayoutVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareDynamicVoltage(0, false),
                IntelNucFirmwareDynamicVoltage(1, false),
                IntelNucFirmwareDynamicVoltage(2, false),
                IntelNucFirmwareDynamicVoltage(3, false),
                IntelNucFirmwareDynamicVoltage(4, false),
            };
        }

        /// <summary>
        /// Creates the voltage table for the Intel NUC six-fan layout.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNucSixFanLayoutVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareDynamicVoltage(0, true),
                IntelNucFirmwareDynamicVoltage(1, true),
                IntelNucFirmwareDynamicVoltage(2, true),
                IntelNucFirmwareDynamicVoltage(3, true),
                IntelNucFirmwareDynamicVoltage(4, true),
                IntelNucFirmwareDynamicVoltage(5, true),
            };
        }

        /// <summary>
        /// Creates the voltage table for Intel NUC 8 Mainstream-G.
        /// </summary>
        /// <returns>The sensor descriptors.</returns>
        private static AcpiEcDescriptor[] IntelNuc8MainstreamGVoltageTable()
        {
            return new[]
            {
                IntelNucFirmwareWordVoltage(0, "CPU Core", 8 ),
                IntelNucFirmwareWordVoltage(1, "DIMM"    , 10),
                IntelNucFirmwareWordVoltage(2, "DC In"   , 12),
                IntelNucFirmwareWordVoltage(3, "GPU Core", 14),
                IntelNucFirmwareWordVoltage(4, "DC In"   , 64),
            };
        }

        /// <summary>
        /// Processes byte temperature for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The value produced by byte temperature.</returns>
        private static AcpiEcDescriptor ByteTemperature(int channelIndex, string name, byte register)
        {
            return ByteTemperature(channelIndex, name, register, 125);
        }

        /// <summary>
        /// Processes byte temperature for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="maximumRawValue">The maximum raw value used by the operation.</param>
        /// <param name="minimumRawValue">The minimum raw value used by the operation.</param>
        /// <param name="invalidRawValue">The invalid raw value used by the operation.</param>
        /// <returns>The value produced by byte temperature.</returns>
        private static AcpiEcDescriptor ByteTemperature(
            int channelIndex,
            string name,
            byte register,
            ushort maximumRawValue,
            ushort minimumRawValue = 1,
            ushort invalidRawValue = ushort.MaxValue)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.TEMP{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.ByteTemperature,
                maximumRawValue,
                1,
                HardwareUnits.Celsius,
                0,
                minimumRawValue,
                AcpiEmbeddedControllerExternalAccessKind.None,
                invalidRawValue);
        }

        /// <summary>
        /// Processes byte temperature with half flag for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="flagRegister">The flag register used by the operation.</param>
        /// <returns>The value produced by byte temperature with half flag.</returns>
        private static AcpiEcDescriptor ByteTemperatureWithHalfFlag(int channelIndex, string name, byte register, byte flagRegister)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.TEMP{channelIndex + 1}",
                name,
                register,
                flagRegister,
                AcpiEcDecodeMode.ByteTemperatureWithHalfFlag,
                byte.MaxValue,
                1,
                HardwareUnits.Celsius,
                0,
                0);
        }

        /// <summary>
        /// Creates a descriptor for a byte temperature channel on the ASUS EC.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns>The temperature channel descriptor.</returns>
        private static AcpiEcDescriptor AsusWmiByteTemperature(int channelIndex)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.F0EC0502.TEMP{channelIndex + 1}",
                $"Temp{channelIndex + 1}",
                0,
                (byte)channelIndex,
                AcpiEcDecodeMode.AsusWmiByteTemperature,
                byte.MaxValue,
                1,
                HardwareUnits.Celsius,
                0,
                0,
                invalidRawValue: null);
        }

        /// <summary>
        /// Creates a descriptor for a flow channel on the ASUS EC.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns>The flow channel descriptor.</returns>
        private static AcpiEcDescriptor AsusWmiFlow(int channelIndex)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Flow,
                $"{SensorIDPrefix}.F0EC0502.FLOW{channelIndex + 1}",
                $"Flow{channelIndex + 1}",
                0,
                (byte)channelIndex,
                AcpiEcDecodeMode.AsusWmiFlow,
                ushort.MaxValue,
                1,
                "l/m",
                0,
                0,
                invalidRawValue: null);
        }

        /// <summary>
        /// Processes byte voltage for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The value produced by byte voltage.</returns>
        private static AcpiEcDescriptor ByteVoltage(int channelIndex, string name, byte register)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Voltage,
                $"{SensorIDPrefix}.VIN{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.ByteVoltage,
                byte.MaxValue,
                ByteVoltageDivisor,
                HardwareUnits.Volts,
                0,
                0);
        }

        /// <summary>
        /// Processes little endian word voltage for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The value produced by little endian word voltage.</returns>
        private static AcpiEcDescriptor LittleEndianWordVoltage(int channelIndex, string name, byte register)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Voltage,
                $"{SensorIDPrefix}.VIN{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.LittleEndianWordVoltage,
                ushort.MaxValue,
                WordVoltageDivisor,
                HardwareUnits.Volts,
                0,
                0);
        }

        /// <summary>
        /// Processes scaled byte voltage for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="voltageScaleMilli">The voltage scale milli used by the operation.</param>
        /// <returns>The value produced by scaled byte voltage.</returns>
        private static AcpiEcDescriptor ScaledByteVoltage(int channelIndex, string name, byte register, int voltageScaleMilli)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Voltage,
                $"{SensorIDPrefix}.VIN{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.ScaledByteVoltage,
                byte.MaxValue,
                voltageScaleMilli,
                HardwareUnits.Volts,
                AsusP7P55DByteVoltageDivisor,
                0);
        }

        /// <summary>
        /// Processes byte with low bits voltage for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="lowBitsRegister">The low bits register used by the operation.</param>
        /// <returns>The value produced by byte with low bits voltage.</returns>
        private static AcpiEcDescriptor ByteWithLowBitsVoltage(int channelIndex, string name, byte register, byte lowBitsRegister)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Voltage,
                $"{SensorIDPrefix}.VIN{channelIndex + 1}",
                name,
                register,
                lowBitsRegister,
                AcpiEcDecodeMode.ByteWithLowBitsVoltage,
                AsusP7P55DLowBitsVoltageMaximumRaw,
                AsusP7P55DLowBitsVoltageDivisor,
                HardwareUnits.Volts,
                0,
                0);
        }

        /// <summary>
        /// Processes little endian deci kelvin temperature for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <returns>The value produced by little endian deci kelvin temperature.</returns>
        private static AcpiEcDescriptor LittleEndianDeciKelvinTemperature(int channelIndex, string name, byte register)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.TEMP{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.LittleEndianDeciKelvinTemperature,
                ushort.MaxValue - 1,
                1,
                HardwareUnits.Celsius);
        }

        /// <summary>
        /// Processes standard word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="maximumRawValue">The maximum raw value used by the operation.</param>
        /// <returns>The value produced by standard word fan.</returns>
        private static AcpiEcDescriptor StandardWordFan(int channelIndex, string name, byte register, ushort maximumRawValue)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.StandardWordFan,
                maximumRawValue,
                1,
                HardwareUnits.RevolutionsPerMinute,
                0,
                0,
                invalidRawValue: null);
        }

        /// <summary>
        /// Processes big endian word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="maximumRawValue">The maximum raw value used by the operation.</param>
        /// <returns>The value produced by big endian word fan.</returns>
        private static AcpiEcDescriptor BigEndianWordFan(int channelIndex, string name, byte register, ushort maximumRawValue)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.BigEndianWordFan,
                maximumRawValue,
                1,
                HardwareUnits.RevolutionsPerMinute,
                0,
                0,
                invalidRawValue: null);
        }

        /// <summary>
        /// Processes BIOS mailbox word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by BIOS mailbox word fan.</returns>
        private static AcpiEcDescriptor BiosMailboxWordFan(int channelIndex, string name)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                BiosMailboxRawFanCommand,
                (byte)channelIndex,
                AcpiEcDecodeMode.BiosMailboxWordFan,
                ushort.MaxValue - 1,
                1,
                HardwareUnits.RevolutionsPerMinute);
        }

        /// <summary>
        /// Processes BIOS mailbox divisor fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by BIOS mailbox divisor fan.</returns>
        private static AcpiEcDescriptor BiosMailboxDivisorFan(int channelIndex, string name)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                BiosMailboxDivisorFanCommand,
                (byte)channelIndex,
                AcpiEcDecodeMode.BiosMailboxDivisorWordFan,
                ushort.MaxValue - 1,
                1,
                HardwareUnits.RevolutionsPerMinute);
        }

        /// <summary>
        /// Processes BIOS mailbox byte temperature for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns>The value produced by BIOS mailbox byte temperature.</returns>
        private static AcpiEcDescriptor BiosMailboxByteTemperature(int channelIndex)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.TEMP{channelIndex + 1}",
                $"Temp {channelIndex}",
                BiosMailboxTemperatureCommand,
                (byte)channelIndex,
                AcpiEcDecodeMode.BiosMailboxByteTemperature,
                AsusTableTemperatureMaximumRaw,
                1,
                HardwareUnits.Celsius);
        }

        /// <summary>
        /// Processes port mailbox word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <returns>The value produced by port mailbox word fan.</returns>
        private static AcpiEcDescriptor PortMailboxWordFan(int channelIndex, string name, uint command)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                (ushort)(command & 0xFFFF),
                (byte)(command >> 16),
                AcpiEcDecodeMode.PortMailboxWordFan,
                ushort.MaxValue,
                1,
                HardwareUnits.RevolutionsPerMinute,
                0,
                0,
                invalidRawValue: null);
        }

        /// <summary>
        /// Processes port mailbox word temperature for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <returns>The value produced by port mailbox word temperature.</returns>
        private static AcpiEcDescriptor PortMailboxWordTemperature(int channelIndex, string name, uint command)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.TEMP{channelIndex + 1}",
                name,
                (ushort)(command & 0xFFFF),
                (byte)(command >> 16),
                AcpiEcDecodeMode.PortMailboxWordTemperature,
                ushort.MaxValue,
                AsusPortMailboxTemperatureDivisor,
                HardwareUnits.Celsius,
                0,
                0);
        }

        /// <summary>
        /// Processes port mailbox byte voltage for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="voltageScaleMilli">The voltage scale milli used by the operation.</param>
        /// <returns>The value produced by port mailbox byte voltage.</returns>
        private static AcpiEcDescriptor PortMailboxByteVoltage(int channelIndex, string name, uint command, int voltageScaleMilli)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Voltage,
                $"{SensorIDPrefix}.VIN{channelIndex + 1}",
                name,
                (ushort)(command & 0xFFFF),
                (byte)(command >> 16),
                AcpiEcDecodeMode.PortMailboxByteVoltage,
                byte.MaxValue,
                voltageScaleMilli,
                HardwareUnits.Volts,
                AsusPortMailboxVoltageDivisor,
                0);
        }

        /// <summary>
        /// Processes GIGABYTE EC mailbox word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <returns>The value produced by GIGABYTE EC mailbox word fan.</returns>
        private static AcpiEcDescriptor GigabyteEcMailboxWordFan(int channelIndex, string name, ushort command)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                command,
                0,
                AcpiEcDecodeMode.GigabyteEcMailboxWordFan,
                ushort.MaxValue,
                1,
                HardwareUnits.RevolutionsPerMinute,
                0,
                0,
                invalidRawValue: null);
        }

        /// <summary>
        /// Processes GIGABYTE EC mailbox byte temperature for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <returns>The value produced by GIGABYTE EC mailbox byte temperature.</returns>
        private static AcpiEcDescriptor GigabyteEcMailboxByteTemperature(int channelIndex, string name, ushort command)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.TEMP{channelIndex + 1}",
                name,
                command,
                0,
                AcpiEcDecodeMode.GigabyteEcMailboxByteTemperature,
                GigabyteEcMailboxTemperatureMaximumRaw,
                1,
                HardwareUnits.Celsius,
                0,
                0);
        }

        /// <summary>
        /// Processes MMIO word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="registerOffset">The register offset used by the operation.</param>
        /// <param name="mmioReadKind">The MMIO read kind used by the operation.</param>
        /// <returns>The value produced by MMIO word fan.</returns>
        private static AcpiEcDescriptor MmioWordFan(
            int channelIndex,
            string name,
            uint registerOffset,
            EmbeddedControllerMmioReadKind mmioReadKind)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                (ushort)(registerOffset & 0xFFFF),
                (byte)channelIndex,
                AcpiEcDecodeMode.MmioWordFan,
                ushort.MaxValue,
                1,
                HardwareUnits.RevolutionsPerMinute,
                0,
                0,
                invalidRawValue: null,
                mmioReadKind: mmioReadKind,
                mmioRegisterOffset: registerOffset);
        }

        /// <summary>
        /// Processes Intel CS1GIR1 water leak status for the ACPI embedded controller sensor component.
        /// </summary>
        /// <returns>The value produced by Intel CS1GIR1 water leak status.</returns>
        private static AcpiEcDescriptor IntelCs1Gir1WaterLeakStatus()
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Other,
                $"{SensorIDPrefix}.OTHER1",
                SensorNameTranslation.GetText(SensorNameKey.WaterLeak),
                (ushort)(IntelCs1Gir1WaterLeakRegisterOffset & 0xFFFF),
                0,
                AcpiEcDecodeMode.IntelCs1Gir1WaterLeakStatus,
                byte.MaxValue,
                1,
                HardwareTextTranslation.GetText(HardwareTextKey.BooleanUnit),
                0,
                0,
                invalidRawValue: null,
                mmioReadKind: EmbeddedControllerMmioReadKind.IntelCs1Gir1IndexedIo,
                mmioRegisterOffset: IntelCs1Gir1WaterLeakRegisterOffset);
        }

        /// <summary>
        /// Creates an Intel NUC firmware byte temperature descriptor.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="cacheOffset">The cache offset used by the operation.</param>
        /// <returns>The sensor descriptor.</returns>
        private static AcpiEcDescriptor IntelNucFirmwareByteTemperature(int channelIndex, string name, uint cacheOffset)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.TEMP{channelIndex + 1}",
                name,
                (ushort)IntelNucFirmwareOffset(cacheOffset),
                (byte)channelIndex,
                AcpiEcDecodeMode.MmioFirmwareByteTemperature,
                byte.MaxValue,
                1,
                HardwareUnits.Celsius,
                0,
                0,
                invalidRawValue: null,
                mmioReadKind: EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                mmioRegisterOffset: IntelNucFirmwareOffset(cacheOffset));
        }

        /// <summary>
        /// Creates an Intel NUC firmware signed byte temperature descriptor.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="cacheOffset">The cache offset used by the operation.</param>
        /// <param name="nucSignature">The nuc signature used by the operation.</param>
        /// <returns>The sensor descriptor.</returns>
        private static AcpiEcDescriptor IntelNucFirmwareSignedByteTemperature(
            int channelIndex,
            string name,
            uint cacheOffset,
            bool nucSignature)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.TEMP{channelIndex + 1}",
                name,
                (ushort)IntelNucFirmwareOffset(cacheOffset),
                (byte)channelIndex,
                nucSignature
                    ? AcpiEcDecodeMode.IntelNucSignedByteTemperature
                    : AcpiEcDecodeMode.IntelNucElmSignedByteTemperature,
                byte.MaxValue,
                1,
                HardwareUnits.Celsius,
                0,
                0,
                invalidRawValue: null,
                mmioReadKind: EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                mmioRegisterOffset: IntelNucFirmwareOffset(cacheOffset));
        }

        /// <summary>
        /// Creates an Intel NUC firmware big-endian word fan descriptor.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="cacheOffset">The cache offset used by the operation.</param>
        /// <returns>The sensor descriptor.</returns>
        private static AcpiEcDescriptor IntelNucFirmwareBigEndianWordFan(int channelIndex, string name, uint cacheOffset)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                (ushort)IntelNucFirmwareOffset(cacheOffset),
                (byte)channelIndex,
                AcpiEcDecodeMode.MmioFirmwareBigEndianWordFan,
                ushort.MaxValue,
                1,
                HardwareUnits.RevolutionsPerMinute,
                0,
                0,
                invalidRawValue: null,
                mmioReadKind: EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                mmioRegisterOffset: IntelNucFirmwareOffset(cacheOffset));
        }

        /// <summary>
        /// Creates an Intel NUC firmware word voltage descriptor.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="cacheOffset">The cache offset used by the operation.</param>
        /// <returns>The sensor descriptor.</returns>
        private static AcpiEcDescriptor IntelNucFirmwareWordVoltage(int channelIndex, string name, uint cacheOffset)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Voltage,
                $"{SensorIDPrefix}.VIN{channelIndex + 1}",
                name,
                (ushort)IntelNucFirmwareOffset(cacheOffset),
                (byte)channelIndex,
                AcpiEcDecodeMode.MmioFirmwareBigEndianWordVoltage,
                ushort.MaxValue,
                IntelNucFirmwareVoltageDivisor,
                HardwareUnits.Volts,
                0,
                0,
                invalidRawValue: null,
                mmioReadKind: EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                mmioRegisterOffset: IntelNucFirmwareOffset(cacheOffset));
        }

        /// <summary>
        /// Creates an Intel NUC firmware dynamic fan descriptor.
        /// </summary>
        /// <param name="slotIndex">The slot index used by the operation.</param>
        /// <param name="nucSignature">The nuc signature used by the operation.</param>
        /// <returns>The sensor descriptor.</returns>
        private static AcpiEcDescriptor IntelNucFirmwareDynamicFan(int slotIndex, bool nucSignature)
        {
            var cacheOffset = (uint)((nucSignature ? 28 : 26) + (3 * slotIndex));

            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{slotIndex + 1}",
                $"Fan{slotIndex + 1}",
                (ushort)IntelNucFirmwareOffset(cacheOffset),
                (byte)slotIndex,
                nucSignature ? AcpiEcDecodeMode.IntelNucDynamicFan : AcpiEcDecodeMode.IntelNucElmDynamicFan,
                ushort.MaxValue,
                1,
                HardwareUnits.RevolutionsPerMinute,
                0,
                0,
                invalidRawValue: null,
                mmioReadKind: EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                mmioRegisterOffset: IntelNucFirmwareOffset(cacheOffset));
        }

        /// <summary>
        /// Creates an Intel NUC firmware dynamic temperature descriptor.
        /// </summary>
        /// <param name="slotIndex">The slot index used by the operation.</param>
        /// <param name="nucSignature">The nuc signature used by the operation.</param>
        /// <returns>The sensor descriptor.</returns>
        private static AcpiEcDescriptor IntelNucFirmwareDynamicTemperature(int slotIndex, bool nucSignature)
        {
            var cacheOffset = (uint)((nucSignature ? 16 : 13) + (2 * slotIndex));

            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.TEMP{slotIndex + 1}",
                $"Temp{slotIndex + 1}",
                (ushort)IntelNucFirmwareOffset(cacheOffset),
                (byte)slotIndex,
                nucSignature ? AcpiEcDecodeMode.IntelNucDynamicTemperature : AcpiEcDecodeMode.IntelNucElmDynamicTemperature,
                byte.MaxValue,
                1,
                HardwareUnits.Celsius,
                0,
                0,
                invalidRawValue: null,
                mmioReadKind: EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                mmioRegisterOffset: IntelNucFirmwareOffset(cacheOffset));
        }

        /// <summary>
        /// Creates an Intel NUC firmware dynamic voltage descriptor.
        /// </summary>
        /// <param name="slotIndex">The slot index used by the operation.</param>
        /// <param name="nucSignature">The nuc signature used by the operation.</param>
        /// <returns>The sensor descriptor.</returns>
        private static AcpiEcDescriptor IntelNucFirmwareDynamicVoltage(int slotIndex, bool nucSignature)
        {
            var cacheOffset = (uint)((nucSignature ? 46 : 35) + (3 * slotIndex));

            return new AcpiEcDescriptor(
                MainboardSensorType.Voltage,
                $"{SensorIDPrefix}.VIN{slotIndex + 1}",
                $"VIN{slotIndex + 1}",
                (ushort)IntelNucFirmwareOffset(cacheOffset),
                (byte)slotIndex,
                nucSignature ? AcpiEcDecodeMode.IntelNucDynamicVoltage : AcpiEcDecodeMode.IntelNucElmDynamicVoltage,
                ushort.MaxValue,
                IntelNucFirmwareVoltageDivisor,
                HardwareUnits.Volts,
                0,
                0,
                invalidRawValue: null,
                mmioReadKind: EmbeddedControllerMmioReadKind.IntelFirmwareBar,
                mmioRegisterOffset: IntelNucFirmwareOffset(cacheOffset));
        }

        /// <summary>
        /// Adds the cache offset to the Intel NUC firmware base offset.
        /// </summary>
        /// <param name="cacheOffset">The byte offset within the firmware cache.</param>
        /// <returns>The byte offset within the firmware BAR.</returns>
        private static uint IntelNucFirmwareOffset(uint cacheOffset)
        {
            return IntelNucFirmwareMmioBaseOffset + cacheOffset;
        }

        /// <summary>
        /// Processes little endian divisor word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="divisorClock">The divisor clock used by the operation.</param>
        /// <returns>The value produced by little endian divisor word fan.</returns>
        private static AcpiEcDescriptor LittleEndianDivisorWordFan(int channelIndex, string name, byte register, int divisorClock)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.LittleEndianDivisorWordFan,
                ushort.MaxValue - 1,
                1,
                HardwareUnits.RevolutionsPerMinute,
                divisorClock);
        }

        /// <summary>
        /// Processes big endian divisor word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="divisorClock">The divisor clock used by the operation.</param>
        /// <param name="minimumRawValue">The minimum raw value used by the operation.</param>
        /// <returns>The value produced by big endian divisor word fan.</returns>
        private static AcpiEcDescriptor BigEndianDivisorWordFan(int channelIndex, string name, byte register, int divisorClock, ushort minimumRawValue)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.BigEndianDivisorWordFan,
                ushort.MaxValue - 1,
                1,
                HardwareUnits.RevolutionsPerMinute,
                divisorClock,
                minimumRawValue);
        }

        /// <summary>
        /// Processes byte divisor fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="divisorClock">The divisor clock used by the operation.</param>
        /// <returns>The value produced by byte divisor fan.</returns>
        private static AcpiEcDescriptor ByteDivisorFan(int channelIndex, string name, byte register, int divisorClock)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.ByteDivisorFan,
                byte.MaxValue - 1,
                1,
                HardwareUnits.RevolutionsPerMinute,
                divisorClock);
        }

        /// <summary>
        /// Processes scaled byte fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="register">The hardware register addressed by the operation.</param>
        /// <param name="scale">The scale used by the operation.</param>
        /// <returns>The value produced by scaled byte fan.</returns>
        private static AcpiEcDescriptor ScaledByteFan(int channelIndex, string name, byte register, int scale)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                register,
                0,
                AcpiEcDecodeMode.ScaledByteFan,
                byte.MaxValue,
                scale,
                HardwareUnits.RevolutionsPerMinute);
        }

        /// <summary>
        /// Processes SMI word power for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by SMI word power.</returns>
        private static AcpiEcDescriptor SmiWordPower(string name)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Power,
                $"{SensorIDPrefix}.SMI.AC_ADAPTER_RATING",
                name,
                SmiAcAdapterRatingCommand,
                0,
                AcpiEcDecodeMode.SmiWordPower,
                ushort.MaxValue - 1,
                1,
                HardwareUnits.Watts,
                0,
                0,
                AcpiEmbeddedControllerExternalAccessKind.SmiCall);
        }

        /// <summary>
        /// Processes SMI byte temperature for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <returns>The value produced by SMI byte temperature.</returns>
        private static AcpiEcDescriptor SmiByteTemperature(int channelIndex)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Temperature,
                $"{SensorIDPrefix}.SMI.TEMP{channelIndex + 1}",
                $"Temp{channelIndex}",
                SmiTemperatureValueCommand,
                (byte)channelIndex,
                AcpiEcDecodeMode.SmiByteTemperature,
                SmiTemperatureMaximum,
                1,
                HardwareUnits.Celsius,
                0,
                0,
                AcpiEmbeddedControllerExternalAccessKind.SmiCall);
        }

        /// <summary>
        /// Processes SMI word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by SMI word fan.</returns>
        private static AcpiEcDescriptor SmiWordFan(int channelIndex, string name)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                SmiFanRpmCommand,
                (byte)channelIndex,
                AcpiEcDecodeMode.SmiWordFan,
                SmiFanMaximumRpm,
                1,
                HardwareUnits.RevolutionsPerMinute,
                0,
                0);
        }

        /// <summary>
        /// Processes indexed little endian divisor word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="divisorClock">The divisor clock used by the operation.</param>
        /// <returns>The value produced by indexed little endian divisor word fan.</returns>
        private static AcpiEcDescriptor IndexedLittleEndianDivisorWordFan(int channelIndex, string name, byte index, int divisorClock)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                IndexedEcCommand,
                index,
                AcpiEcDecodeMode.IndexedLittleEndianDivisorWordFan,
                ushort.MaxValue - 1,
                1,
                HardwareUnits.RevolutionsPerMinute,
                divisorClock);
        }

        /// <summary>
        /// Processes indexed inverted little endian divisor word fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <param name="divisorClock">The divisor clock used by the operation.</param>
        /// <param name="postDivider">The post divider used by the operation.</param>
        /// <returns>The value produced by indexed inverted little endian divisor word fan.</returns>
        private static AcpiEcDescriptor IndexedInvertedLittleEndianDivisorWordFan(
            int channelIndex,
            string name,
            byte index,
            int divisorClock,
            int postDivider)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                IndexedEcCommand,
                index,
                AcpiEcDecodeMode.IndexedInvertedLittleEndianDivisorWordFan,
                ushort.MaxValue - 1,
                postDivider,
                HardwareUnits.RevolutionsPerMinute,
                divisorClock);
        }

        /// <summary>
        /// Processes indexed byte fan for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="channelIndex">The channel index used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="index">The zero-based index of the target entry.</param>
        /// <returns>The value produced by indexed byte fan.</returns>
        private static AcpiEcDescriptor IndexedByteFan(int channelIndex, string name, byte index)
        {
            return new AcpiEcDescriptor(
                MainboardSensorType.Fan,
                $"{SensorIDPrefix}.FAN{channelIndex + 1}",
                name,
                IndexedEcCommand,
                index,
                AcpiEcDecodeMode.IndexedByteFan,
                byte.MaxValue,
                IndexedByteFanRpmMultiplier,
                HardwareUnits.RevolutionsPerMinute);
        }

        /// <summary>
        /// Processes descriptor supports for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="mainboard">The mainboard used by the operation.</param>
        /// <param name="descriptor">The descriptor used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool DescriptorSupports(MainboardIdentity mainboard, AcpiEcDescriptor descriptor)
        {
            var board = mainboard ?? MainboardIdentity.Empty;

            // Required patterns narrow shared controller profiles to known board layouts; exclusions handle models that
            // reuse the controller ID with incompatible register assignments.
            if (descriptor.RequiredVendorPatterns.Count > 0
             && !MatchesAny(board.Manufacturer, descriptor.RequiredVendorPatterns))
            {
                return false;
            }

            if (descriptor.RequiredProductPatterns.Count > 0
             && !MatchesAny(board.ProductName, descriptor.RequiredProductPatterns))
            {
                return false;
            }

            if (MatchesAny(board.Manufacturer, descriptor.ExcludedVendorPatterns)
             || MatchesAny(board.ProductName, descriptor.ExcludedProductPatterns))
            {
                return false;
            }

            return true;
        }

        /// <summary>
        /// Processes matches any for the ACPI embedded controller sensor component.
        /// </summary>
        /// <param name="value">The value to use for matches any.</param>
        /// <param name="patterns">The patterns used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool MatchesAny(string value, IReadOnlyList<string> patterns)
        {
            foreach (var pattern in patterns)
            {
                if (value.ContainsAny(StringComparison.OrdinalIgnoreCase, pattern))
                {
                    return true;
                }
            }

            return false;
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defines the supported ACPI EC decode mode values.
        /// </summary>
        enum AcpiEcDecodeMode
        {
            /// <summary>
            /// Identifies the Clevo big-endian tachometer mode with a high-byte retry and stopped-fan handling.
            /// </summary>
            ClevoWordFan,

            /// <summary>
            /// Identifies the ASUS indexed EC fan mode using a model-specific divisor clock.
            /// </summary>
            AsusNotebookWordFan,

            /// <summary>
            /// Identifies ASUS indexed EC mode 2, which uses an inverted tachometer count.
            /// </summary>
            AsusNotebookInvertedWordFan,

            /// <summary>
            /// Identifies ASUS indexed EC mode 3, which treats 0xFFFF as a stopped fan.
            /// </summary>
            AsusNotebookZeroFFFFWordFan,

            /// <summary>
            /// Identifies ASUS indexed port modes 10 and 11, which return RPM directly.
            /// </summary>
            AsusNotebookPortWordFan,

            /// <summary>
            /// Identifies the Toshiba TVALZ mode returning fan speed and availability in one response.
            /// </summary>
            ToshibaTvalzFan,

            /// <summary>
            /// Identifies fan registers and access paths selected by the HP Z440 firmware table.
            /// </summary>
            HpZ440Fan,

            /// <summary>
            /// Identifies temperature registers and access paths selected by the HP Z440 firmware table.
            /// </summary>
            HpZ440Temperature,

            /// <summary>
            /// Identifies the byte temperature ACPI EC decode mode option.
            /// </summary>
            ByteTemperature,

            /// <summary>
            /// Identifies the byte temperature with half flag ACPI EC decode mode option.
            /// </summary>
            ByteTemperatureWithHalfFlag,

            /// <summary>
            /// Identifies the byte voltage ACPI EC decode mode option.
            /// </summary>
            ByteVoltage,

            /// <summary>
            /// Identifies the scaled byte voltage ACPI EC decode mode option.
            /// </summary>
            ScaledByteVoltage,

            /// <summary>
            /// Identifies the byte with low bits voltage ACPI EC decode mode option.
            /// </summary>
            ByteWithLowBitsVoltage,

            /// <summary>
            /// Identifies the little endian word voltage ACPI EC decode mode option.
            /// </summary>
            LittleEndianWordVoltage,

            /// <summary>
            /// Identifies the little endian deci kelvin temperature ACPI EC decode mode option.
            /// </summary>
            LittleEndianDeciKelvinTemperature,

            /// <summary>
            /// Identifies a byte temperature on the ASUS EC.
            /// </summary>
            AsusWmiByteTemperature,

            /// <summary>
            /// Identifies a flow channel on the ASUS EC.
            /// </summary>
            AsusWmiFlow,

            /// <summary>
            /// Identifies the external byte temperature ACPI EC decode mode option.
            /// </summary>
            ExternalByteTemperature,

            /// <summary>
            /// Identifies the standard word fan ACPI EC decode mode option.
            /// </summary>
            StandardWordFan,

            /// <summary>
            /// Identifies the big endian word fan ACPI EC decode mode option.
            /// </summary>
            BigEndianWordFan,

            /// <summary>
            /// Identifies the external big endian word fan ACPI EC decode mode option.
            /// </summary>
            ExternalBigEndianWordFan,

            /// <summary>
            /// Identifies the BIOS mailbox word fan ACPI EC decode mode option.
            /// </summary>
            BiosMailboxWordFan,

            /// <summary>
            /// Identifies the BIOS mailbox divisor word fan ACPI EC decode mode option.
            /// </summary>
            BiosMailboxDivisorWordFan,

            /// <summary>
            /// Identifies the BIOS mailbox byte temperature ACPI EC decode mode option.
            /// </summary>
            BiosMailboxByteTemperature,

            /// <summary>
            /// Identifies the port mailbox word fan ACPI EC decode mode option.
            /// </summary>
            PortMailboxWordFan,

            /// <summary>
            /// Identifies the port mailbox word temperature ACPI EC decode mode option.
            /// </summary>
            PortMailboxWordTemperature,

            /// <summary>
            /// Identifies the port mailbox byte voltage ACPI EC decode mode option.
            /// </summary>
            PortMailboxByteVoltage,

            /// <summary>
            /// Identifies the GIGABYTE EC mailbox word fan ACPI EC decode mode option.
            /// </summary>
            GigabyteEcMailboxWordFan,

            /// <summary>
            /// Identifies the GIGABYTE EC mailbox byte temperature ACPI EC decode mode option.
            /// </summary>
            GigabyteEcMailboxByteTemperature,

            /// <summary>
            /// Identifies the MMIO word fan ACPI EC decode mode option.
            /// </summary>
            MmioWordFan,

            /// <summary>
            /// Identifies the Intel CS1GIR1 water leak status ACPI EC decode mode option.
            /// </summary>
            IntelCs1Gir1WaterLeakStatus,

            /// <summary>
            /// Identifies the MMIO firmware byte temperature ACPI EC decode mode option.
            /// </summary>
            MmioFirmwareByteTemperature,

            /// <summary>
            /// Identifies the MMIO firmware big endian word fan ACPI EC decode mode option.
            /// </summary>
            MmioFirmwareBigEndianWordFan,

            /// <summary>
            /// Identifies the MMIO firmware big endian word voltage ACPI EC decode mode option.
            /// </summary>
            MmioFirmwareBigEndianWordVoltage,

            /// <summary>
            /// Identifies the signed byte temperature format for the ELM firmware layout.
            /// </summary>
            IntelNucElmSignedByteTemperature,

            /// <summary>
            /// Identifies the signed byte temperature format for the NUC firmware layout.
            /// </summary>
            IntelNucSignedByteTemperature,

            /// <summary>
            /// Identifies the dynamic fan format for the ELM firmware layout.
            /// </summary>
            IntelNucElmDynamicFan,

            /// <summary>
            /// Identifies the dynamic fan format for the NUC firmware layout.
            /// </summary>
            IntelNucDynamicFan,

            /// <summary>
            /// Identifies the dynamic temperature format for the ELM firmware layout.
            /// </summary>
            IntelNucElmDynamicTemperature,

            /// <summary>
            /// Identifies the dynamic temperature format for the NUC firmware layout.
            /// </summary>
            IntelNucDynamicTemperature,

            /// <summary>
            /// Identifies the dynamic voltage format for the ELM firmware layout.
            /// </summary>
            IntelNucElmDynamicVoltage,

            /// <summary>
            /// Identifies the dynamic voltage format for the NUC firmware layout.
            /// </summary>
            IntelNucDynamicVoltage,

            /// <summary>
            /// Identifies the little endian divisor word fan ACPI EC decode mode option.
            /// </summary>
            LittleEndianDivisorWordFan,

            /// <summary>
            /// Identifies the indexed little endian divisor word fan ACPI EC decode mode option.
            /// </summary>
            IndexedLittleEndianDivisorWordFan,

            /// <summary>
            /// Identifies the indexed inverted little endian divisor word fan ACPI EC decode mode option.
            /// </summary>
            IndexedInvertedLittleEndianDivisorWordFan,

            /// <summary>
            /// Identifies the big endian divisor word fan ACPI EC decode mode option.
            /// </summary>
            BigEndianDivisorWordFan,

            /// <summary>
            /// Identifies the scaled byte fan ACPI EC decode mode option.
            /// </summary>
            ScaledByteFan,

            /// <summary>
            /// Identifies the byte divisor fan ACPI EC decode mode option.
            /// </summary>
            ByteDivisorFan,

            /// <summary>
            /// Identifies the indexed byte fan ACPI EC decode mode option.
            /// </summary>
            IndexedByteFan,

            /// <summary>
            /// Identifies the SMI word power ACPI EC decode mode option.
            /// </summary>
            SmiWordPower,

            /// <summary>
            /// Identifies the SMI word fan ACPI EC decode mode option.
            /// </summary>
            SmiWordFan,

            /// <summary>
            /// Identifies the SMI byte temperature ACPI EC decode mode option.
            /// </summary>
            SmiByteTemperature,
        }

        /// <summary>
        /// Represents ASUS platform data.
        /// </summary>
        readonly struct AsusPlatform
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AsusPlatform"/> class.
            /// </summary>
            /// <param name="boardID">The board ID used by the operation.</param>
            /// <param name="variant">The variant used by the operation.</param>
            public AsusPlatform(uint boardID, int variant)
            {
                BoardID = boardID;
                Variant = variant;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the board ID.
            /// </summary>
            public uint BoardID { get; }

            /// <summary>
            /// Gets the variant.
            /// </summary>
            public int Variant { get; }

            #endregion
        }

        /// <summary>
        /// Represents ASUS platform definition data.
        /// </summary>
        readonly struct AsusPlatformDefinition
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AsusPlatformDefinition"/> class.
            /// </summary>
            /// <param name="boardID">The board ID used by the operation.</param>
            /// <param name="variant">The variant used by the operation.</param>
            /// <param name="productPattern">The product pattern used by the operation.</param>
            public AsusPlatformDefinition(uint boardID, int variant, string productPattern)
            {
                BoardID        = boardID;
                Variant        = variant;
                ProductPattern = productPattern;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the board ID.
            /// </summary>
            public uint BoardID { get; }

            /// <summary>
            /// Gets the variant.
            /// </summary>
            public int Variant { get; }

            /// <summary>
            /// Gets the product pattern.
            /// </summary>
            public string ProductPattern { get; }

            #endregion
        }

        /// <summary>
        /// Describes a temperature channel on the ASUS EC.
        /// </summary>
        readonly struct AsusWmiTemperatureEntry
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AsusWmiTemperatureEntry"/> class.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            public AsusWmiTemperatureEntry(byte register, string name)
                : this(register, name, 0, false)
            {
            }

            /// <summary>
            /// Initializes a new instance of the <see cref="AsusWmiTemperatureEntry"/> class.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="pageSelector">The page selector used by the operation.</param>
            public AsusWmiTemperatureEntry(byte register, string name, byte pageSelector)
                : this(register, name, pageSelector, true)
            {
            }

            /// <summary>
            /// Initializes a new instance of the <see cref="AsusWmiTemperatureEntry"/> class.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="pageSelector">The page selector used by the operation.</param>
            /// <param name="hasPageSelector">The has page selector used by the operation.</param>
            private AsusWmiTemperatureEntry(byte register, string name, byte pageSelector, bool hasPageSelector)
            {
                Register        = register;
                Name            = name;
                PageSelector    = pageSelector;
                HasPageSelector = hasPageSelector;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the register.
            /// </summary>
            public byte Register { get; }

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the page selector.
            /// </summary>
            public byte PageSelector { get; }

            /// <summary>
            /// Gets a value indicating whether this instance has page selector.
            /// </summary>
            public bool HasPageSelector { get; }

            #endregion
        }

        /// <summary>
        /// Describes a flow channel on the ASUS EC.
        /// </summary>
        readonly struct AsusWmiFlowEntry
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AsusWmiFlowEntry"/> class.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="scale">The scale used by the operation.</param>
            public AsusWmiFlowEntry(byte register, string name, double scale)
            {
                Register = register;
                Name     = name;
                Scale    = scale;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the register.
            /// </summary>
            public byte Register { get; }

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the scale.
            /// </summary>
            public double Scale { get; }

            #endregion
        }

        /// <summary>
        /// Provides the ACPI EC descriptor implementation used by the hardware monitoring system.
        /// </summary>
        sealed class AcpiEcDescriptor
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="AcpiEcDescriptor"/> class.
            /// </summary>
            /// <param name="sensorType">The sensor type used by the operation.</param>
            /// <param name="sensorID">The sensor ID used by the operation.</param>
            /// <param name="name">The human-readable name associated with the target object.</param>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="index">The zero-based index of the target entry.</param>
            /// <param name="decodeMode">The decode mode used by the operation.</param>
            /// <param name="maximumRawValue">The maximum raw value used by the operation.</param>
            /// <param name="scale">The scale used by the operation.</param>
            /// <param name="unit">The unit used by the operation.</param>
            /// <param name="divisorClock">The divisor clock used by the operation.</param>
            /// <param name="minimumRawValue">The minimum raw value used by the operation.</param>
            /// <param name="externalAccessKind">The external access kind used by the operation.</param>
            /// <param name="invalidRawValue">The invalid raw value used by the operation.</param>
            /// <param name="requiredVendorPatterns">The required vendor patterns used by the operation.</param>
            /// <param name="requiredProductPatterns">The required product patterns used by the operation.</param>
            /// <param name="excludedVendorPatterns">The excluded vendor patterns used by the operation.</param>
            /// <param name="excludedProductPatterns">The excluded product patterns used by the operation.</param>
            /// <param name="mmioReadKind">The MMIO read kind used by the operation.</param>
            /// <param name="mmioRegisterOffset">The MMIO register offset used by the operation.</param>
            public AcpiEcDescriptor(
                MainboardSensorType sensorType,
                string sensorID,
                string name,
                ushort register,
                byte index,
                AcpiEcDecodeMode decodeMode,
                ushort maximumRawValue,
                int scale,
                string unit,
                int divisorClock = 0,
                ushort minimumRawValue = 1,
                AcpiEmbeddedControllerExternalAccessKind externalAccessKind = AcpiEmbeddedControllerExternalAccessKind.None,
                ushort? invalidRawValue = ushort.MaxValue,
                IReadOnlyList<string> requiredVendorPatterns  = null,
                IReadOnlyList<string> requiredProductPatterns = null,
                IReadOnlyList<string> excludedVendorPatterns  = null,
                IReadOnlyList<string> excludedProductPatterns = null,
                EmbeddedControllerMmioReadKind mmioReadKind   = EmbeddedControllerMmioReadKind.Unknown,
                uint? mmioRegisterOffset = null)
            {
                SensorType              = sensorType;
                SensorID                = sensorID;
                Name                    = name;
                Register                = register;
                Index                   = index;
                DecodeMode              = decodeMode;
                MinimumRawValue         = minimumRawValue;
                MaximumRawValue         = maximumRawValue;
                Scale                   = scale;
                DivisorClock            = divisorClock;
                Unit                    = unit;
                ExternalAccessKind      = externalAccessKind;
                InvalidRawValue         = invalidRawValue;
                RequiredVendorPatterns  = requiredVendorPatterns  ?? Array.Empty<string>();
                RequiredProductPatterns = requiredProductPatterns ?? Array.Empty<string>();
                ExcludedVendorPatterns  = excludedVendorPatterns  ?? Array.Empty<string>();
                ExcludedProductPatterns = excludedProductPatterns ?? Array.Empty<string>();
                MmioReadKind            = mmioReadKind;
                MmioRegisterOffset      = mmioRegisterOffset;
            }

            #endregion

            #region Properties

            /// <summary>
            /// Gets the sensor type.
            /// </summary>
            public MainboardSensorType SensorType { get; }

            /// <summary>
            /// Gets the sensor ID.
            /// </summary>
            public string SensorID { get; }

            /// <summary>
            /// Gets the name.
            /// </summary>
            public string Name { get; }

            /// <summary>
            /// Gets the register.
            /// </summary>
            public ushort Register { get; }

            /// <summary>
            /// Gets the index.
            /// </summary>
            public byte Index { get; }

            /// <summary>
            /// Gets the decode mode.
            /// </summary>
            public AcpiEcDecodeMode DecodeMode { get; }

            /// <summary>
            /// Gets the minimum raw value.
            /// </summary>
            public ushort MinimumRawValue { get; }

            /// <summary>
            /// Gets the maximum raw value.
            /// </summary>
            public ushort MaximumRawValue { get; }

            /// <summary>
            /// Gets the scale.
            /// </summary>
            public int Scale { get; }

            /// <summary>
            /// Gets the divisor clock.
            /// </summary>
            public int DivisorClock { get; }

            /// <summary>
            /// Gets the unit.
            /// </summary>
            public string Unit { get; }

            /// <summary>
            /// Gets the external access kind.
            /// </summary>
            public AcpiEmbeddedControllerExternalAccessKind ExternalAccessKind { get; }

            /// <summary>
            /// Gets the invalid raw value.
            /// </summary>
            public ushort? InvalidRawValue { get; }

            /// <summary>
            /// Gets the required vendor patterns associated with this instance.
            /// </summary>
            public IReadOnlyList<string> RequiredVendorPatterns { get; }

            /// <summary>
            /// Gets the required product patterns associated with this instance.
            /// </summary>
            public IReadOnlyList<string> RequiredProductPatterns { get; }

            /// <summary>
            /// Gets the excluded vendor patterns associated with this instance.
            /// </summary>
            public IReadOnlyList<string> ExcludedVendorPatterns { get; }

            /// <summary>
            /// Gets the excluded product patterns associated with this instance.
            /// </summary>
            public IReadOnlyList<string> ExcludedProductPatterns { get; }

            /// <summary>
            /// Gets the MMIO read kind.
            /// </summary>
            public EmbeddedControllerMmioReadKind MmioReadKind { get; }

            /// <summary>
            /// Gets the MMIO register offset.
            /// </summary>
            public uint? MmioRegisterOffset { get; }

            /// <summary>
            /// Gets the encoded register.
            /// </summary>
            public ushort EncodedRegister => Register <= byte.MaxValue ? (ushort)((Register << 8) | Index) : Register;

            #endregion

            #region Public

            /// <summary>
            /// Processes with availability for the ACPI EC descriptor component.
            /// </summary>
            /// <param name="requiredVendorPatterns">The required vendor patterns used by the operation.</param>
            /// <param name="requiredProductPatterns">The required product patterns used by the operation.</param>
            /// <param name="excludedVendorPatterns">The excluded vendor patterns used by the operation.</param>
            /// <param name="excludedProductPatterns">The excluded product patterns used by the operation.</param>
            /// <returns>The value produced by with availability.</returns>
            public AcpiEcDescriptor WithAvailability(
                IReadOnlyList<string> requiredVendorPatterns  = null,
                IReadOnlyList<string> requiredProductPatterns = null,
                IReadOnlyList<string> excludedVendorPatterns  = null,
                IReadOnlyList<string> excludedProductPatterns = null)
            {
                return new AcpiEcDescriptor(
                    SensorType,
                    SensorID,
                    Name,
                    Register,
                    Index,
                    DecodeMode,
                    MaximumRawValue,
                    Scale,
                    Unit,
                    DivisorClock,
                    MinimumRawValue,
                    ExternalAccessKind,
                    InvalidRawValue,
                    requiredVendorPatterns ?? RequiredVendorPatterns,
                    requiredProductPatterns ?? RequiredProductPatterns,
                    excludedVendorPatterns ?? ExcludedVendorPatterns,
                    excludedProductPatterns ?? ExcludedProductPatterns,
                    MmioReadKind,
                    MmioRegisterOffset);
            }

            #endregion
        }

        #endregion
    }
}
