// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Abit;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Acer;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Albatron;
using BlackSharp.Hardware.SuperIO.BoardProfiles.AOpen;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Asrock.Legacy;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Asus;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Asus.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Biostar;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Colorful;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Dell;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Dfi;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Diebold;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Ekf;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Elitegroup;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Epox;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Evga;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Foxconn;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Fujitsu;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Gigabyte.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Hp;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Huawei;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Iei;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Intel;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Jetway;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Jw;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Lenovo;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Lenovo.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Maxsun;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6795D.Exact;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Nzxt;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Razer;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Rioworks;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Sapphire;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Shuttle;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Supermicro;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Timi;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Tyan;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO
{
    /// <summary>
    /// Provides the super I/O board profile database implementation used by the hardware monitoring system.
    /// </summary>
    public static class SuperIOBoardProfileDatabase
    {
        #region Fields

        /// <summary>
        /// Defines the expected size of Fintek mapping voltage count.
        /// </summary>
        private const int FintekMappingVoltageCount = 9;

        /// <summary>
        /// Defines the expected size of Fintek mapping temperature count.
        /// </summary>
        private const int FintekMappingTemperatureCount = 3;

        /// <summary>
        /// Defines the expected size of Fintek mapping fan count.
        /// </summary>
        private const int FintekMappingFanCount = 4;

        /// <summary>
        /// Defines the fixed twelve volt multiplier value used by this component.
        /// </summary>
        private const double TwelveVoltMultiplier = 12.0;

        /// <summary>
        /// Defines the fixed five volt multiplier value used by this component.
        /// </summary>
        private const double FiveVoltMultiplier = 5.0;

        /// <summary>
        /// Stores the known ASRock legacy products entries used by this component.
        /// </summary>
        private static readonly string[] s_asrockLegacyProducts =
        {
            "970 Extreme4",
            "970 Pro3",
            "990FX Extreme3",
            "990FX Extreme9",
            "990FX Professional",
            "A55 Pro3",
            "A55 Pro4-M",
            "A55iCafe",
            "A75 Extreme6",
            "A75 Pro4",
            "A75M-GE",
            "B75 Pro3",
            "B75M",
            "B75M R2.0",
            "B75M-DASH",
            "B75M-DGS",
            "B75M-GL",
            "B85 Pro4",
            "B85M",
            "C216 WS",
            "FM2A75 Pro4",
            "FM2A85X Extreme4",
            "FM2A85X Extreme6",
            "FM2A85X Pro4",
            "H67DE3",
            "H81M",
            "H87M",
            "P67 Extreme3",
            "P67 Extreme4",
            "P67 Extreme6",
            "P67 Pro",
            "P67 Pro3",
            "P75 Pro3",
            "Q77 Pro3",
            "X79 Extreme11",
            "X79 Extreme4",
            "X79 Extreme6",
            "X79 Extreme7",
            "X79 Extreme9",
            "X79 Pro4-M",
            "Z68 Extreme3",
            "Z68 Extreme4",
            "Z68 Extreme7",
            "Z77 Extreme11",
            "Z77 Extreme3",
            "Z77 Extreme4",
            "Z77 Extreme6",
            "Z77 Extreme9",
            "Z77 OC Formula",
            "Z87 Extreme3",
            "Z87 Extreme6",
            "Z87 Extreme9",
            "Z87 Pro3",
            "Z87 Pro4",
            "Z87E-ITX"
        };

        /// <summary>
        /// Stores the known ASRock modern products entries used by this component.
        /// </summary>
        private static readonly string[] s_asrockModernProducts =
        {
            "A620",
            "Aqua",
            "B450",
            "B460",
            "B550",
            "B560",
            "B650",
            "B660",
            "B760",
            "B850",
            "B860",
            "Creator",
            "Extreme4",
            "H470",
            "H510",
            "H570",
            "H610",
            "H670",
            "H770",
            "H810",
            "H870",
            "Lightning",
            "LiveMixer",
            "Phantom Gaming",
            "Pro RS",
            "Riptide",
            "Steel Legend",
            "Taichi",
            "Velocita",
            "X399",
            "X570",
            "X670",
            "X870",
            "Z390",
            "Z490",
            "Z590",
            "Z690",
            "Z790",
            "Z890"
        };

        /// <summary>
        /// Stores the known ASRock exact products entries used by this component.
        /// </summary>
        private static readonly string[] s_asrockExactProducts =
        {
            "A620I Lightning",
            "B250M Pro4",
            "B550 Extreme4",
            "B550 PG Velocita",
            "B550 Steel Legend",
            "B650 LiveMixer",
            "B650 PG Lightning",
            "B650 Pro RS",
            "B650 Steel Legend",
            "B650E PG Riptide",
            "B650E PG-ITX",
            "B650E Steel Legend",
            "B650E Taichi",
            "B650I Lightning",
            "B850 LiveMixer",
            "B850 Riptide",
            "B850 Steel Legend",
            "B850I Lightning",
            "B860I Lightning",
            "H270M Performance",
            "H270M Pro4",
            "H570 Phantom Gaming 4",
            "H570 Steel Legend",
            "H710",
            "H870",
            "W790",
            "X570 PG Velocita",
            "X570 Taichi Razer",
            "X670E Pro RS",
            "X670E Steel Legend",
            "X670E Taichi",
            "X870 Riptide",
            "X870 Steel Legend",
            "X870E Nova",
            "X870E Taichi",
            "Z270M Pro4",
            "Z370M Pro4",
            "Z490 Taichi",
            "Z590 Extreme",
            "Z590 PG Velocita",
            "Z590 Phantom Gaming 4",
            "Z590 Pro4",
            "Z590 Steel Legend",
            "Z590 Taichi",
            "Z590M Pro4",
            "Z690 Aqua",
            "Z690 Extreme",
            "Z690 PG Velocita",
            "Z690 Phantom Gaming",
            "Z690 Taichi",
            "Z790 LiveMixer",
            "Z790 Nova",
            "Z790 PG-ITX",
            "Z790 Steel Legend",
            "Z790 Taichi",
            "Z890 Nova",
            "Z890 Taichi",
            "Z890I Nova"
        };

        /// <summary>
        /// Stores the known ASUS products entries used by this component.
        /// </summary>
        private static readonly string[] s_asusProducts =
        {
            "B550",
            "B650",
            "B850",
            "CROSSHAIR",
            "MAXIMUS",
            "P4C800",
            "P5E",
            "PRIME",
            "Pro WS",
            "ProArt",
            "Rampage",
            "Rampage Formula",
            "ROG",
            "SABERTOOTH",
            "STRIX",
            "TRX50",
            "TUF",
            "WRX90",
            "X570",
            "X670",
            "X870",
            "Z690",
            "Z790",
            "Z890",
            "ZENITH"
        };

        /// <summary>
        /// Stores the known ASUS exact products entries used by this component.
        /// </summary>
        private static readonly string[] s_asusExactProducts =
        {
            "B650M",
            "B850M",
            "CROSSHAIR VI EXTREME",
            "CROSSHAIR VII",
            "CROSSHAIR VIII",
            "CROSSHAIR VIII DARK",
            "CROSSHAIR VIII EXTREME",
            "CROSSHAIR VIII IMPACT",
            "CROSSHAIR X670E EXTREME",
            "CROSSHAIR X870",
            "CROSSHAIR X870E APEX",
            "CROSSHAIR X870E EXTREME",
            "CROSSHAIR X870E HERO BTF",
            "PRIME B550",
            "PRIME B550-PLUS",
            "PRIME X470",
            "PRIME X570-P",
            "PRIME X570-PRO",
            "PRIME X670-P",
            "PRIME X670E-PRO",
            "PRIME X870",
            "Pro WS X570",
            "ProArt B550",
            "ProArt B650",
            "ProArt X570",
            "ProArt X670",
            "ProArt X870E",
            "STRIX B450-E",
            "STRIX B450-F",
            "STRIX B450-I",
            "STRIX B550",
            "STRIX B550-E",
            "STRIX B550-I",
            "STRIX B550-XE",
            "STRIX B650",
            "STRIX B650E-E",
            "STRIX B650E-I",
            "STRIX B850",
            "STRIX B850-E",
            "STRIX B850-I",
            "STRIX X470-F",
            "STRIX X470-I",
            "STRIX X570",
            "STRIX X570-I",
            "STRIX X670E",
            "STRIX X670E-I",
            "STRIX X870",
            "STRIX X870-I",
            "STRIX X870E",
            "TRX50-SAGE WIFI II",
            "TUF GAMING B550",
            "TUF GAMING B550M",
            "TUF GAMING X570",
            "TUF GAMING X670E",
            "TUF GAMING X870",
            "WRX90",
            "X590",
            "ZENITH EXTREME",
            "ZENITH EXTREME ALPHA",
            "ZENITH II"
        };

        /// <summary>
        /// Stores the known GIGABYTE products entries used by this component.
        /// </summary>
        private static readonly string[] s_gigabyteProducts =
        {
            "AERO",
            "AORUS",
            "B150",
            "B460",
            "B650",
            "B760",
            "B850",
            "B860",
            "DESIGNARE",
            "GAMING",
            "H170",
            "H410",
            "H470",
            "TACHYON",
            "UD",
            "X399",
            "X670",
            "X870",
            "X99",
            "Z170",
            "Z490",
            "Z690",
            "Z790",
            "Z890"
        };

        /// <summary>
        /// Stores the known MSI products entries used by this component.
        /// </summary>
        private static readonly string[] s_msiProducts =
        {
            "ACE",
            "B150",
            "B250",
            "B460",
            "B650",
            "B660M BOMBER DDR4",
            "CARBON",
            "EDGE",
            "GAMING PLUS",
            "GODLIKE",
            "H170",
            "H270",
            "H410",
            "H470",
            "H610M BOMBER DDR4",
            "H610M-G II",
            "I55",
            "MAG",
            "MAX",
            "MEG",
            "MEG X399",
            "MEG Z790 GODLIKE MAX",
            "MORTAR",
            "MPG",
            "MPG Z790 CARBON MAX",
            "MPG Z790 CARBON WIFI II",
            "MS-7978",
            "MS-7984",
            "MS-7A12",
            "MS-7A91",
            "MS-7A94",
            "MS-7A95",
            "MS-7A98",
            "MS-7B10",
            "MS-7B12",
            "MS-7B16",
            "MS-7B17",
            "MS-7B18",
            "MS-7B25",
            "MS-7B49",
            "MS-7B92",
            "MS-7B93",
            "MS-7B94",
            "MS-7B96",
            "MS-7C00",
            "MS-7C02",
            "MS-7C06",
            "MS-7C34",
            "MS-7C35",
            "MS-7C36",
            "MS-7C37",
            "MS-7C52",
            "MS-7C56",
            "MS-7C57",
            "MS-7C59",
            "MS-7C60",
            "MS-7C70",
            "MS-7C71",
            "MS-7C73",
            "MS-7C75",
            "MS-7C76",
            "MS-7C77",
            "MS-7C79",
            "MS-7C80",
            "MS-7C90",
            "MS-7C91",
            "MS-7C92",
            "MS-7C94",
            "MS-7C95",
            "MS-7D03",
            "MS-7D04",
            "MS-7D05",
            "MS-7D06",
            "MS-7D07",
            "MS-7D08",
            "MS-7D09",
            "MS-7D10",
            "MS-7D11",
            "MS-7D13",
            "MS-7D14",
            "MS-7D15",
            "MS-7D17",
            "MS-7D18",
            "MS-7D19",
            "MS-7D20",
            "MS-7D21",
            "MS-7D22",
            "MS-7D25",
            "MS-7D26",
            "MS-7D27",
            "MS-7D28",
            "MS-7D29",
            "MS-7D30",
            "MS-7D31",
            "MS-7D32",
            "MS-7D37",
            "MS-7D38",
            "MS-7D40",
            "MS-7D46",
            "MS-7D48",
            "MS-7D50",
            "MS-7D51",
            "MS-7D52",
            "MS-7D53",
            "MS-7D54",
            "MS-7D55",
            "MS-7D56",
            "MS-7D67",
            "MS-7D68",
            "MS-7D69",
            "MS-7D70",
            "MS-7D73",
            "MS-7D74",
            "MS-7D75",
            "MS-7D76",
            "MS-7D77",
            "MS-7D78",
            "MS-7D79",
            "MS-7D85",
            "MS-7D86",
            "MS-7D88",
            "MS-7D89",
            "MS-7D90",
            "MS-7D91",
            "MS-7D93",
            "MS-7D94",
            "MS-7D96",
            "MS-7D98",
            "MS-7D99",
            "MS-7E01",
            "MS-7E02",
            "MS-7E03",
            "MS-7E04",
            "MS-7E05",
            "MS-7E06",
            "MS-7E07",
            "MS-7E09",
            "MS-7E10",
            "MS-7E11",
            "MS-7E12",
            "MS-7E13",
            "MS-7E14",
            "MS-7E16",
            "MS-7E17",
            "MS-7E18",
            "MS-7E19",
            "MS-7E20",
            "MS-7E21",
            "MS-7E22",
            "MS-7E23",
            "MS-7E24",
            "MS-7E25",
            "MS-7E26",
            "MS-7E27",
            "MS-7E28",
            "MS-7E29",
            "MS-7E30",
            "MS-7E31",
            "MS-7E32",
            "MS-7E33",
            "MS-7E34",
            "MS-7E35",
            "MS-7E37",
            "MS-7E38",
            "MS-7E39",
            "MS-7E40",
            "MS-7E41",
            "MS-7E42",
            "MS-7E43",
            "MS-7E45",
            "MS-7E47",
            "MS-7E48",
            "MS-7E49",
            "MS-7E50",
            "MS-7E51",
            "MS-7E53",
            "MS-7E54",
            "MS-7E56",
            "MS-7E57",
            "MS-7E58",
            "MS-7E59",
            "MS-7E61",
            "MS-7E62",
            "MS-7E63",
            "MS-7E65",
            "MS-7E66",
            "MS-7E67",
            "MS-7E68",
            "MS-7E69",
            "MS-7E70",
            "MS-7E71",
            "MS-7E73",
            "MS-7E74",
            "MS-7E75",
            "MS-7E76",
            "MS-7E77",
            "MS-7E78",
            "MS-7E79",
            "MS-7E80",
            "MS-7E81",
            "MS-7E82",
            "MS-7E83",
            "MS-7E84",
            "MS-7E85",
            "MS-7E86",
            "MS-7E87",
            "MS-7E88",
            "MS-7E89",
            "MS-7E90",
            "MS-7E91",
            "MS-7E92",
            "MS-7E93",
            "MS-7E95",
            "MS-7E96",
            "MS-7E97",
            "MS-7E98",
            "MS-7F01",
            "MS-7F02",
            "MS-7F04",
            "PRO ",
            "PRO B660M-E DDR4",
            "PRO H610M-B DDR4",
            "PRO H610M-G DDR4",
            "PRO Z690-A",
            "PRO Z690-A DDR4",
            "PRO Z690-A WIFI DDR4",
            "TOMAHAWK",
            "UNIFY",
            "WRX80",
            "X299",
            "X299 RAIDER",
            "X370",
            "X670",
            "X870",
            "X99",
            "Z170",
            "Z270",
            "Z370 GODLIKE",
            "Z490",
            "Z690",
            "Z790",
            "Z890"
        };

        /// <summary>
        /// Stores the known elitegroup products entries used by this component.
        /// </summary>
        private static readonly string[] s_elitegroupProducts =
        {
            "A785GM",
            "A790GXM",
            "A85S3",
            "A880",
            "A890",
            "ELITEGROUP",
            "nForce4",
            "P55H",
            "P965T",
            "PX1",
            "RS480-M",
            "RS482-M",
            "RS485M-M"
        };

        /// <summary>
        /// Stores the known foxconn products entries used by this component.
        /// </summary>
        private static readonly string[] s_foxconnProducts =
        {
            "975",
            "A79A",
            "BlackOps",
            "BLOODRAGE",
            "C51G",
            "C55A",
            "CK804",
            "Flaming Blade",
            "Foxconn",
            "H67S",
            "MARS",
            "MCP61",
            "MCP65",
            "MCP68",
            "MCP72",
            "MCP73",
            "MCP78",
            "MCP7A",
            "N570",
            "RD790",
            "RS690",
            "RS740",
            "RS780",
            "RS880",
            "RX780"
        };

        /// <summary>
        /// Stores the known biostar products entries used by this component.
        /// </summary>
        private static readonly string[] s_biostarProducts =
        {
            "760G",
            "A68H",
            "A770",
            "A780",
            "A785",
            "A880",
            "BIOSTAR",
            "GF8100",
            "GF8200",
            "TA970",
            "TA990",
            "Z590"
        };

        /// <summary>
        /// Stores the known shuttle products entries used by this component.
        /// </summary>
        private static readonly string[] s_shuttleProducts =
        {
            "780G",
            "790G",
            "S7025",
            "Shuttle"
        };

        /// <summary>
        /// Stores the known tyan products entries used by this component.
        /// </summary>
        private static readonly string[] s_tyanProducts =
        {
            "S7025",
            "Tiger MPX",
            "TYAN"
        };

        /// <summary>
        /// Stores the known albatron products entries used by this component.
        /// </summary>
        private static readonly string[] s_albatronProducts =
        {
            "Albatron",
            "GF6110"
        };

        /// <summary>
        /// Stores the known jw products entries used by this component.
        /// </summary>
        private static readonly string[] s_jwProducts =
        {
            "JW Electronics",
            "PX975X"
        };

        /// <summary>
        /// Stores the known colorful products entries used by this component.
        /// </summary>
        private static readonly string[] s_colorfulProducts =
        {
            "Battle-AX B850M",
            "CVN B850M",
            "CVN X870",
            "CVN Z790D5",
            "iGame B860M Ultra",
            "iGame X870",
            "iGame Z790D5 Neptune",
            "iGame Z790D5 Vulcan",
            "iGame Z890"
        };

        /// <summary>
        /// Stores the known supermicro products entries used by this component.
        /// </summary>
        private static readonly string[] s_supermicroProducts =
        {
            "A1S",
            "B1S",
            "X10SE",
            "X10SL",
            "X10SR",
            "X8DT3",
            "X8DTE",
            "X8DTG"
        };

        /// <summary>
        /// Stores the known evga products entries used by this component.
        /// </summary>
        private static readonly string[] s_evgaProducts =
        {
            "EVGA",
            "P55",
            "W555",
            "X58",
            "Z170",
            "Z270",
            "Z370",
            "Z390",
            "Z490",
            "Z590",
            "Z690",
            "Z790"
        };

        /// <summary>
        /// Stores the known Intel desktop board products entries used by this component.
        /// </summary>
        private static readonly string[] s_intelDesktopBoardProducts =
        {
            "D5400XS",
            "D955XBK",
            "D975XBX",
            "D975XBX2",
            "DB65",
            "DB75",
            "DH61",
            "DH67",
            "DH77",
            "DP55KG",
            "DP67",
            "DP67BG",
            "DQ45CB",
            "DQ67",
            "DQ67SW",
            "DQ77",
            "DX38BT",
            "DX48BT",
            "DX58SO",
            "DZ68",
            "DZ68BC",
            "DZ75",
            "DZ77",
            "DZ77GA"
        };

        /// <summary>
        /// Stores the known dfi products entries used by this component.
        /// </summary>
        private static readonly string[] s_dfiProducts =
        {
            "Blood-Iron",
            "DFI",
            "Infinity",
            "LANPARTY"
        };

        /// <summary>
        /// Stores the known abit products entries used by this component.
        /// </summary>
        private static readonly string[] s_abitProducts =
        {
            "ABIT",
            "Abit",
            "AN8",
            "AW9D",
            "Fatal1ty",
            "IP35",
            "IX38",
            "IX48",
            "KN8"
        };

        /// <summary>
        /// Stores the known a open products entries used by this component.
        /// </summary>
        private static readonly string[] s_aOpenProducts =
        {
            "AK79",
            "AOpen",
            "AX4",
            "AX45",
            "AX6",
            "i915",
            "i945",
            "i975"
        };

        /// <summary>
        /// Stores the known jetway products entries used by this component.
        /// </summary>
        private static readonly string[] s_jetwayProducts =
        {
            "HA",
            "JETWAY",
            "Jetway",
            "JNF",
            "M26",
            "PA78"
        };

        /// <summary>
        /// Stores the known sapphire products entries used by this component.
        /// </summary>
        private static readonly string[] s_sapphireProducts =
        {
            "A75",
            "A88",
            "PC-AM2",
            "PI-AM3",
            "PURE",
            "SAPPHIRE",
            "Sapphire"
        };

        /// <summary>
        /// Stores the known product only super I/O products entries used by this component.
        /// </summary>
        private static readonly string[] s_productOnlySuperIOProducts =
        {
            "D3348-B",
            "D3401-B",
            "Dell XPS 710",
            "EKF Elektronik",
            "Fujitsu",
            "HP ENVY Laptop",
            "HP Z800",
            "Huawei",
            "KFN4-DRE",
            "Lenovo 81CG",
            "PowerEdge 2650",
            "Predator PO5-625s",
            "Razer Blade Stealth",
            "RedmiBook",
            "RioWorks HDAMA-I",
            "SC5",
            "TIMI RedmiBook"
        };

        /// <summary>
        /// Stores the known NCT61xx chips entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_nct67xxChips =
        {
            MainboardChipModel.NuvotonNCT6776F,
            MainboardChipModel.NuvotonNCT6779D,
            MainboardChipModel.NuvotonNCT6791D,
            MainboardChipModel.NuvotonNCT6792D,
            MainboardChipModel.NuvotonNCT67xx,
            MainboardChipModel.NuvotonNCT6793D,
            MainboardChipModel.NuvotonNCT6795D,
            MainboardChipModel.NuvotonNCT6796D,
            MainboardChipModel.NuvotonNCT6797D,
            MainboardChipModel.NuvotonNCT6798D,
            MainboardChipModel.NuvotonNCT6799D,
            MainboardChipModel.NuvotonNCT5584D,
            MainboardChipModel.NuvotonNCT6701D,
        };

        /// <summary>
        /// Stores the known NCT61xx chips entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_nct61xxChips =
        {
            MainboardChipModel.NuvotonNCT6106D,
            MainboardChipModel.NuvotonNCT6116D,
            MainboardChipModel.NuvotonNCT6122D6126D,
            MainboardChipModel.NuvotonNCT6126D,
        };

        /// <summary>
        /// Stores the known NCT668x chips entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_nct668xChips =
        {
            MainboardChipModel.NuvotonNCT6681D,
            MainboardChipModel.NuvotonNCT6683DT,
            MainboardChipModel.NuvotonNCT6685D,
            MainboardChipModel.NuvotonNCT6686D,
            MainboardChipModel.NuvotonNCT6686A,
            MainboardChipModel.NuvotonNCT6687D,
            MainboardChipModel.NuvotonNCT5887D,
        };

        /// <summary>
        /// Stores the known ITE hardware monitor chips entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_iteHardwareMonitorChips =
        {
            MainboardChipModel.IteIT8603F,
            MainboardChipModel.IteIT8606E,
            MainboardChipModel.IteIT8607E,
            MainboardChipModel.IteIT8613E,
            MainboardChipModel.IteIT8617F,
            MainboardChipModel.IteIT8620E,
            MainboardChipModel.IteIT8622E,
            MainboardChipModel.IteIT8623E,
            MainboardChipModel.IteIT8625E,
            MainboardChipModel.IteIT8626E,
            MainboardChipModel.IteIT8628E,
            MainboardChipModel.IteIT8631E,
            MainboardChipModel.IteIT8632E,
            MainboardChipModel.IteIT8637E,
            MainboardChipModel.IteIT8638F,
            MainboardChipModel.IteIT8655E,
            MainboardChipModel.IteIT8661E,
            MainboardChipModel.IteIT8665E,
            MainboardChipModel.IteIT8686E,
            MainboardChipModel.IteIT8688E,
            MainboardChipModel.IteIT8689E,
            MainboardChipModel.IteIT87952EIT87953E,
            MainboardChipModel.IteIT8696E,
            MainboardChipModel.IteIT8698E,
            MainboardChipModel.IteIT8702F,
            MainboardChipModel.IteIT8705,
            MainboardChipModel.IteIT8706R,
            MainboardChipModel.IteIT8708F,
            MainboardChipModel.IteIT8710F,
            MainboardChipModel.IteIT8711F,
            MainboardChipModel.IteIT8712F,
            MainboardChipModel.IteIT8716F,
            MainboardChipModel.IteIT8718F,
            MainboardChipModel.IteIT8720F,
            MainboardChipModel.IteIT8721F,
            MainboardChipModel.IteIT8722F,
            MainboardChipModel.IteIT8726F,
            MainboardChipModel.IteIT8728F,
            MainboardChipModel.IteIT8731F,
            MainboardChipModel.IteIT8732F,
            MainboardChipModel.IteIT8733F,
            MainboardChipModel.IteIT8736,
            MainboardChipModel.IteIT8738F,
            MainboardChipModel.IteIT8739F,
            MainboardChipModel.IteIT8761E,
            MainboardChipModel.IteIT8771F,
            MainboardChipModel.IteIT8772F,
            MainboardChipModel.IteIT8781F,
            MainboardChipModel.IteIT8782F,
            MainboardChipModel.IteIT8783F,
            MainboardChipModel.IteIT8785F,
            MainboardChipModel.IteIT8786F,
            MainboardChipModel.IteIT8790E,
            MainboardChipModel.IteIT8791E,
            MainboardChipModel.IteIT8792E,
            MainboardChipModel.IteIT8795E,
            MainboardChipModel.IteIT8799F,
        };

        /// <summary>
        /// Stores the known Fintek hardware monitor chips entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_fintekHardwareMonitorChips =
        {
            MainboardChipModel.FintekF71806FGF71872,
            MainboardChipModel.FintekF71805FFG,
            MainboardChipModel.FintekF71809U,
            MainboardChipModel.FintekF71862F,
            MainboardChipModel.FintekF71858,
            MainboardChipModel.FintekF71882F71883,
            MainboardChipModel.FintekF8000,
            MainboardChipModel.FintekF71862FGF71863FG,
            MainboardChipModel.FintekF81865F,
            MainboardChipModel.FintekF71889F,
            MainboardChipModel.FintekF71869,
            MainboardChipModel.FintekF71808E,
            MainboardChipModel.FintekF71889ED,
            MainboardChipModel.FintekF71808A,
            MainboardChipModel.FintekF71879AF71889A,
            MainboardChipModel.FintekF71869AF71868AF71870A,
            MainboardChipModel.FintekF81866,
            MainboardChipModel.FintekF71868A,
            MainboardChipModel.FintekF71877,
            MainboardChipModel.FintekF71811F71812,
            MainboardChipModel.FintekF81804U,
        };

        /// <summary>
        /// Stores the known Winbond hardware monitor chips entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_winbondHardwareMonitorChips =
        {
            MainboardChipModel.WinbondW83781D,
            MainboardChipModel.WinbondW83781D1100,
            MainboardChipModel.WinbondW83627HF2100,
            MainboardChipModel.WinbondW83782D,
            MainboardChipModel.WinbondW83783S,
            MainboardChipModel.WinbondW83627HF,
            MainboardChipModel.WinbondW83977EF,
            MainboardChipModel.WinbondW83L517D,
            MainboardChipModel.WinbondW83697HF,
            MainboardChipModel.WinbondW83697UF,
            MainboardChipModel.WinbondW83697SF,
            MainboardChipModel.WinbondW83637HF,
            MainboardChipModel.WinbondW83L518D,
            MainboardChipModel.WinbondW83L519D,
            MainboardChipModel.WinbondW83791SD,
            MainboardChipModel.WinbondW83791SG,
            MainboardChipModel.WinbondW83795G,
            MainboardChipModel.WinbondW83792D,
            MainboardChipModel.WinbondW83793G,
            MainboardChipModel.WinbondW83637HF8000,
            MainboardChipModel.WinbondW83627THF,
            MainboardChipModel.WinbondW83687THF,
            MainboardChipModel.WinbondW83627EHF,
            MainboardChipModel.WinbondW83627EHG,
            MainboardChipModel.WinbondW967FAF,
            MainboardChipModel.WinbondW83977AFGA,
            MainboardChipModel.WinbondW83977TF,
            MainboardChipModel.WinbondW83977ATF,
            MainboardChipModel.WinbondW83627DHG,
            MainboardChipModel.WinbondW83627UHG,
            MainboardChipModel.WinbondW83667HGA,
            MainboardChipModel.WinbondW83627DHGP,
            MainboardChipModel.WinbondW83667HGB,
            MainboardChipModel.WinbondW83676,
            MainboardChipModel.WinbondW83667HGI,
            MainboardChipModel.WinbondW83667HGIA,
            MainboardChipModel.WinbondW83667HGIB,
        };

        /// <summary>
        /// Stores the known VIA vt 1211 hardware monitor chips entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_viaVt1211HardwareMonitorChips =
        {
            MainboardChipModel.ViaVT1211,
        };

        /// <summary>
        /// Stores the known national PC87x hardware monitor chips entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_nationalPc873xxHardwareMonitorChips =
        {
            MainboardChipModel.NationalPC87360,
            MainboardChipModel.NationalPC87363,
            MainboardChipModel.NationalPC87364,
            MainboardChipModel.NationalPC87365,
            MainboardChipModel.NationalPC87366,
        };

        /// <summary>
        /// Stores the known SMSC LPC47 hardware monitor chips entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_smscLpc47HardwareMonitorChips =
        {
            MainboardChipModel.SmscLpc47b27x,
            MainboardChipModel.SmscLpc47m112,
            MainboardChipModel.SmscLpc47m120,
            MainboardChipModel.SmscLpc47m14x,
            MainboardChipModel.SmscLpc47m192,
            MainboardChipModel.SmscLpc47m292,
            MainboardChipModel.SmscLpc47b397,
            MainboardChipModel.SmscSch5307,
            MainboardChipModel.SmscSch5317,
            MainboardChipModel.SmscSch5327,
        };

        #endregion

        #region Public

        /// <summary>
        /// Creates default profiles.
        /// </summary>
        /// <returns>The shared, read-only default profile entries.</returns>
        public static IReadOnlyList<ISuperIOBoardProfile> CreateDefaultProfiles()
        {
            return DefaultProfilesHolder.Profiles;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates the shared default profile catalog.
        /// </summary>
        /// <returns>The read-only default profile entries.</returns>
        private static IReadOnlyList<ISuperIOBoardProfile> CreateDefaultProfilesCore()
        {
            // Registration order is intentional: exact board profiles are considered before the
            // manufacturer-wide fallbacks that follow each group.
            var profiles = new List<ISuperIOBoardProfile>
            {
                new AbitAn8(),
                new AbitAT7(),
                new AbitAw9D(),
                new AbitFatal1ty(),
                new AbitIp35(),
                new AbitIx38(),
                new AbitIx48(),
                new AbitKD7(),
                new AbitKn8(),
                new AbitKR7(),
                new AbitKV7(),
                new AbitKX7(),
                new AbitSA7(),
                new AbitSD7(),
                new AbitWinbondBoardProfile(),
                CreateAbitWinbondProfile(),

                new AcerNitroNct668xBoardProfile(),
                new AcerPredatorNct668xBoardProfile(),

                new AlbatronIteBoardProfile(),
                CreateAlbatronIteProfile(),

                new AOpenWinbondBoardProfile(),
                CreateAOpenWinbondProfile(),

                new Asrock760DE3(),
                new Asrock760GMH3(),
                new Asrock760iCafe(),
                new Asrock770Extreme3(),
                new Asrock770iCafe(),
                new Asrock870iCafe(),
                new Asrock880GExtreme3(),
                new Asrock880GMH(),
                new Asrock880GMLe(),
                new Asrock880GPro(),
                new Asrock880GPro3(),
                new Asrock880GXExtreme3(),
                new Asrock890FX(),
                new Asrock890GMH(),
                new Asrock890GMPro3(),
                new Asrock890GX(),
                new Asrock945GC(),
                new Asrock960GM(),
                new Asrock970DE(),
                new Asrock970Ex(),
                new Asrock970Extreme4(),
                new Asrock970MPro3(),
                new Asrock970Pro3(),
                new Asrock980DE(),
                new Asrock990FX(),
                new Asrock990FXExtreme3(),
                new Asrock990FXExtreme9(),
                new Asrock990FXProfessional(),
                new AsrockA230GC(),
                new AsrockA300MStx(),
                new AsrockA320MAc(),
                new AsrockA320MDvsR3(),
                new AsrockA320MDvsR4(),
                new AsrockA320MHdvR3(),
                new AsrockA320MHdvR4(),
                new AsrockA320MItx(),
                new AsrockA330GC(),
                new AsrockA330GCDash(),
                new AsrockA520MHdv(),
                new AsrockA520MHdvp(),
                new AsrockA520MItx(),
                new AsrockA520MPhantom(),
                new AsrockA520MPro4(),
                new AsrockA520MTw(),
                new AsrockA55iCafe(),
                new AsrockA55Pro3(),
                new AsrockA55Pro4M(),
                new AsrockA620ILightning(),
                new AsrockA75Extreme6(),
                new AsrockA75MGE(),
                new AsrockA75Pro4(),
                new AsrockA760GMDash(),
                new AsrockA760GMDashLe(),
                new AsrockA760GMH(),
                new AsrockA770DE(),
                new AsrockA780GE(),
                new AsrockA780LM(),
                new AsrockA785GMDashLe(),
                new AsrockA785GMDashS(),
                new AsrockAB350GamingItx(),
                new AsrockAB350GamingK4(),
                new AsrockAB350MHdvR2(),
                new AsrockAB350MHdvR3(),
                new AsrockAB350MHdvR4(),
                new AsrockAB350MPro4(),
                new AsrockAB350Pro4(),
                new AsrockAM1B(),
                new AsrockB150AX1(),
                new AsrockB150GamingK4(),
                new AsrockB250MPro4(),
                new AsrockB365MItx(),
                new AsrockB450GamingItx(),
                new AsrockB450MAcR20(),
                new AsrockB450MGaming(),
                new AsrockB450MHdvR4(),
                new AsrockB450MPro4(),
                new AsrockB450Pro4(),
                new AsrockB460MHdv(),
                new AsrockB460MItx(),
                new AsrockB460MPro(),
                new AsrockB460MSteel(),
                new AsrockB460Phantom(),
                new AsrockB460Pro(),
                new AsrockB550Extreme4(),
                new AsrockB550MC(),
                new AsrockB550MHdv(),
                new AsrockB550MItx(),
                new AsrockB550PgVelocita(),
                new AsrockB550Phantom(),
                new AsrockB550PhantomGamingItx(),
                new AsrockB550Pro4(),
                new AsrockB550SteelLegend(),
                new AsrockB550Taichi(),
                new AsrockB550Tw(),
                new AsrockB560MItx(),
                new AsrockB650EItx(),
                new AsrockB650ELive(),
                new AsrockB650EPgItx(),
                new AsrockB650EPgRiptide(),
                new AsrockB650ESteel(),
                new AsrockB650ESteelLegend(),
                new AsrockB650ETaichi(),
                new AsrockB650I(),
                new AsrockB650ILightning(),
                new AsrockB650Live(),
                new AsrockB650LiveMixer(),
                new AsrockB650MProX3d(),
                new AsrockB650PgLightning(),
                new AsrockB650ProRs(),
                new AsrockB650Steel(),
                new AsrockB650SteelLegend(),
                new AsrockB660MC(),
                new AsrockB660MHdv(),
                new AsrockB660MHdvpD5(),
                new AsrockB660MItx(),
                new AsrockB660MPhantom(),
                new AsrockB660MPro(),
                new AsrockB660MSteel(),
                new AsrockB660Pro(),
                new AsrockB75M(),
                new AsrockB75MDASH(),
                new AsrockB75MDGS(),
                new AsrockB75MGL(),
                new AsrockB75MR20(),
                new AsrockB75Pro3(),
                new AsrockB760ILightning(),
                new AsrockB760MC(),
                new AsrockB760MCD4(),
                new AsrockB760MHdvM2D4(),
                new AsrockB760MHdvp(),
                new AsrockB760MItx(),
                new AsrockB760MItxWifiD4(),
                new AsrockB760MPg(),
                new AsrockB760MPgLighteningD4(),
                new AsrockB760MPgRiptideD4(),
                new AsrockB760MPro(),
                new AsrockB760MProRsD4(),
                new AsrockB760MSteel(),
                new AsrockB760Tw(),
                new AsrockB760TwSlashD4(),
                new AsrockB850ILightning(),
                new AsrockB850LiveMixer(),
                new AsrockB850Pro(),
                new AsrockB850Riptide(),
                new AsrockB850SteelLegend(),
                new AsrockB85M(),
                new AsrockB85MDashItx(),
                new AsrockB85Pro4(),
                new AsrockB85TMDashItx(),
                new AsrockB860ILightning(),
                new AsrockB860IWifi(),
                new AsrockB860MH2(),
                new AsrockB860MPro(),
                new AsrockB860MX(),
                new AsrockB860Pro(),
                new AsrockB860Tw(),
                new AsrockC216WS(),
                new AsrockE3v5Ws(),
                new AsrockFM2A75Pro4(),
                new AsrockFM2A85XExtreme4(),
                new AsrockFM2A85XExtreme6(),
                new AsrockFM2A85XPro4(),
                new AsrockG31De(),
                new AsrockG31M(),
                new AsrockG31MSe(),
                new AsrockG31MVs(),
                new AsrockG41CGs(),
                new AsrockG41CS(),
                new AsrockG41CVs(),
                new AsrockG41D3S(),
                new AsrockG41MGe(),
                new AsrockG41MGs(),
                new AsrockG41MHDash(),
                new AsrockG41MHSlash(),
                new AsrockG41MLe(),
                new AsrockG41MS(),
                new AsrockG41MS3(),
                new AsrockG41MV(),
                new AsrockG43MGe(),
                new AsrockG43MhGe(),
                new AsrockG965MS(),
                new AsrockH110MDgs(),
                new AsrockH110MDs(),
                new AsrockH170AX1(),
                new AsrockH170MItx(),
                new AsrockH170Performance(),
                new AsrockH170Pro4(),
                new AsrockH270MItx(),
                new AsrockH270MPerformance(),
                new AsrockH270MPro4(),
                new AsrockH310MGM2(),
                new AsrockH310MHdvM2(),
                new AsrockH310MHdvp(),
                new AsrockH410MAc(),
                new AsrockH410MHdvM2(),
                new AsrockH410MHdvp(),
                new AsrockH470MHdvM2(),
                new AsrockH470MItx(),
                new AsrockH470Steel(),
                new AsrockH570MItx(),
                new AsrockH570PhantomGaming4(),
                new AsrockH570SteelLegend(),
                new AsrockH610MH(),
                new AsrockH610MHdvM2(),
                new AsrockH610MHdvpD5(),
                new AsrockH610MItx(),
                new AsrockH61De(),
                new AsrockH61MGs(),
                new AsrockH61MH(),
                new AsrockH61MHgs(),
                new AsrockH61MHvgs(),
                new AsrockH61MItx(),
                new AsrockH61MPs2(),
                new AsrockH61MS(),
                new AsrockH61MV(),
                new AsrockH61MvItx(),
                new AsrockH670MItx(),
                new AsrockH670MProRs(),
                new AsrockH670PgRiptide(),
                new AsrockH670SteelLegend(),
                new AsrockH67De(),
                new AsrockH67DE3(),
                new AsrockH67MGe(),
                new AsrockH67MItx(),
                new AsrockH67MSlashSi(),
                new AsrockH67Msi(),
                new AsrockH710(),
                new AsrockH77Pro4M(),
                new AsrockH77Ws(),
                new AsrockH81M(),
                new AsrockH81MDashItx(),
                new AsrockH870(),
                new AsrockH87EDashItx(),
                new AsrockH87M(),
                new AsrockH87MDashItx(),
                new AsrockHM87(),
                new AsrockImb186(),
                new AsrockImb190(),
                new AsrockImb193(),
                new AsrockImb196(),
                new AsrockKWH87(),
                new AsrockM3a760gm(),
                new AsrockM3n78(),
                new AsrockN3150BDashItx(),
                new AsrockN3700DashItx(),
                new AsrockN61PDash(),
                new AsrockN68CDash(),
                new AsrockN68DashG(),
                new AsrockN68DashS(),
                new AsrockN68PVDashG(),
                new AsrockN68PVDashS(),
                new AsrockN73PVDash(),
                new AsrockN73VDashS(),
                new AsrockN7ADDashSli(),
                new AsrockP41CDe(),
                new AsrockP43CMe(),
                new AsrockP43De(),
                new AsrockP43De2(),
                new AsrockP43De3(),
                new AsrockP43ICafe(),
                new AsrockP43Me(),
                new AsrockP43Pro(),
                new AsrockP45De(),
                new AsrockP45De3(),
                new AsrockP45Pro(),
                new AsrockP45R1600(),
                new AsrockP4Ig41C(),
                new AsrockP55De(),
                new AsrockP55Deluxe(),
                new AsrockP55Deluxe3(),
                new AsrockP55Extreme(),
                new AsrockP55Extreme3(),
                new AsrockP55Extreme4(),
                new AsrockP55M(),
                new AsrockP55Pro(),
                new AsrockP5BDashDe(),
                new AsrockP5BPro(),
                new AsrockP67Extreme3(),
                new AsrockP67Extreme4(),
                new AsrockP67Extreme6(),
                new AsrockP67MPro(),
                new AsrockP67Pro(),
                new AsrockP67Pro3(),
                new AsrockP67ProUsb3(),
                new AsrockP67Transformer(),
                new AsrockP75Pro3(),
                new AsrockPredatorPO5(),
                new AsrockPV2000(),
                new AsrockPV530(),
                new AsrockQ1900DashHt(),
                new AsrockQ1900DashItx(),
                new AsrockQ1900DCDashItx(),
                new AsrockQ1900TMDashItx(),
                new AsrockQ2900DashItx(),
                new AsrockQ77Pro3(),
                new AsrockTRX40(),
                new AsrockTRX40Creator(),
                new AsrockW480Creator(),
                new AsrockW790(),
                new AsrockWRX80Creator(),
                new AsrockX370MHdv(),
                new AsrockX370MHdvR4(),
                new AsrockX370MPro4(),
                new AsrockX370MPro4Dash(),
                new AsrockX370MPro4F(),
                new AsrockX370MPro4R2(),
                new AsrockX38Turbo(),
                new AsrockX399PhantomGaming(),
                new AsrockX570Aqua(),
                new AsrockX570Creator(),
                new AsrockX570PgVelocita(),
                new AsrockX570PhantomGamingItx(),
                new AsrockX570TaichiRazer(),
                new AsrockX58Deluxe(),
                new AsrockX58Extreme(),
                new AsrockX58Extreme3(),
                new AsrockX58Extreme6(),
                new AsrockX58SuperComputer(),
                new AsrockX670EProRs(),
                new AsrockX670ESteel(),
                new AsrockX670ESteelLegend(),
                new AsrockX670ETaichi(),
                new AsrockX79Extreme11(),
                new AsrockX79Extreme4(),
                new AsrockX79Extreme6(),
                new AsrockX79Extreme7(),
                new AsrockX79Extreme9(),
                new AsrockX79Pro4M(),
                new AsrockX870ENova(),
                new AsrockX870ETaichi(),
                new AsrockX870ProRs(),
                new AsrockX870Riptide(),
                new AsrockX870SteelLegend(),
                new AsrockX870TaichiCreator(),
                new AsrockX99Oc(),
                new AsrockX99Professional(),
                new AsrockZ170Extreme6(),
                new AsrockZ170Extreme7(),
                new AsrockZ170GamingK4(),
                new AsrockZ170GamingK6(),
                new AsrockZ170MItx(),
                new AsrockZ170MOc(),
                new AsrockZ170MPIO2(),
                new AsrockZ170Oc(),
                new AsrockZ170Pro4(),
                new AsrockZ170Pro4D3(),
                new AsrockZ170Professional(),
                new AsrockZ270MItx(),
                new AsrockZ270MPro4(),
                new AsrockZ270ProfessionalGamingI7(),
                new AsrockZ270Taichi(),
                new AsrockZ370MItx(),
                new AsrockZ370MPro4(),
                new AsrockZ370ProfessionalGamingI7(),
                new AsrockZ370Taichi(),
                new AsrockZ390MItx(),
                new AsrockZ390MPro4(),
                new AsrockZ390PhantomGaming9(),
                new AsrockZ390PhantomGamingItx(),
                new AsrockZ390Taichi(),
                new AsrockZ490Aqua(),
                new AsrockZ490Extreme(),
                new AsrockZ490MItx(),
                new AsrockZ490PhantomGamingItx(),
                new AsrockZ490Taichi(),
                new AsrockZ590C(),
                new AsrockZ590Extreme(),
                new AsrockZ590MItx(),
                new AsrockZ590MPro4(),
                new AsrockZ590OcFormula(),
                new AsrockZ590PgVelocita(),
                new AsrockZ590PhantomGaming4(),
                new AsrockZ590PhantomGamingItx(),
                new AsrockZ590Pro(),
                new AsrockZ590Pro4(),
                new AsrockZ590SteelLegend(),
                new AsrockZ590Taichi(),
                new AsrockZ68Extreme3(),
                new AsrockZ68Extreme4(),
                new AsrockZ68Extreme7(),
                new AsrockZ68Pro3M(),
                new AsrockZ690Aqua(),
                new AsrockZ690C(),
                new AsrockZ690Extreme(),
                new AsrockZ690MItx(),
                new AsrockZ690MPgRiptideD5(),
                new AsrockZ690MPhantomGaming4(),
                new AsrockZ690PgRiptide(),
                new AsrockZ690PgVelocita(),
                new AsrockZ690PhantomGaming(),
                new AsrockZ690PhantomGamingItx(),
                new AsrockZ690ProRs(),
                new AsrockZ690SteelLegend(),
                new AsrockZ690SteelLegendD5(),
                new AsrockZ690SteelLegendWifi6ED5(),
                new AsrockZ690Taichi(),
                new AsrockZ75Extreme4(),
                new AsrockZ75Extreme6(),
                new AsrockZ77EItx(),
                new AsrockZ77Extreme11(),
                new AsrockZ77Extreme3(),
                new AsrockZ77Extreme4(),
                new AsrockZ77Extreme6(),
                new AsrockZ77Extreme9(),
                new AsrockZ77Oc(),
                new AsrockZ77OCFormula(),
                new AsrockZ77Pro3(),
                new AsrockZ77Pro4(),
                new AsrockZ77Ws(),
                new AsrockZ790CD4(),
                new AsrockZ790LiveMixer(),
                new AsrockZ790MItx(),
                new AsrockZ790MPgLighteningD4(),
                new AsrockZ790Nova(),
                new AsrockZ790PgItx(),
                new AsrockZ790PgItxTB4(),
                new AsrockZ790PgLighteningD4(),
                new AsrockZ790ProRsD4(),
                new AsrockZ790SteelLegend(),
                new AsrockZ790Taichi(),
                new AsrockZ87EITX(),
                new AsrockZ87Extreme11(),
                new AsrockZ87Extreme3(),
                new AsrockZ87Extreme6(),
                new AsrockZ87Extreme9(),
                new AsrockZ87MOcFormula(),
                new AsrockZ87OcFormula(),
                new AsrockZ87Pro3(),
                new AsrockZ87Pro4(),
                new AsrockZ890C(),
                new AsrockZ890INova(),
                new AsrockZ890Lightning(),
                new AsrockZ890LiveMixer(),
                new AsrockZ890MRiptide(),
                new AsrockZ890Nova(),
                new AsrockZ890Plus(),
                new AsrockZ890Pro(),
                new AsrockZ890Riptide(),
                new AsrockZ890SteelLegend(),
                new AsrockZ890Taichi(),
                new AsrockZ890TaichiAqua(),
                new AsrockZ890TaichiOcf(),
                new AsrockZ97EDashItx(),
                new AsrockZ97Oc(),
                new AsrockZH77(),
                new AsrockAmd500ReferenceNct67xxBoardProfile(),
                new AsrockAmd600RiptideLightningNct67xxBoardProfile(),
                new AsrockAmd900SeriesNct67xxBoardProfile(),
                new AsrockAmdA55A75Fm2Nct67xxBoardProfile(),
                new AsrockAmdNct668xBoardProfile(),
                new AsrockB550ExtremeNct67xxBoardProfile(),
                new AsrockCreatorNct668xBoardProfile(),
                new AsrockIntel200300SeriesNct67xxBoardProfile(),
                new AsrockIntel500ReferenceNct67xxBoardProfile(),
                new AsrockIntel500SeriesNct67xxBoardProfile(),
                new AsrockIntelB75Q77Nct67xxBoardProfile(),
                new AsrockIntelP67Z68Nct67xxBoardProfile(),
                new AsrockIntelZ590ExtremeProNct67xxBoardProfile(),
                new AsrockIntelZ77X79Nct67xxBoardProfile(),
                new AsrockIntelZ87B85Nct67xxBoardProfile(),
                new AsrockPhantomGamingNct67xxBoardProfile(),
                new AsrockProRsNct67xxBoardProfile(),
                new AsrockRackNct67xxBoardProfile(),
                new AsrockSteelLegendNct67xxBoardProfile(),
                new AsrockTaichiNct67xxBoardProfile(),
                new AsrockZ690Z890Nct668xBoardProfile(),
                new AsrockZ790Nct668xBoardProfile(),
                CreateAsrockFintekProfile(),
                CreateAsrockIteProfile(),
                CreateAsrockLegacyNct67xxProfile(),
                CreateAsrockNct61xxProfile(),
                CreateAsrockNct668xProfile(),
                CreateAsrockNct67xxProfile(),
                CreateAsrockWinbondProfile(),

                new Asus970Pro(),
                new AsusA55M(),
                new AsusA7v600(),
                new AsusA7v880(),
                new AsusA7v8x(),
                new AsusA78M(),
                new AsusA88X(),
                new AsusA88XM(),
                new AsusA8N(),
                new AsusA8NVm(),
                new AsusAM1M(),
                new AsusB150ProGaming(),
                new AsusB350MDragon(),
                new AsusB650M(),
                new AsusB850M(),
                new AsusB85ME(),
                new AsusB85MG(),
                new AsusBlitzExtreme(),
                new AsusBlitzFormula(),
                new AsusCG8250(),
                new AsusCG8480(),
                new AsusCM6330(),
                new AsusCM6870(),
                new AsusCommando(),
                new AsusCrossblade(),
                new AsusDominus(),
                new AsusDSBF(),
                new AsusDSBV(),
                new AsusDSEB(),
                new AsusE35M1I(),
                new AsusE35M1M(),
                new AsusF1a55(),
                new AsusF1a75(),
                new AsusF1A75MLe(),
                new AsusF2a55(),
                new AsusF2a85(),
                new AsusG11CD(),
                new AsusG20A(),
                new AsusGL10CS(),
                new AsusH170ProGaming(),
                new AsusH61ME(),
                new AsusH87MPlus(),
                new AsusH97MPlus(),
                new AsusH97ProGamer(),
                new AsusJ3455I(),
                new AsusK8N(),
                new AsusM11BB(),
                new AsusM2A(),
                new AsusM2N(),
                new AsusM2NSliDeluxe(),
                new AsusM2V(),
                new AsusM3A(),
                new AsusM3A78T(),
                new AsusM3A79T(),
                new AsusM3N(),
                new AsusM4a77t(),
                new AsusM4a78(),
                new AsusM4a785d(),
                new AsusM4A785GHtpc(),
                new AsusM4A785M(),
                new AsusM4A785TDM(),
                new AsusM4A785TDV(),
                new AsusM4A785TM(),
                new AsusM4A78Am(),
                new AsusM4A78E(),
                new AsusM4A78Em(),
                new AsusM4A78Htpc(),
                new AsusM4a78l(),
                new AsusM4a78lt(),
                new AsusM4A78Plus(),
                new AsusM4A78Pro(),
                new AsusM4A78TE(),
                new AsusM4A78Vm(),
                new AsusM4A79Deluxe(),
                new AsusM4A79TDeluxe(),
                new AsusM4a79xtd(),
                new AsusM4a87td(),
                new AsusM4a88td(),
                new AsusM4a88tDash(),
                new AsusM4a89gtd(),
                new AsusM4n68t(),
                new AsusM4n72(),
                new AsusM4n78(),
                new AsusM4N78Am(),
                new AsusM4N78Pro(),
                new AsusM4n78Se(),
                new AsusM4N78Vm(),
                new AsusM4N82Deluxe(),
                new AsusM4n98(),
                new AsusM5a78(),
                new AsusM5A78LMLxPlus(),
                new AsusM5A78LMUSB3(),
                new AsusM5a87(),
                new AsusM5a88(),
                new AsusM5a97(),
                new AsusM5a99(),
                new AsusNcchDl(),
                new AsusNctD(),
                new AsusP10S(),
                new AsusP5ad2(),
                new AsusP5B(),
                new AsusP5G(),
                new AsusP5G41CMLx(),
                new AsusP5G41MLX2(),
                new AsusP5G41TMLx(),
                new AsusP5G41TMLX2(),
                new AsusP5GD(),
                new AsusP5GL(),
                new AsusP5K(),
                new AsusP5k3(),
                new AsusP5KDeluxe(),
                new AsusP5KE(),
                new AsusP5KPL(),
                new AsusP5KPLAm(),
                new AsusP5KPLAmIn(),
                new AsusP5KPLE(),
                new AsusP5KPLEpu(),
                new AsusP5KPLI(),
                new AsusP5KPLSe(),
                new AsusP5KPremium(),
                new AsusP5L(),
                new AsusP5m2(),
                new AsusP5N(),
                new AsusP5n32(),
                new AsusP5n7(),
                new AsusP5n72(),
                new AsusP5P(),
                new AsusP5Q(),
                new AsusP5RD1V(),
                new AsusP5RD1Vm(),
                new AsusP5RD2Vm(),
                new AsusP5SD(),
                new AsusP5V(),
                new AsusP5W(),
                new AsusP6T(),
                new AsusP6x58(),
                new AsusP7f7(),
                new AsusP7h55(),
                new AsusP7H55MLx(),
                new AsusP7h57(),
                new AsusP7p55(),
                new AsusP7P55DELx(),
                new AsusP7p55dLe(),
                new AsusP7p55dLx(),
                new AsusP7p55Lx(),
                new AsusP7P55M(),
                new AsusP7q57(),
                new AsusP8b75(),
                new AsusP8B75M(),
                new AsusP8BWs(),
                new AsusP8CWs(),
                new AsusP8h61(),
                new AsusP8H61I(),
                new AsusP8h67(),
                new AsusP8H67I(),
                new AsusP8H67MLe(),
                new AsusP8H67MLx(),
                new AsusP8h77(),
                new AsusP8H77I(),
                new AsusP8H77VLe(),
                new AsusP8p67(),
                new AsusP8P67M(),
                new AsusP8q67(),
                new AsusP8q77(),
                new AsusP8z68(),
                new AsusP8z77(),
                new AsusP8Z77V(),
                new AsusP8Z77VLx(),
                new AsusP8z77Ws(),
                new AsusP9D(),
                new AsusP9x79(),
                new AsusPcDl(),
                new AsusPrimeA320(),
                new AsusPrimeB350(),
                new AsusPrimeB550(),
                new AsusPrimeB550Plus(),
                new AsusPrimeX299DeluxeIi(),
                new AsusPrimeX299Edition30(),
                new AsusPrimeX370(),
                new AsusPrimeX370A(),
                new AsusPrimeX470(),
                new AsusPrimeX570P(),
                new AsusPrimeX570Pro(),
                new AsusPrimeX670EPro(),
                new AsusPrimeX670P(),
                new AsusPrimeX870(),
                new AsusPrimeZ270K(),
                new AsusPrimeZ270MPlus(),
                new AsusPrimeZ270P(),
                new AsusPrimeZ370A(),
                new AsusPrimeZ390A(),
                new AsusPrimeZ390MPlus(),
                new AsusPrimeZ390P(),
                new AsusPrimeZ490P(),
                new AsusPrimeZ490V(),
                new AsusPrimeZ590A(),
                new AsusPrimeZ690A(),
                new AsusPrimeZ690MPlusD4(),
                new AsusPrimeZ690P(),
                new AsusPrimeZ690PD4(),
                new AsusPrimeZ690PWifiD4(),
                new AsusPrimeZ790PD4(),
                new AsusPrimeZ790PWifiD4(),
                new AsusPrimeZ890M(),
                new AsusProArtB550(),
                new AsusProArtB650(),
                new AsusProArtB660CreatorD4(),
                new AsusProArtX570(),
                new AsusProArtX670(),
                new AsusProArtX870E(),
                new AsusProH510(),
                new AsusProWsC246(),
                new AsusProWsC422(),
                new AsusProWsC621(),
                new AsusProWsTrx50SageWifiIi(),
                new AsusProWsWrx90(),
                new AsusProWsX299(),
                new AsusProWsX570(),
                new AsusProWsZ390(),
                new AsusQ87ME(),
                new AsusRogCrosshairIiFormula(),
                new AsusRogCrosshairIiiFormula(),
                new AsusRogCrosshairIvFormula(),
                new AsusRogCrosshairVFormula(),
                new AsusRogCrosshairVi(),
                new AsusRogCrosshairViExtreme(),
                new AsusRogCrosshairVii(),
                new AsusRogCrosshairViii(),
                new AsusRogCrosshairViiiDark(),
                new AsusRogCrosshairViiiExtreme(),
                new AsusRogCrosshairViiiImpact(),
                new AsusRogCrosshairX670(),
                new AsusRogCrosshairX670EExtreme(),
                new AsusRogCrosshairX870(),
                new AsusRogCrosshairX870EApex(),
                new AsusRogCrosshairX870EExtreme(),
                new AsusRogCrosshairX870EHeroBtf(),
                new AsusRogMaximusExtreme(),
                new AsusRogMaximusFormula(),
                new AsusRogMaximusIiFormula(),
                new AsusRogMaximusIiGene(),
                new AsusRogMaximusIii(),
                new AsusRogMaximusIv(),
                new AsusRogMaximusIvExtremeZ(),
                new AsusRogMaximusIvGeneZ(),
                new AsusRogMaximusIx(),
                new AsusRogMaximusIxApex(),
                new AsusRogMaximusIxExtreme(),
                new AsusRogMaximusVExtreme(),
                new AsusRogMaximusVFormula(),
                new AsusRogMaximusVGene(),
                new AsusRogMaximusVi(),
                new AsusRogMaximusVii(),
                new AsusRogMaximusViiFormula(),
                new AsusRogMaximusViii(),
                new AsusRogMaximusViiiExtreme(),
                new AsusRogMaximusViiiFormula(),
                new AsusRogMaximusX(),
                new AsusRogMaximusXApex(),
                new AsusRogMaximusXExtreme(),
                new AsusRogMaximusXi(),
                new AsusRogMaximusXiApex(),
                new AsusRogMaximusXiExtreme(),
                new AsusRogMaximusXiGene(),
                new AsusRogMaximusXii(),
                new AsusRogMaximusXiiApex(),
                new AsusRogMaximusXiiExtreme(),
                new AsusRogMaximusXiii(),
                new AsusRogMaximusXiiiApex(),
                new AsusRogMaximusXiiiExtreme(),
                new AsusRogMaximusZ690Apex(),
                new AsusRogMaximusZ690Extreme(),
                new AsusRogMaximusZ790Apex(),
                new AsusRogMaximusZ790ApexEncore(),
                new AsusRogMaximusZ790Extreme(),
                new AsusRogMaximusZ890Apex(),
                new AsusRogMaximusZ890Extreme(),
                new AsusRogRampageExtreme(),
                new AsusRogRampageFormula(),
                new AsusRogRampageIi(),
                new AsusRogRampageIii(),
                new AsusRogRampageIiiBlack(),
                new AsusRogRampageIv(),
                new AsusRogRampageIvBlackEdition(),
                new AsusRogRampageIvExtreme(),
                new AsusRogRampageVEdition10(),
                new AsusRogRampageVExtreme(),
                new AsusRogRampageVi(),
                new AsusRogRampageViExtreme(),
                new AsusRogRampageViExtremeEncore(),
                new AsusRogRampageViExtremeOmega(),
                new AsusRogStrikerIiNse(),
                new AsusRogStrixB250IGaming(),
                new AsusRogStrixB360F(),
                new AsusRogStrixB360G(),
                new AsusRogStrixB360H(),
                new AsusRogStrixB360I(),
                new AsusRogStrixB365F(),
                new AsusRogStrixB350(),
                new AsusRogStrixB450E(),
                new AsusRogStrixB450F(),
                new AsusRogStrixB450I(),
                new AsusRogStrixB550(),
                new AsusRogStrixB550E(),
                new AsusRogStrixB550I(),
                new AsusRogStrixB550Xe(),
                new AsusRogStrixB650(),
                new AsusRogStrixB650EE(),
                new AsusRogStrixB650EI(),
                new AsusRogStrixB660AGamingWifiD4(),
                new AsusRogStrixB660IGaming(),
                new AsusRogStrixB760A(),
                new AsusRogStrixB760G(),
                new AsusRogStrixB850(),
                new AsusRogStrixB850E(),
                new AsusRogStrixB850I(),
                new AsusRogStrixH270IGaming(),
                new AsusRogStrixH370F(),
                new AsusRogStrixX299EGamingIi(),
                new AsusRogStrixX370F(),
                new AsusRogStrixX370I(),
                new AsusRogStrixX470F(),
                new AsusRogStrixX470I(),
                new AsusRogStrixX570(),
                new AsusRogStrixX570I(),
                new AsusRogStrixX670E(),
                new AsusRogStrixX670EI(),
                new AsusRogStrixX870(),
                new AsusRogStrixX870E(),
                new AsusRogStrixX870I(),
                new AsusRogStrixZ270GGaming(),
                new AsusRogStrixZ270HGaming(),
                new AsusRogStrixZ270I(),
                new AsusRogStrixZ370GGaming(),
                new AsusRogStrixZ370HGaming(),
                new AsusRogStrixZ370IGaming(),
                new AsusRogStrixZ390F(),
                new AsusRogStrixZ390H(),
                new AsusRogStrixZ390I(),
                new AsusRogStrixZ590A(),
                new AsusRogStrixZ590E(),
                new AsusRogStrixZ590I(),
                new AsusRogStrixZ690AGamingWifiD4(),
                new AsusRogStrixZ690I(),
                new AsusRogStrixZ790AGamingWifiD4(),
                new AsusRogStrixZ790I(),
                new AsusRogStrixZ890I(),
                new AsusRogZenithExtreme(),
                new AsusRogZenithExtremeAlpha(),
                new AsusRogZenithIi(),
                new AsusStrikerExtreme(),
                new AsusStrikerIiExtreme(),
                new AsusStrikerIiFormula(),
                new AsusTRX40(),
                new AsusTufB660MPlus(),
                new AsusTufB660MPlusD4(),
                new AsusTufB660MPlusWifiD4(),
                new AsusTufB660PlusD4(),
                new AsusTufB660PlusWifiD4(),
                new AsusTufB760Plus(),
                new AsusTufB760PlusWifiD4(),
                new AsusTufGamingB550(),
                new AsusTufGamingB550M(),
                new AsusTufGamingX570(),
                new AsusTufGamingX670E(),
                new AsusTufGamingX870(),
                new AsusTufB350M(),
                new AsusTufGryphonZ87(),
                new AsusTufGryphonZ97(),
                new AsusTufH670ProWifiD4(),
                new AsusTufSabertooth55(),
                new AsusTufSabertooth990FX(),
                new AsusTufSabertooth990FXR30(),
                new AsusTufSabertoothP67(),
                new AsusTufSabertoothX58(),
                new AsusTufSabertoothX79(),
                new AsusTufSabertoothX99(),
                new AsusTufSabertoothZ170(),
                new AsusTufSabertoothZ77(),
                new AsusTufSabertoothZ87(),
                new AsusTufSabertoothZ97(),
                new AsusTufX299Mark1(),
                new AsusTufX470(),
                new AsusTufZ270Mark2(),
                new AsusTufZ370Plus(),
                new AsusTufZ370Pro(),
                new AsusTufZ690Plus(),
                new AsusTufZ690PlusD4(),
                new AsusTufZ690PlusWifiD4(),
                new AsusTufZ790Btf(),
                new AsusTufZ790Pro(),
                new AsusTufZ890Pro(),
                new AsusWsC621(),
                new AsusWsZ890Ace(),
                new AsusX590(),
                new AsusX79Deluxe(),
                new AsusX99AIi(),
                new AsusX99DeluxeIi(),
                new AsusX99E10G(),
                new AsusZ10PE(),
                new AsusZ170A(),
                new AsusZ170Deluxe(),
                new AsusZ170IProGaming(),
                new AsusZ170Premium(),
                new AsusZ170Pro(),
                new AsusZ170ProGaming(),
                new AsusZ490Gundam(),
                new AsusZ590WifiGundam(),
                new AsusZ77A(),
                new AsusZ87Deluxe(),
                new AsusZ87Expert(),
                new AsusZ87K(),
                new AsusZ87Pro(),
                new AsusZ87Ws(),
                new AsusZ8NAD6(),
                new AsusZ97C(),
                new AsusZ97Deluxe(),
                new AsusZ97K(),
                new AsusZ97KUsb31(),
                new AsusZ97MPlus(),
                new AsusZ97P(),
                new AsusZ97Pro(),
                new AsusZ97ProGamer(),
                new AsusZ9PE(),
                new AsusB450IteBoardProfile(),
                new AsusGamingProNct67xxBoardProfile(),
                new AsusKfn4DreWinbondBoardProfile(),
                new AsusLegacyWinbondBoardProfile(),
                new AsusPrimeModernNct67xxBoardProfile(),
                new AsusProArtNct67xxBoardProfile(),
                new AsusProWsNct67xxBoardProfile(),
                new AsusRogCrosshairNct67xxBoardProfile(),
                new AsusRogExtremeNct67xxBoardProfile(),
                new AsusRogMaximusNct67xxBoardProfile(),
                new AsusRogRampageNct67xxBoardProfile(),
                new AsusRogStrixNct67xxBoardProfile(),
                new AsusRogZenithNct67xxBoardProfile(),
                new AsusTufModernNct668xBoardProfile(),
                new AsusTufPrimeNct67xxBoardProfile(),
                new AsusWorkstationNct67xxBoardProfile(),
                CreateAsusFintekProfile(),
                CreateAsusIteProfile(),
                CreateAsusNct61xxProfile(),
                CreateAsusNct67xxProfile(),
                CreateAsusWinbondProfile(),

                new BiostarIteBoardProfile(),
                new BiostarRacingNct67xxBoardProfile(),
                new BiostarZ590Nct67xxBoardProfile(),
                CreateBiostarFintekProfile(),
                CreateBiostarIteProfile(),

                new ColorfulA68M(),
                new ColorfulB650A(),
                new ColorfulB650MDashE(),
                new ColorfulB650MDashPlus(),
                new ColorfulB850I(),
                new ColorfulB850MDashA(),
                new ColorfulB850MDashE(),
                new ColorfulB850MDashT(),
                new ColorfulBattleAxB850MPlus(),
                new ColorfulColorfireB650M(),
                new ColorfulCvnB850M(),
                new ColorfulCvnB850MGamingOc(),
                new ColorfulCvnX870(),
                new ColorfulCvnZ790D5(),
                new ColorfulH610MGha(),
                new ColorfulIgameB860MUltra(),
                new ColorfulIgameX870(),
                new ColorfulIgameZ790D5Neptune(),
                new ColorfulIgameZ790D5Vulcan(),
                new ColorfulIgameZ890(),
                new ColorfulIgameZ890Vulcan(),
                new ColorfulX870A(),
                new ColorfulAmd800Nct668xBoardProfile(),
                new ColorfulAmd800Nct67xxBoardProfile(),
                new ColorfulBattleAxNct668xBoardProfile(),
                new ColorfulBattleAxNct67xxBoardProfile(),
                new ColorfulIgameNct668xBoardProfile(),
                new ColorfulIgameNct67xxBoardProfile(),
                CreateColorfulNct668xProfile(),
                CreateColorfulNct67xxProfile(),

                new DellPowerEdge2650WinbondBoardProfile(),
                new DellXps8700(),
                new DellPowerEdgeNct67xxBoardProfile(),
                new DellPrecisionNct67xxBoardProfile(),
                new DellXps710Nct67xxBoardProfile(),

                new DieboldR10Q370Uatx(),
                new DieboldR20H310Uatx(),
                new DieboldT10Q670EMitx(),
                new DieboldT20H610EMitx(),
                new DieboldU10AdlUatx(),
                new DieboldU20AdlAio(),

                new Dfi785G(),
                new Dfi790FX(),
                new Dfi790GX(),
                new Dfi975X(),
                new DfiBiP35(),
                new DfiBloodIron(),
                new DfiCFX3200(),
                new DfiDkP35(),
                new DfiDkP45(),
                new DfiICFX3200(),
                new DfiInfinity(),
                new DfiJrP45(),
                new DfiLanparty(),
                new DfiLpUtNF4(),
                new DfiNF4(),
                new DfiNF590(),
                new DfiP35(),
                new DfiP45(),
                new DfiP55(),
                new DfiRDX200(),
                new DfiX38(),
                new DfiX48(),
                new DfiX58(),
                new DfiLanpartyNct67xxBoardProfile(),
                new DfiWinbondBoardProfile(),
                CreateDfiWinbondProfile(),

                new EkfSc5Nct67xxBoardProfile(),

                new ElitegroupA740Gm(),
                new Epox5Lda(),
                new Epox8Npa(),
                new Epox9Npa(),
                new Epox9Npa3Sli(),
                new Epox9Npa7(),
                new EpoxAd580(),
                new EpoxAf4(),
                new EpoxAf550(),
                new EpoxAf550P(),
                new EpoxAf570(),
                new EpoxAf570Plus(),
                new EpoxAf590(),
                new EpoxG945(),
                new EpoxGf6100(),
                new EpoxGf6105(),
                new EpoxGz945(),
                new EpoxMf4(),
                new EpoxMf4U(),
                new EpoxMf570(),
                new EpoxP945(),
                new EpoxP965(),
                new EpoxPl945(),

                new ElitegroupA785Gm(),
                new ElitegroupA790Gxm(),
                new ElitegroupA85S3(),
                new ElitegroupA880(),
                new ElitegroupA890(),
                new ElitegroupNforce4(),
                new ElitegroupP55H(),
                new ElitegroupP965T(),
                new ElitegroupPx1(),
                new ElitegroupRs480M(),
                new ElitegroupRs482M(),
                new ElitegroupRs485MM(),
                new ElitegroupIteBoardProfile(),
                CreateElitegroupFintekProfile(),
                CreateElitegroupIteProfile(),

                new Evga122YwE173(),
                new Evga132YwE178(),
                new Evga132YwE179(),
                new Evga132YwE180(),
                new Evga140SsE177(),
                new Evga142SsE178(),
                new Evga142SxE297(),
                new Evga151SxE299(),
                new EvgaCkNf78(),
                new EvgaCkNf79(),
                new EvgaE097(),
                new EvgaE695(),
                new EvgaE699(),
                new EvgaE756(),
                new EvgaE757(),
                new EvgaE758(),
                new EvgaE759(),
                new EvgaE760(),
                new EvgaE761(),
                new EvgaE762(),
                new EvgaE769(),
                new EvgaE789(),
                new EvgaE972(),
                new EvgaE973(),
                new EvgaE977(),
                new EvgaE979(),
                new EvgaE995(),
                new EvgaE999(),
                new EvgaSr2(),
                new EvgaSr3Dark(),
                new EvgaX299Dark(),
                new EvgaX299FtwK(),
                new EvgaZ390Dark(),
                new EvgaZ390Ftw(),
                new EvgaIteBoardProfile(),
                new EvgaModernNct67xxBoardProfile(),
                new EvgaWinbondBoardProfile(),
                CreateEvgaIteProfile(),
                CreateEvgaWinbondProfile(),

                new Foxconn945(),
                new Foxconn946(),
                new Foxconn965(),
                new Foxconn975(),
                new FoxconnA79A(),
                new FoxconnBlackOps(),
                new FoxconnBloodrage(),
                new FoxconnC51G(),
                new FoxconnC55A(),
                new FoxconnCK804(),
                new FoxconnDestroyer(),
                new FoxconnFlamingBlade(),
                new FoxconnG31(),
                new FoxconnG33(),
                new FoxconnG41(),
                new FoxconnG43(),
                new FoxconnH67S(),
                new FoxconnH77(),
                new FoxconnMars(),
                new FoxconnMCP55(),
                new FoxconnMCP61(),
                new FoxconnMCP65(),
                new FoxconnMCP68(),
                new FoxconnMCP72(),
                new FoxconnMcp73(),
                new FoxconnMCP78(),
                new FoxconnMcp7A(),
                new FoxconnN570(),
                new FoxconnP31(),
                new FoxconnP35(),
                new FoxconnP43(),
                new FoxconnP45(),
                new FoxconnP55(),
                new FoxconnQ45(),
                new FoxconnRd790(),
                new FoxconnRs690(),
                new FoxconnRS740(),
                new FoxconnRs780(),
                new FoxconnRs880(),
                new FoxconnRX780(),
                new FoxconnVX800(),
                new FoxconnX38(),
                new FoxconnZ77(),
                new FoxconnIteBoardProfile(),
                CreateFoxconnFintekProfile(),
                CreateFoxconnIteProfile(),

                new FujitsuNct67xxBoardProfile(),

                new Gigabyte6OXE(),
                new Gigabyte73PVM(),
                new Gigabyte73UM(),
                new Gigabyte7VT600(),
                new Gigabyte890FXA(),
                new Gigabyte890GPA(),
                new Gigabyte8I915(),
                new Gigabyte8IHXP(),
                new Gigabyte8IK1100(),
                new Gigabyte945G(),
                new Gigabyte945P(),
                new Gigabyte965P(),
                new Gigabyte970ADS3(),
                new Gigabyte990FX(),
                new Gigabyte990XA(),
                new GigabyteAX370GamingK7(),
                new GigabyteB460MD2v(),
                new GigabyteB460MD2vx(),
                new GigabyteB460MDs3h(),
                new GigabyteB460MGaming(),
                new GigabyteB460MPower(),
                new GigabyteB550AorusMaster(),
                new GigabyteB550AorusPro(),
                new GigabyteB550GamingX(),
                new GigabyteB550MAorusPro(),
                new GigabyteB550Ud(),
                new GigabyteB550Vision(),
                new GigabyteB560Aorus(),
                new GigabyteB560Hd(),
                new GigabyteB560MAorus(),
                new GigabyteB560MD3h(),
                new GigabyteB560MD3p(),
                new GigabyteB560MDs3h(),
                new GigabyteB650AeroG(),
                new GigabyteB650AorusPro(),
                new GigabyteB650AorusProAx(),
                new GigabyteB660AorusEliteAxDdr4(),
                new GigabyteB660AorusEliteDdr4(),
                new GigabyteB660AorusMaster(),
                new GigabyteB660AorusMasterDdr4(),
                new GigabyteB660Ds3hAcDdr4(),
                new GigabyteB660Ds3hAxDdr4(),
                new GigabyteB660Ds3hDdr4(),
                new GigabyteB660GamingXDdr4(),
                new GigabyteB660IAorusProDdr4(),
                new GigabyteB660MAorusEliteAxDdr4(),
                new GigabyteB660MAorusEliteDdr4(),
                new GigabyteB660MAorusProAxDdr4(),
                new GigabyteB660MAorusProDdr4(),
                new GigabyteB660MB660MD2h(),
                new GigabyteB660MD2HDdr4(),
                new GigabyteB660MD2HXSiDdr4(),
                new GigabyteB660MD3hDdr4(),
                new GigabyteB660MDs3hAxDdr4(),
                new GigabyteB660MDs3hDdr4(),
                new GigabyteB660MGamingAcDdr4(),
                new GigabyteB660MGamingDdr4(),
                new GigabyteB660MGamingXAxDdr4(),
                new GigabyteB660MGamingXDdr4(),
                new GigabyteB660MHD3(),
                new GigabyteB660MPower(),
                new GigabyteB660MPowerDdr4(),
                new GigabyteB760AEliteAxDdr4(),
                new GigabyteB760AMasterDdr4(),
                new GigabyteB760AorusEliteAxDdr4(),
                new GigabyteB760AorusEliteDdr4(),
                new GigabyteB760AorusMaster(),
                new GigabyteB760AorusMasterDdr4(),
                new GigabyteB760Ds3hA(),
                new GigabyteB760Ds3hAcCec(),
                new GigabyteB760Ds3hAcDdr4(),
                new GigabyteB760Ds3hAxDdr4(),
                new GigabyteB760Ds3hDdr4(),
                new GigabyteB760GamingXAxDdr4(),
                new GigabyteB760GamingXDdr4(),
                new GigabyteB760I(),
                new GigabyteB760IAorusProDdr4(),
                new GigabyteB760MA(),
                new GigabyteB760MAEliteAxDdr4(),
                new GigabyteB760MAEliteDdr4(),
                new GigabyteB760MAorusEliteAxDdr4(),
                new GigabyteB760MAorusEliteDdr4(),
                new GigabyteB760MAorusProAxDdr4(),
                new GigabyteB760MAorusProDdr4(),
                new GigabyteB760MAProAxDdr4(),
                new GigabyteB760MC(),
                new GigabyteB760MD(),
                new GigabyteB760MD2h(),
                new GigabyteB760MD2hDdr4(),
                new GigabyteB760MD2hxSiDdr4(),
                new GigabyteB760MD3h(),
                new GigabyteB760MD3hDdr4(),
                new GigabyteB760MDDdr4(),
                new GigabyteB760MDs3h(),
                new GigabyteB760MDs3hAxDdr4(),
                new GigabyteB760MDs3hDdr4(),
                new GigabyteB760ME(),
                new GigabyteB760MG(),
                new GigabyteB760MGaming(),
                new GigabyteB760MGamingAcDdr4(),
                new GigabyteB760MGamingDdr4(),
                new GigabyteB760MGamingX(),
                new GigabyteB760MGamingXAxDdr4(),
                new GigabyteB760MGamingXDdr4(),
                new GigabyteB760MH(),
                new GigabyteB760MHD3(),
                new GigabyteB760MHDdr4(),
                new GigabyteB760MKDdr4(),
                new GigabyteB760MPower(),
                new GigabyteB760MPowerDdr4(),
                new GigabyteB760MY(),
                new GigabyteB850AiTop(),
                new GigabyteB850AorusStealthIce(),
                new GigabyteC51MCP55(),
                new GigabyteEX58DS4(),
                new GigabyteEX58Extreme(),
                new GigabyteEX58UD3(),
                new GigabyteEX58UD4(),
                new GigabyteEX58UD4P(),
                new GigabyteEX58UD5(),
                new GigabyteF2a55(),
                new GigabyteF2a58(),
                new GigabyteF2a68(),
                new GigabyteF2a75(),
                new GigabyteF2a78(),
                new GigabyteF2a85(),
                new GigabyteF2a88(),
                new GigabyteG1Assassin(),
                new GigabyteG1Assassin2(),
                new GigabyteG1Guerrilla(),
                new GigabyteG1Sniper(),
                new GigabyteG1Sniper2(),
                new GigabyteG1SniperB5(),
                new GigabyteG1SniperB6(),
                new GigabyteG1SniperM3(),
                new GigabyteG1SniperM5(),
                new GigabyteG31MX(),
                new GigabyteG41MES2H(),
                new GigabyteGa770(),
                new GigabyteGa78LMTUSB3(),
                new GigabyteGa790(),
                new GigabyteGa870(),
                new GigabyteGa970(),
                new GigabyteGA990XAUD3(),
                new GigabyteGaA55(),
                new GigabyteGaA55M(),
                new GigabyteGaA75(),
                new GigabyteGaA75M(),
                new GigabyteGaA75N(),
                new GigabyteH570Hd(),
                new GigabyteH610IDdr4(),
                new GigabyteH610MD2vxSiDdr4(),
                new GigabyteH610MD2vxSiV2Ddr4(),
                new GigabyteH610MHDdr4(),
                new GigabyteH610MHV2Ddr4(),
                new GigabyteH610MKDdr4(),
                new GigabyteH610MS2Ddr4(),
                new GigabyteH610MS2hDdr4(),
                new GigabyteH610MS2hV2Ddr4(),
                new GigabyteH610MS2V2Ddr4(),
                new GigabyteH61MDS230(),
                new GigabyteHA65(),
                new GigabyteK8N(),
                new GigabyteM55S(),
                new GigabyteM56S(),
                new GigabyteM57SLI(),
                new GigabyteM59SLI(),
                new GigabyteM61P(),
                new GigabyteM61S(),
                new GigabyteM61V(),
                new GigabyteM68SM(),
                new GigabyteM78SM(),
                new GigabyteM85M(),
                new GigabyteMA69(),
                new GigabyteMA74(),
                new GigabyteMA770(),
                new GigabyteMA78(),
                new GigabyteMA785(),
                new GigabyteMA78GDs3h(),
                new GigabyteMA790(),
                new GigabyteN650SLI(),
                new GigabyteN680SLI(),
                new GigabyteP45Dq(),
                new GigabyteP45DS3P(),
                new GigabyteP45DS4(),
                new GigabyteP45DS5(),
                new GigabyteP45Ex(),
                new GigabyteP45TDs(),
                new GigabyteP45TEx(),
                new GigabyteP45Ud(),
                new GigabyteP65A(),
                new GigabyteP67A(),
                new GigabyteP67X(),
                new GigabytePA65(),
                new GigabyteQ570M(),
                new GigabyteQ670MD3hDdr4(),
                new GigabyteTRX40(),
                new GigabyteW790Ai(),
                new GigabyteX299AorusGaming(),
                new GigabyteX299AorusGaming3(),
                new GigabyteX299AorusGaming7(),
                new GigabyteX299AorusGaming9(),
                new GigabyteX299AorusMaster(),
                new GigabyteX299AorusUltra(),
                new GigabyteX299Designare(),
                new GigabyteX299SocChampion(),
                new GigabyteX299WU8(),
                new GigabyteX299XAorus(),
                new GigabyteX299XDesignare(),
                new GigabyteX570AorusElite(),
                new GigabyteX570Gaming(),
                new GigabyteX570SAorusElite(),
                new GigabyteX570SAorusMaster(),
                new GigabyteX570SGaming(),
                new GigabyteX570SI(),
                new GigabyteX570SUd(),
                new GigabyteX58A(),
                new GigabyteX670GamingX(),
                new GigabyteX79Ud(),
                new GigabyteX870AorusElite(),
                new GigabyteX870AorusEliteX3d(),
                new GigabyteX870AorusStealthIce(),
                new GigabyteX870AorusTachyon(),
                new GigabyteX870EAeroWood(),
                new GigabyteX870EAorusEliteX3d(),
                new GigabyteX870EAorusMaster(),
                new GigabyteX870EAorusMasterX3d(),
                new GigabyteX870EAorusPro(),
                new GigabyteX870EAorusProX3d(),
                new GigabyteX870EAorusXtreme(),
                new GigabyteX870EAorusXtremeX3d(),
                new GigabyteZ170XGaming7(),
                new GigabyteZ270NWifi(),
                new GigabyteZ490AorusMaster(),
                new GigabyteZ490AorusPro(),
                new GigabyteZ490AorusUltra(),
                new GigabyteZ490AorusXtreme(),
                new GigabyteZ490Designare(),
                new GigabyteZ490MDs3(),
                new GigabyteZ490VisionD(),
                new GigabyteZ590AorusElite(),
                new GigabyteZ590AorusMaster(),
                new GigabyteZ590AorusPro(),
                new GigabyteZ590AorusTachyon(),
                new GigabyteZ590AorusUltra(),
                new GigabyteZ590AorusXtreme(),
                new GigabyteZ590AorusXtremeWaterforce(),
                new GigabyteZ590AorusXtremeWb(),
                new GigabyteZ590EssenceX(),
                new GigabyteZ590Gaming(),
                new GigabyteZ590Ud(),
                new GigabyteZ590VisionD(),
                new GigabyteZ590VisionG(),
                new GigabyteZ690AeroD(),
                new GigabyteZ690AeroG(),
                new GigabyteZ690AeroGDdr4(),
                new GigabyteZ690AorusEliteAxDdr4(),
                new GigabyteZ690AorusEliteDdr4(),
                new GigabyteZ690AorusMaster(),
                new GigabyteZ690AorusPro(),
                new GigabyteZ690AorusProDdr4(),
                new GigabyteZ690AorusTachyon(),
                new GigabyteZ690AorusUltra(),
                new GigabyteZ690AorusXtreme(),
                new GigabyteZ690AorusXtremeWb(),
                new GigabyteZ690GamingXDdr4(),
                new GigabyteZ690IAorusUltraDdr4(),
                new GigabyteZ690IAorusUltraLiteDdr4(),
                new GigabyteZ690IAorusUltraPlusDdr4(),
                new GigabyteZ690MAorusEliteAxDdr4(),
                new GigabyteZ690MAorusEliteDdr4(),
                new GigabyteZ690MDs3hDdr4(),
                new GigabyteZ690UdAxDdr4(),
                new GigabyteZ690UdDdr4(),
                new GigabyteZ77XUp(),
                new GigabyteZ77XUP7(),
                new GigabyteZ790AEliteAxDdr4(),
                new GigabyteZ790AeroG(),
                new GigabyteZ790AorusEliteAxDdr4(),
                new GigabyteZ790AorusEliteDdr4(),
                new GigabyteZ790AorusMaster(),
                new GigabyteZ790AorusProX(),
                new GigabyteZ790AorusTachyon(),
                new GigabyteZ790AorusXtreme(),
                new GigabyteZ790AorusXtremeWb(),
                new GigabyteZ790APro(),
                new GigabyteZ790AXtreme(),
                new GigabyteZ790DDdr4(),
                new GigabyteZ790Eagle(),
                new GigabyteZ790IAorus(),
                new GigabyteZ790MA(),
                new GigabyteZ790SDdr4(),
                new GigabyteZ790SWifiDdr4(),
                new GigabyteZ87XOc(),
                new GigabyteZ87XUD5H(),
                new GigabyteZ890AeroD(),
                new GigabyteZ890AiTop(),
                new GigabyteZ890AorusElitePlus(),
                new GigabyteZ890AorusEliteWifi7Plus(),
                new GigabyteZ890AorusEliteX(),
                new GigabyteZ890AorusMaster(),
                new GigabyteZ890AorusTachyon(),
                new GigabyteZ890AorusTachyonIce(),
                new GigabyteZ890AorusXtreme(),
                new GigabyteZ890EaglePlus(),
                new GigabyteZ890EagleWifi7Plus(),
                new GigabyteAeroDesignareNct668xBoardProfile(),
                new GigabyteAmd600800SeriesNct668xBoardProfile(),
                new GigabyteAmd600800SeriesNct67xxBoardProfile(),
                new GigabyteAorusNct668xBoardProfile(),
                new GigabyteAorusNct67xxBoardProfile(),
                new GigabyteDesignareAeroNct67xxBoardProfile(),
                new GigabyteGamingUltraDurableNct67xxBoardProfile(),
                new GigabyteGamingXAxNct67xxBoardProfile(),
                new GigabyteIntel400SeriesNct67xxBoardProfile(),
                new GigabyteIntel600800SeriesNct67xxBoardProfile(),
                new GigabyteLegacyIntelNct67xxBoardProfile(),
                new GigabyteServerNct67xxBoardProfile(),
                new GigabyteTachyonNct67xxBoardProfile(),
                new GigabyteUdNct67xxBoardProfile(),
                CreateGigabyteFintekProfile(),
                CreateGigabyteIteProfile(),
                CreateGigabyteNct61xxProfile(),
                CreateGigabyteNct668xProfile(),
                CreateGigabyteNct67xxProfile(),
                CreateGigabyteWinbondProfile(),

                new HpEliteDeskNct67xxBoardProfile(),
                new HpZ800Workstation(),
                new HpZ400Workstation(),
                new HpEnvyLaptopNct67xxBoardProfile(),
                new HpOmenNct67xxBoardProfile(),
                new HpZ800Nct67xxBoardProfile(),
                new HpZWorkstationNct67xxBoardProfile(),

                new HuaweiDesktopNct67xxBoardProfile(),
                new HuaweiNct67xxBoardProfile(),

                new IeiB217(),
                new IeiB429(),

                new IntelD2500(),
                new IntelD2500CC(),
                new IntelD2550(),
                new IntelD2700(),
                new IntelD33217(),
                new IntelD34010(),
                new IntelD53427(),
                new IntelD5400Xs(),
                new IntelD54250(),
                new IntelD945GCZ(),
                new IntelD945GTP(),
                new IntelD955Xbk(),
                new IntelD955XCS(),
                new IntelD975Xbx(),
                new IntelD975Xbx2(),
                new IntelDb65(),
                new IntelDb75(),
                new IntelDB75EN(),
                new IntelDCP847(),
                new IntelDE3815(),
                new IntelDH55(),
                new IntelDh61(),
                new IntelDh67(),
                new IntelDh77(),
                new IntelDH77DF(),
                new IntelDH77EB(),
                new IntelDH77KC(),
                new IntelDN2800(),
                new IntelDN2820(),
                new IntelDP43(),
                new IntelDP45(),
                new IntelDP55(),
                new IntelDp55Kg(),
                new IntelDp67(),
                new IntelDp67Bg(),
                new IntelDq45Cb(),
                new IntelDQ57TM(),
                new IntelDq67(),
                new IntelDq67Sw(),
                new IntelDq77(),
                new IntelDQ77CP(),
                new IntelDQ77KB(),
                new IntelDQ77MK(),
                new IntelDx38Bt(),
                new IntelDx48Bt(),
                new IntelDX58(),
                new IntelDX58OG(),
                new IntelDx58So(),
                new IntelDX58SO2(),
                new IntelDX79(),
                new IntelDz68(),
                new IntelDz68Bc(),
                new IntelDz75(),
                new IntelDZ75ML(),
                new IntelDz77(),
                new IntelDZ77BH(),
                new IntelDz77Ga(),
                new IntelDZ77RE(),
                new IntelDZ77SL(),
                new IntelDZ87(),
                new IntelNUC5i3R(),
                new IntelNUC5i5R(),
                new IntelNUC5i7R(),
                new IntelDesktopBoard5400XsWinbondBoardProfile(),
                new IntelDesktopBoardCore2WinbondBoardProfile(),
                new IntelDesktopBoardNct67xxBoardProfile(),
                new IntelDesktopBoardSevenSeriesNct67xxBoardProfile(),
                new IntelDesktopBoardSixSeriesNct67xxBoardProfile(),
                new IntelDesktopBoardWinbondBoardProfile(),
                CreateIntelWinbondProfile(),

                new JetwayHa(),
                new JetwayJnf(),
                new JetwayM26(),
                new JetwayPa78(),
                new JetwayWinbondBoardProfile(),
                CreateJetwayWinbondProfile(),

                new JwIteBoardProfile(),
                CreateJwIteProfile(),

                new Lenovo81CgNct67xxBoardProfile(),
                new LenovoLegionNct67xxBoardProfile(),
                new LenovoMahobay(),
                new LenovoThinkStationNct67xxBoardProfile(),

                new Maxsun11400HItx(),
                new Maxsun12450HItx(),
                new Maxsun12900HItx(),
                new MaxsunB550M(),
                new MaxsunB660M(),
                new MaxsunB660MF(),
                new MaxsunB760ItxD4(),
                new MaxsunB760ItxD5(),
                new MaxsunB760M(),
                new MaxsunB760MD4(),
                new MaxsunB760MF(),
                new MaxsunB760MGkd5(),
                new MaxsunB760MI(),
                new MaxsunB760MND5(),
                new MaxsunB760MWifi(),
                new MaxsunB850Aiga(),
                new MaxsunB850Bkb(),
                new MaxsunB850MB(),
                new MaxsunB850MCross(),
                new MaxsunB850MWifi(),
                new MaxsunB860M(),
                new MaxsunChallengerB760M(),
                new MaxsunChallengerB860M(),
                new MaxsunChallengerB860M25G(),
                new MaxsunEsportB860M(),
                new MaxsunH610D(),
                new MaxsunH610King(),
                new MaxsunH610MA(),
                new MaxsunH610MD(),
                new MaxsunH770Y(),
                new MaxsunH810M(),
                new MaxsunRdwB760M(),
                new MaxsunSkLcbB760MD5(),
                new MaxsunTerminatorB760MD5(),
                new MaxsunTerminatorB860M(),
                new MaxsunZ690D4(),
                new MaxsunZ690Itx(),
                new MaxsunZ690Wifi(),
                new MaxsunZ790Itx(),
                new MaxsunZ790MD5(),
                new MaxsunZ790White(),
                new MaxsunZ790Wifi(),
                new MaxsunZ890Arctic(),
                new MaxsunZ890M(),
                new MaxsunZ890MGkd5(),
                new MaxsunZ890Pacific(),

                new Msi990FXA(),
                new MsiA520MAPro(),
                new MsiA520MProCDash(),
                new MsiA520MVectorWifi(),
                new MsiAmd400SeriesNct679xBoardProfile(),
                new MsiAmd600800Nct668xBoardProfile(),
                new MsiB150AGamingPro(),
                new MsiB150GamingM3(),
                new MsiB150IGamingProAc(),
                new MsiB150MBazooka(),
                new MsiB150MMortar(),
                new MsiB150MProVdh(),
                new MsiB150PcMate(),
                new MsiB250GamingM3(),
                new MsiB250IGamingProAc(),
                new MsiB250MBazooka(),
                new MsiB250MMortar(),
                new MsiB250MProVd(),
                new MsiB250MProVdh(),
                new MsiB250PcMate(),
                new MsiB360GamingProCarbon(),
                new MsiB360MProVdhNct679x(),
                new MsiB450AProB450GamingPlusB550GamingGen3Nct679x(),
                new MsiB450MMortar(),
                new MsiB460MProVdh(),
                new MsiB550APro(),
                new MsiB550MPro(),
                new MsiB550MProVdh(),
                new MsiB550MProVdhWifi(),
                new MsiB560IGamingEdgeWifi(),
                new MsiB560MPro(),
                new MsiB560MProVdhWifi(),
                new MsiB560MProWifi(),
                new MsiB650GamingPlusWifi(),
                new MsiB650MGamingPlusWifi(),
                new MsiB650MGamingWifiB650MBomberWifi(),
                new MsiB650MProjectZero(),
                new MsiB660MBomberDdr4(),
                new MsiB760MProjectZero(),
                new MsiB840MGamingPlusWifi6E(),
                new MsiB850GamingPlusWifi(),
                new MsiB850GamingPlusWifi6E(),
                new MsiB850GamingPlusWifiPz(),
                new MsiB850GamingProWifi6E(),
                new MsiB850MGamingPlusWifi6E(),
                new MsiB850MGamingProWifi6E(),
                new MsiB850Mpower(),
                new MsiB860MGamingWifiProB860MX(),
                new MsiCreatorUnifyNct668xBoardProfile(),
                new MsiCreatorX299(),
                new MsiGamingNct67xxBoardProfile(),
                new MsiH170AGamingPro(),
                new MsiH170APcMate(),
                new MsiH170GamingM3(),
                new MsiH170MGamingPro(),
                new MsiH170MProVdh(),
                new MsiH270GamingM3(),
                new MsiH270MBazooka(),
                new MsiH270MMortarArctic(),
                new MsiH270PcMate(),
                new MsiH270TomahawkArctic(),
                new MsiH510MPro(),
                new MsiH610MBomberDdr4(),
                new MsiH610MGIi(),
                new MsiIntel200Series(),
                new MsiIntel300SeriesNct679xBoardProfile(),
                new MsiIntelZ370Nct679xBoardProfile(),
                new MsiIntel400500Nct67xxBoardProfile(),
                new MsiLegacyNct6795D(),
                new MsiMagB460MMortar(),
                new MsiMagB550MBazooka(),
                new MsiMagB550MMortar(),
                new MsiMagB550Tomahawk(),
                new MsiMagB560MMortar(),
                new MsiMagB560TomahawkWifi(),
                new MsiMagB650MMortarWifi(),
                new MsiMagB650TomahawkWifi(),
                new MsiMagB660MBazookaDdr4(),
                new MsiMagB660TomahawkWifi(),
                new MsiMagB660TomahawkWifiDdr4(),
                new MsiMagB760MBazooka(),
                new MsiMagB760MMortar(),
                new MsiMagB760MMortarWifi(),
                new MsiMagB760MMortarWifiIi(),
                new MsiMagB760TomahawkWifi(),
                new MsiMagB850MMortarWifi(),
                new MsiMagB850TomahawkMaxWifiMpgB850EdgeTiWifi(),
                new MsiMagB850TomahawkWifi(),
                new MsiMagB860MMortarWifi(),
                new MsiMagB860TomahawkWifi(),
                new MsiMagH670TomahawkWifiDdr4(),
                new MsiMagX570STomahawkMaxWifi(),
                new MsiMagX670ETomahawkWifi(),
                new MsiMagX870EGamingMaxWifi(),
                new MsiMagX870ETomahawkMaxWifiPz(),
                new MsiMagX870ETomahawkWifi(),
                new MsiMagX870TomahawkWifi(),
                new MsiMagZ490Tomahawk(),
                new MsiMagZ590TomahawkWifi(),
                new MsiMagZ690MB660MMortarWifi(),
                new MsiMagZ690TomahawkWifi(),
                new MsiMagZ690Torpedo(),
                new MsiMagZ790TomahawkMaxWifi(),
                new MsiMagZ890TomahawkWifi(),
                new MsiMegNct668xBoardProfile(),
                new MsiMegX399(),
                new MsiMegX399Creation(),
                new MsiMegX570AceMegX570Unify(),
                new MsiMegX570Godlike(),
                new MsiMegX570SAceMax(),
                new MsiMegX570SUnifyXMax(),
                new MsiMegX670EAce(),
                new MsiMegX670EGodlike(),
                new MsiMegX870EAceMax(),
                new MsiMegX870EGodlike(),
                new MsiMegX870EUnifyXMax(),
                new MsiMegZ390Ace(),
                new MsiMegZ390Godlike(),
                new MsiMegZ490AceUnify(),
                new MsiMegZ490Godlike(),
                new MsiMegZ490IUnify(),
                new MsiMegZ590Ace(),
                new MsiMegZ590AceGoldEdition(),
                new MsiMegZ590Godlike(),
                new MsiMegZ590IUnify(),
                new MsiMegZ690Ace(),
                new MsiMegZ690Godlike(),
                new MsiMegZ690IUnify(),
                new MsiMegZ690Unify(),
                new MsiMegZ790Ace(),
                new MsiMegZ790Godlike(),
                new MsiMegZ890Ace(),
                new MsiMegZ890Godlike(),
                new MsiMegZ890UnifyX(),
                new MsiMpgB560IGamingEdgeWifi(),
                new MsiMpgB650CarbonWifi(),
                new MsiMpgB650EdgeWifi(),
                new MsiMpgB650IEdgeWifi(),
                new MsiMpgB760IEdgeWifi(),
                new MsiMpgB760MEdgeTiWifi(),
                new MsiMpgB850IEdgeTiWifi(),
                new MsiMpgB860IEdgeTiWifi(),
                new MsiMpgMagProIntelNct668xBoardProfile(),
                new MsiMpgX570GamingPlusNct679x(),
                new MsiMpgX570GamingProCarbonWifi(),
                new MsiMpgX570SCarbonMaxWifi(),
                new MsiMpgX570SEdgeMaxWifi(),
                new MsiMpgX670ECarbonWifi(),
                new MsiMpgX870ECarbonWifi(),
                new MsiMpgX870IEdgeTiEvoWifi(),
                new MsiMpgZ390GamingEdgeAcMpgZ390GamingProCarbonNct679x(),
                new MsiMpgZ490GamingCarbonWifi(),
                new MsiMpgZ490GamingEdgeWifi(),
                new MsiMpgZ490GamingPlus(),
                new MsiMpgZ490MGamingEdgeWifi(),
                new MsiMpgZ590GamingCarbonWifi(),
                new MsiMpgZ690CarbonWifi(),
                new MsiMpgZ690EdgeWifi(),
                new MsiMpgZ690EdgeWifiDdr4(),
                new MsiMpgZ690ForceWifi(),
                new MsiMpgZ790Carbon(),
                new MsiMpgZ790CarbonWifi(),
                new MsiMpgZ790EdgeWifiMagZ790TomahawkWifi(),
                new MsiMpgZ790IEdgeWifi(),
                new MsiMpgZ890CarbonWifi(),
                new MsiMpgZ890EdgeTiWifi(),
                new MsiMpgZ890IEdgeTiWifi(),
                new MsiNct6687DBoardProfile(),
                new MsiNct6795DBoardProfile(),
                new MsiPrestigeX570Creation(),
                new MsiProA620AMGEvoWifi(),
                new MsiProA620MEIi(),
                new MsiProB650MAWifi(),
                new MsiProB650MP(),
                new MsiProB650PWifi(),
                new MsiProB650VcWifiIII(),
                new MsiProB660A(),
                new MsiProB660ADdr4(),
                new MsiProB660MACecWifiDdr4(),
                new MsiProB660MADdr4(),
                new MsiProB660MAWifiDdr4(),
                new MsiProB660MEDdr4(),
                new MsiProB660MG(),
                new MsiProB660MSeries(),
                new MsiProB760MAWifi(),
                new MsiProB760MGB760MBomber(),
                new MsiProB760MP(),
                new MsiProB760PIi(),
                new MsiProB760PWifiB760GamingPlusWifi(),
                new MsiProB840MB(),
                new MsiProB840PWifi(),
                new MsiProB840SEvoWifi6E(),
                new MsiProB850MAWifi(),
                new MsiProB850MAWifiPz(),
                new MsiProB850MG(),
                new MsiProB850MPWifi(),
                new MsiProB850PWifi(),
                new MsiProB850PWifiB850GamingPlusWifi(),
                new MsiProB850SEvoWifi(),
                new MsiProB860MAWifiB860MGamingPlusWifi(),
                new MsiProB860MBWifiProB860MB(),
                new MsiProB860MCEx(),
                new MsiProB860PWifiB860GamingPlusWifiProB860VcWifi(),
                new MsiProB860PWifiProB860P(),
                new MsiProH610B660MSeries(),
                new MsiProH610MADdr4(),
                new MsiProH610MBDdr4(),
                new MsiProH610MCEx(),
                new MsiProH610MEProB760ME(),
                new MsiProH610MGDdr4(),
                new MsiProH610MVdhpDdr4(),
                new MsiProH810MCEx(),
                new MsiProX670PWifi(),
                new MsiProX870EPWifi(),
                new MsiProX870PWifi(),
                new MsiProZ690A(),
                new MsiProZ690ADdr4(),
                new MsiProZ690AMagH670TomahawkWifi(),
                new MsiProZ690AWifiDdr4(),
                new MsiProZ690PDdr4(),
                new MsiProZ790AWifi(),
                new MsiProZ790P(),
                new MsiProZ890PWifi(),
                new MsiProZ890SWifi(),
                new MsiProZ890SWifiPz(),
                new MsiTomahawkMortarNct668xBoardProfile(),
                new MsiBigBangXPowerII(),
                new MsiH81MP33(),
                new MsiZ170AXPowerGamingTitaniumEdition(),
                new MsiX99AXPowerGamingTitanium(),
                new MsiB350Tomahawk(),
                new MsiB250MProVh(),
                new MsiX299XPowerGamingAc(),
                new MsiX299GamingProCarbon(),
                new MsiZ370GodlikeGaming(),
                new MsiMagZ390Tomahawk(),
                new MsiH310FPro(),
                new MsiZ370PcPro(),
                new MsiX470GamingM7Ac(),
                new MsiB450MProM2Max(),
                new MsiB450GamingProCarbonAc(),
                new MsiMagZ390MMortar(),
                new MsiB450TomahawkMax(),
                new MsiMegX299Creation(),
                new MsiA320MAProMax(),
                new MsiB460MAPro(),
                new Msi7D55(),
                new Msi7D79(),
                new MsiProH510MBIi(),
                new MsiMagX870ETomahawkMaxWifi(),
                new Msi7E63(),
                new Msi7E67(),
                new Msi7E69(),
                new MsiB850MGamingWifi6E(),
                new MsiProB840MPEvoWifi6EPz(),
                new Msi7E91(),
                new MsiMpgB850MEdgeTiMaxWifi(),
                new Msi7E95(),
                new Msi7E98(),
                new MsiProB850MEEvo(),
                new MsiMagB850MGamingPlusMaxWifi(),
                new MsiX299MGamingProCarbonAc(),
                new MsiX299Pro(),
                new MsiX299Raider(),
                new MsiX370GamingM7Ack(),
                new MsiX370GamingPlus(),
                new MsiX370GamingPro(),
                new MsiX370GamingProCarbon(),
                new MsiX370KraitGaming(),
                new MsiX370MGamingPro(),
                new MsiX370MMortar(),
                new MsiX370Series(),
                new MsiX370SliPlus(),
                new MsiX370Tomahawk(),
                new MsiX370XpowerGamingTitanium(),
                new MsiX399GamingProCarbonAc(),
                new MsiX399Series(),
                new MsiX399SliPlus(),
                new MsiX670EGamingPlusWifi(),
                new MsiX99AGaming7(),
                new MsiX99AGaming9Ack(),
                new MsiX99AGamingProCarbon(),
                new MsiX99AGodlikeGaming(),
                new MsiX99AMpower(),
                new MsiX99ARaider(),
                new MsiX99ASliPlus(),
                new MsiX99ATomahawk(),
                new MsiX99AWorkstation(),
                new MsiX99AXpowerAc(),
                new MsiX99SGaming7(),
                new MsiX99SGaming9Ac(),
                new MsiX99SMpower(),
                new MsiX99SSliPlus(),
                new MsiX99SXpowerAc(),
                new MsiZ170AGamingM3(),
                new MsiZ170AGamingM5(),
                new MsiZ170AGamingM7(),
                new MsiZ170AGamingM9Ack(),
                new MsiZ170AGamingPro(),
                new MsiZ170AGamingProCarbon(),
                new MsiZ170AKraitGaming(),
                new MsiZ170AMpowerGamingTitanium(),
                new MsiZ170APcMate(),
                new MsiZ170APro(),
                new MsiZ170ASliPlus(),
                new MsiZ170ATomahawk(),
                new MsiZ170AXpowerGamingTitanium(),
                new MsiZ170Gaming(),
                new MsiZ170IGamingProAc(),
                new MsiZ270APro(),
                new MsiZ270GamingM3(),
                new MsiZ270GamingM5(),
                new MsiZ270GamingM7(),
                new MsiZ270GamingProCarbon(),
                new MsiZ270GodlikeGaming(),
                new MsiZ270IGamingProCarbonAc(),
                new MsiZ270KraitGaming(),
                new MsiZ270PcMate(),
                new MsiZ270SliPlus(),
                new MsiZ270Tomahawk(),
                new MsiZ270XPowerGamingTitanium(),
                new MsiZ370Godlike(),
                new MsiZ590APro(),
                new MsiZ590APro12VO(),
                new MsiZ590Plus(),
                new MsiZ790ProjectZero(),
                new MsiZ790S01(),
                CreateMsiFintekProfile(),
                CreateMsiIteProfile(),
                new NzxtIntelNct67xxBoardProfile(),
                new NzxtNct668xBoardProfile(),
                new NzxtNct67xxBoardProfile(),

                new RazerBladeNct67xxBoardProfile(),
                new RazerBladeStealthNct67xxBoardProfile(),
                new RazerDesktopNct67xxBoardProfile(),

                new RioworksHdamaIWinbondBoardProfile(),

                new SapphirePureBlackX58(),
                new SapphireA75(),
                new SapphireA88(),
                new SapphirePcAm2(),
                new SapphirePiAm3(),
                new SapphirePure(),
                new SapphireWinbondBoardProfile(),
                CreateSapphireWinbondProfile(),

                new ShuttleIteBoardProfile(),
                CreateShuttleIteProfile(),

                new SupermicroC2Sbx(),
                new SupermicroC7Sim(),
                new SupermicroC7Z87(),
                new SupermicroC7Z97(),
                new SupermicroC9Z390(),
                new SupermicroC9Z490(),
                new SupermicroH8Da3(),
                new SupermicroH8Da8(),
                new SupermicroH8Di3(),
                new SupermicroH8Dm3(),
                new SupermicroH8Dm8(),
                new SupermicroH8Dmu(),
                new SupermicroH8Qm3(),
                new SupermicroH8Qm8(),
                new SupermicroH8Smi(),
                new SupermicroPdsm4(),
                new SupermicroPdsmu(),
                new SupermicroX10Da(),
                new SupermicroX10Sae(),
                new SupermicroX10Sat(),
                new SupermicroX6Da8(),
                new SupermicroX6Dae(),
                new SupermicroX6Dai(),
                new SupermicroX6Dat(),
                new SupermicroX6Dh8(),
                new SupermicroX7Da8(),
                new SupermicroX7Dal(),
                new SupermicroX7Db3(),
                new SupermicroX7Db8(),
                new SupermicroX7Dbe(),
                new SupermicroX7Dbi(),
                new SupermicroX7Dbn(),
                new SupermicroX7Dbp(),
                new SupermicroX7Dbr(),
                new SupermicroX7Dbu(),
                new SupermicroX7Dbx(),
                new SupermicroX7Dca(),
                new SupermicroX7Dcl(),
                new SupermicroX7Dgu(),
                new SupermicroX7Dva(),
                new SupermicroX7Dvl(),
                new SupermicroX7Dw3(),
                new SupermicroX7Dwa(),
                new SupermicroX7Dwe(),
                new SupermicroX7Dwn(),
                new SupermicroX7Dwp(),
                new SupermicroX7Dwu(),
                new SupermicroX7Qc3(),
                new SupermicroX7Sbl(),
                new SupermicroX8Da3(),
                new SupermicroX8Dah(),
                new SupermicroX8Dal(),
                new SupermicroX8Dth(),
                new SupermicroX8Dtl(),
                new SupermicroX8Dtn(),
                new SupermicroX8Dtt(),
                new SupermicroX8Dtu(),
                new SupermicroX8Sax(),
                new SupermicroX8Sii(),
                new SupermicroX8Sil(),
                new SupermicroX8St3(),
                new SupermicroX8Sti(),
                new SupermicroX9Dai(),
                new SupermicroX9Dax(),
                new SupermicroA1B1Nct67xxBoardProfile(),
                new SupermicroX10Nct67xxBoardProfile(),
                new SupermicroX11X12Nct67xxBoardProfile(),
                new SupermicroX8Nct67xxBoardProfile(),
                CreateSupermicroNct67xxProfile(),
                CreateSupermicroWinbondProfile(),

                new TimiRedmiBookNct67xxBoardProfile(),

                new TyanIteBoardProfile(),
                CreateTyanIteProfile(),

                CreateProductOnlyFintekProfile(),
                CreateProductOnlyIteProfile(),
                CreateProductOnlyNationalPc873xxProfile(),
                CreateProductOnlyNct61xxProfile(),
                CreateProductOnlyNct668xProfile(),
                CreateProductOnlyNct67xxProfile(),
                CreateProductOnlySmscLpc47Profile(),
                CreateProductOnlyWinbondProfile(),

                CreateGenericFintekProfile(),
                CreateGenericIteProfile(),
                CreateGenericNationalPc873xxProfile(),
                CreateGenericNct61xxProfile(),
                CreateGenericNct668xProfile(),
                CreateGenericNct67xxProfile(),
                CreateGenericSmscLpc47Profile(),
                CreateGenericViaVt1211Profile(),
                CreateGenericWinbondProfile(),
            };

            return profiles.AsReadOnly();
        }

        /// <summary>
        /// Creates ASRock NCT67xx profile.
        /// </summary>
        /// <returns>A new ASRock NCT67xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsrockNct67xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASRock/NZXT/Maxsun Nuvoton NCT67xx",
                new[] { "ASRock", "NZXT", "Maxsun" },
                Combine(s_asrockModernProducts, s_asrockExactProducts),
                s_nct67xxChips,
                CreateNct67xxMappings(ProfileVendor.ASRock));
        }

        /// <summary>
        /// Creates ASRock legacy NCT61xx profile.
        /// </summary>
        /// <returns>A new ASRock legacy NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsrockLegacyNct67xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASRock legacy Nuvoton NCT67xx",
                new[] { "ASRock" },
                s_asrockLegacyProducts,
                s_nct67xxChips,
                CreateNct67xxMappings(ProfileVendor.ASRock));
        }

        /// <summary>
        /// Creates ASRock NCT61xx profile.
        /// </summary>
        /// <returns>A new ASRock NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsrockNct61xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASRock/NZXT/Maxsun Nuvoton NCT61xx",
                new[] { "ASRock", "NZXT", "Maxsun" },
                Combine(s_asrockModernProducts, s_asrockExactProducts),
                s_nct61xxChips,
                CreateNct61xxMappings(ProfileVendor.ASRock));
        }

        /// <summary>
        /// Creates ASRock NCT668x profile.
        /// </summary>
        /// <returns>A new ASRock NCT668x profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsrockNct668xProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASRock/NZXT/Maxsun Nuvoton NCT668x",
                new[] { "ASRock", "NZXT", "Maxsun" },
                Combine(s_asrockModernProducts, s_asrockExactProducts),
                s_nct668xChips,
                CreateNct668xMappings(ProfileVendor.ASRock));
        }

        /// <summary>
        /// Creates colorful NCT67xx profile.
        /// </summary>
        /// <returns>A new colorful NCT67xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateColorfulNct67xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Colorful Nuvoton NCT67xx",
                new[] { "Colorful" },
                s_colorfulProducts,
                s_nct67xxChips,
                CreateNct67xxMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates colorful NCT668x profile.
        /// </summary>
        /// <returns>A new colorful NCT668x profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateColorfulNct668xProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Colorful/Maxsun Nuvoton NCT668x",
                new[] { "Colorful", "Maxsun" },
                s_colorfulProducts,
                s_nct668xChips,
                CreateNct668xMappings(ProfileVendor.Colorful));
        }

        /// <summary>
        /// Creates ASUS NCT61xx profile.
        /// </summary>
        /// <returns>A new ASUS NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsusNct67xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASUS Nuvoton NCT67xx",
                new[] { "ASUS", "ASUSTeK" },
                Combine(s_asusProducts, s_asusExactProducts),
                s_nct67xxChips,
                CreateNct67xxMappings(ProfileVendor.ASUS));
        }

        /// <summary>
        /// Creates ASUS NCT61xx profile.
        /// </summary>
        /// <returns>A new ASUS NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsusNct61xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASUS Nuvoton NCT61xx",
                new[] { "ASUS", "ASUSTeK" },
                Combine(s_asusProducts, s_asusExactProducts),
                s_nct61xxChips,
                CreateNct61xxMappings(ProfileVendor.ASUS));
        }

        /// <summary>
        /// Creates GIGABYTE NCT61xx profile.
        /// </summary>
        /// <returns>A new GIGABYTE NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGigabyteNct67xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "GIGABYTE Nuvoton NCT67xx",
                new[] { "GIGABYTE" },
                s_gigabyteProducts,
                s_nct67xxChips,
                CreateNct67xxMappings(ProfileVendor.Gigabyte));
        }

        /// <summary>
        /// Creates GIGABYTE NCT61xx profile.
        /// </summary>
        /// <returns>A new GIGABYTE NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGigabyteNct61xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "GIGABYTE Nuvoton NCT61xx",
                new[] { "GIGABYTE" },
                s_gigabyteProducts,
                s_nct61xxChips,
                CreateNct61xxMappings(ProfileVendor.Gigabyte));
        }

        /// <summary>
        /// Creates GIGABYTE NCT668x profile.
        /// </summary>
        /// <returns>A new GIGABYTE NCT668x profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGigabyteNct668xProfile()
        {
            return new PatternSuperIOBoardProfile(
                "GIGABYTE Nuvoton NCT668x",
                new[] { "GIGABYTE" },
                s_gigabyteProducts,
                s_nct668xChips,
                CreateNct668xMappings(ProfileVendor.Gigabyte));
        }

        /// <summary>
        /// Creates MSI NCT61xx profile.
        /// </summary>
        /// <returns>A new MSI NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateMsiNct67xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "MSI Nuvoton NCT67xx",
                new[] { "MSI", "Micro-Star" },
                s_msiProducts,
                s_nct67xxChips,
                CreateNct67xxMappings(ProfileVendor.MSI));
        }

        /// <summary>
        /// Creates MSI NCT61xx profile.
        /// </summary>
        /// <returns>A new MSI NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateMsiNct61xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "MSI Nuvoton NCT61xx",
                new[] { "MSI", "Micro-Star" },
                s_msiProducts,
                s_nct61xxChips,
                CreateNct61xxMappings(ProfileVendor.MSI));
        }

        /// <summary>
        /// Creates MSI NCT668x profile.
        /// </summary>
        /// <returns>A new MSI NCT668x profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateMsiNct668xProfile()
        {
            return new PatternSuperIOBoardProfile(
                "MSI Nuvoton NCT668x",
                new[] { "MSI", "Micro-Star" },
                s_msiProducts,
                s_nct668xChips,
                CreateNct668xMappings(ProfileVendor.MSI));
        }

        /// <summary>
        /// Creates supermicro NCT67xx profile.
        /// </summary>
        /// <returns>A new supermicro NCT67xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateSupermicroNct67xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Supermicro Nuvoton NCT67xx",
                new[] { "Supermicro" },
                s_supermicroProducts,
                s_nct67xxChips,
                CreateNct67xxMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates product only NCT61xx profile.
        /// </summary>
        /// <returns>A new product only NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateProductOnlyNct67xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Product matched Nuvoton NCT67xx",
                Array.Empty<string>(),
                s_productOnlySuperIOProducts,
                s_nct67xxChips,
                CreateNct67xxMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates product only NCT61xx profile.
        /// </summary>
        /// <returns>A new product only NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateProductOnlyNct61xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Product matched Nuvoton NCT61xx",
                Array.Empty<string>(),
                s_productOnlySuperIOProducts,
                s_nct61xxChips,
                CreateNct61xxMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates product only NCT668x profile.
        /// </summary>
        /// <returns>A new product only NCT668x profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateProductOnlyNct668xProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Product matched Nuvoton NCT668x",
                Array.Empty<string>(),
                s_productOnlySuperIOProducts,
                s_nct668xChips,
                CreateNct668xMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates ASRock ITE profile.
        /// </summary>
        /// <returns>A new ASRock ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsrockIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASRock ITE SuperIO",
                new[] { "ASRock" },
                Combine(s_asrockLegacyProducts, s_asrockModernProducts, s_asrockExactProducts),
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.ASRock));
        }

        /// <summary>
        /// Creates ASUS ITE profile.
        /// </summary>
        /// <returns>A new ASUS ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsusIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASUS ITE SuperIO",
                new[] { "ASUS", "ASUSTeK" },
                Combine(s_asusProducts, s_asusExactProducts),
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.ASUS));
        }

        /// <summary>
        /// Creates GIGABYTE ITE profile.
        /// </summary>
        /// <returns>A new GIGABYTE ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGigabyteIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "GIGABYTE ITE SuperIO",
                new[] { "GIGABYTE" },
                s_gigabyteProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Gigabyte));
        }

        /// <summary>
        /// Creates MSI ITE profile.
        /// </summary>
        /// <returns>A new MSI ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateMsiIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "MSI ITE SuperIO",
                new[] { "MSI", "Micro-Star" },
                s_msiProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.MSI));
        }

        /// <summary>
        /// Creates elitegroup ITE profile.
        /// </summary>
        /// <returns>A new elitegroup ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateElitegroupIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Elitegroup ITE SuperIO",
                new[] { "ECS", "ELITEGROUP", "Elitegroup" },
                s_elitegroupProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates foxconn ITE profile.
        /// </summary>
        /// <returns>A new foxconn ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateFoxconnIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Foxconn ITE SuperIO",
                new[] { "Foxconn" },
                s_foxconnProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates biostar ITE profile.
        /// </summary>
        /// <returns>A new biostar ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateBiostarIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Biostar ITE SuperIO",
                new[] { "BIOSTAR", "Biostar" },
                s_biostarProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates shuttle ITE profile.
        /// </summary>
        /// <returns>A new shuttle ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateShuttleIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Shuttle ITE SuperIO",
                new[] { "Shuttle" },
                s_shuttleProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates tyan ITE profile.
        /// </summary>
        /// <returns>A new tyan ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateTyanIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Tyan ITE SuperIO",
                new[] { "TYAN", "Tyan" },
                s_tyanProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates albatron ITE profile.
        /// </summary>
        /// <returns>A new albatron ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAlbatronIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Albatron ITE SuperIO",
                new[] { "Albatron" },
                s_albatronProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates jw ITE profile.
        /// </summary>
        /// <returns>A new jw ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateJwIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "JW Electronics ITE SuperIO",
                new[] { "JW", "JW Electronics" },
                s_jwProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates product only ITE profile.
        /// </summary>
        /// <returns>A new product only ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateProductOnlyIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Product matched ITE SuperIO",
                Array.Empty<string>(),
                s_productOnlySuperIOProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates ASRock Fintek profile.
        /// </summary>
        /// <returns>A new ASRock Fintek profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsrockFintekProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASRock Fintek SuperIO",
                new[] { "ASRock" },
                Combine(s_asrockLegacyProducts, s_asrockModernProducts, s_asrockExactProducts),
                s_fintekHardwareMonitorChips,
                CreateFintekMappings(ProfileVendor.ASRock));
        }

        /// <summary>
        /// Creates ASUS Fintek profile.
        /// </summary>
        /// <returns>A new ASUS Fintek profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsusFintekProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASUS Fintek SuperIO",
                new[] { "ASUS", "ASUSTeK" },
                Combine(s_asusProducts, s_asusExactProducts),
                s_fintekHardwareMonitorChips,
                CreateFintekMappings(ProfileVendor.ASUS));
        }

        /// <summary>
        /// Creates GIGABYTE Fintek profile.
        /// </summary>
        /// <returns>A new GIGABYTE Fintek profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGigabyteFintekProfile()
        {
            return new PatternSuperIOBoardProfile(
                "GIGABYTE Fintek SuperIO",
                new[] { "GIGABYTE" },
                s_gigabyteProducts,
                s_fintekHardwareMonitorChips,
                CreateFintekMappings(ProfileVendor.Gigabyte));
        }

        /// <summary>
        /// Creates MSI Fintek profile.
        /// </summary>
        /// <returns>A new MSI Fintek profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateMsiFintekProfile()
        {
            return new PatternSuperIOBoardProfile(
                "MSI Fintek SuperIO",
                new[] { "MSI", "Micro-Star" },
                s_msiProducts,
                s_fintekHardwareMonitorChips,
                CreateFintekMappings(ProfileVendor.MSI));
        }

        /// <summary>
        /// Creates elitegroup Fintek profile.
        /// </summary>
        /// <returns>A new elitegroup Fintek profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateElitegroupFintekProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Elitegroup Fintek SuperIO",
                new[] { "ECS", "ELITEGROUP", "Elitegroup" },
                s_elitegroupProducts,
                s_fintekHardwareMonitorChips,
                CreateFintekMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates foxconn Fintek profile.
        /// </summary>
        /// <returns>A new foxconn Fintek profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateFoxconnFintekProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Foxconn Fintek SuperIO",
                new[] { "Foxconn" },
                s_foxconnProducts,
                s_fintekHardwareMonitorChips,
                CreateFintekMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates biostar Fintek profile.
        /// </summary>
        /// <returns>A new biostar Fintek profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateBiostarFintekProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Biostar Fintek SuperIO",
                new[] { "BIOSTAR", "Biostar" },
                s_biostarProducts,
                s_fintekHardwareMonitorChips,
                CreateFintekMappings(ProfileVendor.Biostar));
        }

        /// <summary>
        /// Creates product only Fintek profile.
        /// </summary>
        /// <returns>A new product only Fintek profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateProductOnlyFintekProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Product matched Fintek SuperIO",
                Array.Empty<string>(),
                s_productOnlySuperIOProducts,
                s_fintekHardwareMonitorChips,
                CreateFintekMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates evga ITE profile.
        /// </summary>
        /// <returns>A new evga ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateEvgaIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "EVGA ITE SuperIO",
                new[] { "EVGA" },
                s_evgaProducts,
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates evga Winbond profile.
        /// </summary>
        /// <returns>A new evga Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateEvgaWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "EVGA Winbond SuperIO",
                new[] { "EVGA" },
                s_evgaProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates Intel Winbond profile.
        /// </summary>
        /// <returns>A new Intel Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateIntelWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Intel Winbond SuperIO",
                new[] { "Intel" },
                s_intelDesktopBoardProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates dfi Winbond profile.
        /// </summary>
        /// <returns>A new dfi Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateDfiWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "DFI Winbond SuperIO",
                new[] { "DFI" },
                s_dfiProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates abit Winbond profile.
        /// </summary>
        /// <returns>A new abit Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAbitWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ABIT Winbond SuperIO",
                new[] { "ABIT", "Abit" },
                s_abitProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates A open Winbond profile.
        /// </summary>
        /// <returns>A new A open Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAOpenWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "AOpen Winbond SuperIO",
                new[] { "AOpen" },
                s_aOpenProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates jetway Winbond profile.
        /// </summary>
        /// <returns>A new jetway Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateJetwayWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Jetway Winbond SuperIO",
                new[] { "JETWAY", "Jetway" },
                s_jetwayProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates sapphire Winbond profile.
        /// </summary>
        /// <returns>A new sapphire Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateSapphireWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Sapphire Winbond SuperIO",
                new[] { "SAPPHIRE", "Sapphire" },
                s_sapphireProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates ASRock Winbond profile.
        /// </summary>
        /// <returns>A new ASRock Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsrockWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASRock Winbond SuperIO",
                new[] { "ASRock" },
                Combine(s_asrockLegacyProducts, s_asrockModernProducts, s_asrockExactProducts),
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.ASRock));
        }

        /// <summary>
        /// Creates ASUS Winbond profile.
        /// </summary>
        /// <returns>A new ASUS Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateAsusWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "ASUS Winbond SuperIO",
                new[] { "ASUS", "ASUSTeK" },
                Combine(s_asusProducts, s_asusExactProducts),
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.ASUS));
        }

        /// <summary>
        /// Creates GIGABYTE Winbond profile.
        /// </summary>
        /// <returns>A new GIGABYTE Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGigabyteWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "GIGABYTE Winbond SuperIO",
                new[] { "GIGABYTE" },
                s_gigabyteProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates MSI Winbond profile.
        /// </summary>
        /// <returns>A new MSI Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateMsiWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "MSI Winbond SuperIO",
                new[] { "MSI", "Micro-Star" },
                s_msiProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.MSI));
        }

        /// <summary>
        /// Creates supermicro Winbond profile.
        /// </summary>
        /// <returns>A new supermicro Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateSupermicroWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Supermicro Winbond SuperIO",
                new[] { "Supermicro" },
                s_supermicroProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates product only Winbond profile.
        /// </summary>
        /// <returns>A new product only Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateProductOnlyWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Product matched Winbond SuperIO",
                Array.Empty<string>(),
                s_productOnlySuperIOProducts,
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates generic VIA vt 1211 profile.
        /// </summary>
        /// <returns>A new generic VIA vt 1211 profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGenericViaVt1211Profile()
        {
            return new PatternSuperIOBoardProfile(
                "Generic VIA VT1211",
                Array.Empty<string>(),
                Array.Empty<string>(),
                s_viaVt1211HardwareMonitorChips,
                CreateViaVt1211Mappings(ProfileVendor.VIA));
        }

        /// <summary>
        /// Creates generic national PC87x profile.
        /// </summary>
        /// <returns>A new generic national PC87x profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGenericNationalPc873xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Generic National PC873xx",
                Array.Empty<string>(),
                Array.Empty<string>(),
                s_nationalPc873xxHardwareMonitorChips,
                CreateNationalPc873xxMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates product only SMSC LPC47 profile.
        /// </summary>
        /// <returns>A new product only SMSC LPC47 profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateProductOnlySmscLpc47Profile()
        {
            return new PatternSuperIOBoardProfile(
                "Product matched SMSC LPC47 SuperIO",
                Array.Empty<string>(),
                s_productOnlySuperIOProducts,
                s_smscLpc47HardwareMonitorChips,
                CreateSmscLpc47Mappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates product only national PC87x profile.
        /// </summary>
        /// <returns>A new product only national PC87x profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateProductOnlyNationalPc873xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Product matched National PC873xx",
                Array.Empty<string>(),
                s_productOnlySuperIOProducts,
                s_nationalPc873xxHardwareMonitorChips,
                CreateNationalPc873xxMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates generic SMSC LPC47 profile.
        /// </summary>
        /// <returns>A new generic SMSC LPC47 profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGenericSmscLpc47Profile()
        {
            return new PatternSuperIOBoardProfile(
                "Generic SMSC LPC47 SuperIO",
                Array.Empty<string>(),
                Array.Empty<string>(),
                s_smscLpc47HardwareMonitorChips,
                CreateSmscLpc47Mappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates generic NCT61xx profile.
        /// </summary>
        /// <returns>A new generic NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGenericNct67xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Generic Nuvoton NCT67xx",
                Array.Empty<string>(),
                Array.Empty<string>(),
                s_nct67xxChips,
                CreateNct67xxMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates generic NCT61xx profile.
        /// </summary>
        /// <returns>A new generic NCT61xx profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGenericNct61xxProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Generic Nuvoton NCT61xx",
                Array.Empty<string>(),
                Array.Empty<string>(),
                s_nct61xxChips,
                CreateNct61xxMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates generic NCT668x profile.
        /// </summary>
        /// <returns>A new generic NCT668x profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGenericNct668xProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Generic Nuvoton NCT668x",
                Array.Empty<string>(),
                Array.Empty<string>(),
                s_nct668xChips,
                CreateNct668xMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates generic ITE profile.
        /// </summary>
        /// <returns>A new generic ITE profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGenericIteProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Generic ITE SuperIO",
                Array.Empty<string>(),
                Array.Empty<string>(),
                s_iteHardwareMonitorChips,
                CreateIteMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates generic Fintek profile.
        /// </summary>
        /// <returns>A new generic Fintek profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGenericFintekProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Generic Fintek SuperIO",
                Array.Empty<string>(),
                Array.Empty<string>(),
                s_fintekHardwareMonitorChips,
                CreateFintekMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates generic Winbond profile.
        /// </summary>
        /// <returns>A new generic Winbond profile instance.</returns>
        private static PatternSuperIOBoardProfile CreateGenericWinbondProfile()
        {
            return new PatternSuperIOBoardProfile(
                "Generic Winbond SuperIO",
                Array.Empty<string>(),
                Array.Empty<string>(),
                s_winbondHardwareMonitorChips,
                CreateWinbondMappings(ProfileVendor.Generic));
        }

        /// <summary>
        /// Creates VIA vt 1211 mappings.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The newly created VIA vt 1211 mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateViaVt1211Mappings(ProfileVendor vendor)
        {
            return new SuperIOSensorMapping[]
            {
                new SuperIOSensorMapping("VT1211.CPUCORE0", "Vcore"      ),
                new SuperIOSensorMapping("VT1211.3V"      , "+3.3 V"     ),
                new SuperIOSensorMapping("VT1211.5V"      , "+5V"        ),
                new SuperIOSensorMapping("VT1211.12V"     , "+12V"       ),
                new SuperIOSensorMapping("VT1211.TEMP0"   , "CPU"        ),
                new SuperIOSensorMapping("VT1211.TEMP1"   , "Motherboard"),
                new SuperIOSensorMapping("VT1211.TEMP2"   , "Auxiliary"  ),
                new SuperIOSensorMapping("VT1211.FAN0"    , "CPU Fan"    ),
                new SuperIOSensorMapping("VT1211.FAN1"    , "Chassis Fan"),
            };
        }

        /// <summary>
        /// Creates national PC87x mappings.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The newly created national PC87x mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateNationalPc873xxMappings(ProfileVendor vendor)
        {
            return new SuperIOSensorMapping[]
            {
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN1" , "Voltage #1"    ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN2" , "Voltage #2"    ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN3" , "Voltage #3"    ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN4" , "Voltage #4"    ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN5" , "Voltage #5"    ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN6" , "Voltage #6"    ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN7" , "Voltage #7"    ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN8" , "Voltage #8"    ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN9" , "Voltage #9"    ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN10", "Voltage #10"   ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN11", "Voltage #11"   ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN12", "Voltage #12"   ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN13", "Voltage #13"   ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.VIN14", "Voltage #14"   ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.TEMP1", "Temperature #1"),
                new SuperIOSensorMapping("NATIONAL.PC873XX.TEMP2", "Temperature #2"),
                new SuperIOSensorMapping("NATIONAL.PC873XX.TEMP3", "Temperature #3"),
                new SuperIOSensorMapping("NATIONAL.PC873XX.FAN1" , "Fan #1"        ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.FAN2" , "Fan #2"        ),
                new SuperIOSensorMapping("NATIONAL.PC873XX.FAN3" , "Fan #3"        ),
            };
        }

        /// <summary>
        /// Creates SMSC LPC47 mappings.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The newly created SMSC LPC47 mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateSmscLpc47Mappings(ProfileVendor vendor)
        {
            return new SuperIOSensorMapping[]
            {
                new SuperIOSensorMapping("SMSC.LPC47.VCORE", "Vcore"           ),
                new SuperIOSensorMapping("SMSC.LPC47.VCCCP", "Vcccp"           ),
                new SuperIOSensorMapping("SMSC.LPC47.2V5"  , "+2.5V"           ),
                new SuperIOSensorMapping("SMSC.LPC47.3V3"  , "+3.3V"           ),
                new SuperIOSensorMapping("SMSC.LPC47.5V"   , "+5V"             ),
                new SuperIOSensorMapping("SMSC.LPC47.12V"  , "+12V"            ),
                new SuperIOSensorMapping("SMSC.LPC47.N5V"  , "-5V"             ),
                new SuperIOSensorMapping("SMSC.LPC47.N12V" , "-12V"            ),
                new SuperIOSensorMapping("SMSC.LPC47.5VTR" , "+5VTR"           ),
                new SuperIOSensorMapping("SMSC.LPC47.VTR"  , "VTR"             ),
                new SuperIOSensorMapping("SMSC.LPC47.VBAT" , "VBAT"            ),
                new SuperIOSensorMapping("SMSC.LPC47.TEMP0", "Motherboard"     ),
                new SuperIOSensorMapping("SMSC.LPC47.TEMP1", "CPU"             ),
                new SuperIOSensorMapping("SMSC.LPC47.TEMP2", "Auxiliary"       ),
                new SuperIOSensorMapping("SMSC.LPC47.TEMP3", "Auxiliary #2"    ),
                new SuperIOSensorMapping("SMSC.LPC47.FAN1" , "CPU Fan"         ),
                new SuperIOSensorMapping("SMSC.LPC47.FAN2" , "System Fan"      ),
                new SuperIOSensorMapping("SMSC.LPC47.FAN3" , "Auxiliary Fan"   ),
                new SuperIOSensorMapping("SMSC.LPC47.FAN4" , "Auxiliary Fan #2"),
                new SuperIOSensorMapping("SMSC.LPC47.FAN5" , "Auxiliary Fan #3"),
                new SuperIOSensorMapping("SMSC.LPC47.FAN6" , "Auxiliary Fan #4"),
            };
        }

        /// <summary>
        /// Creates NCT67xx mappings.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The newly created NCT67xx mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateNct67xxMappings(ProfileVendor vendor)
        {
            // Generic profiles retain raw VIN labels and unity scaling. Vendor profiles apply the
            // resistor-divider ratios and connector naming used by their board families.
            var fanNames = vendor == ProfileVendor.ASUS
                ? new[] { "Chassis Fan", "CPU Fan", "Auxiliary Fan", "Auxiliary Fan #1", "Auxiliary Fan #2", "Auxiliary Fan #3", "Auxiliary Fan #4", "Fan #8", "Fan #9" }
                : new[] { "System Fan" , "CPU Fan", "Auxiliary Fan", "Auxiliary Fan #1", "Auxiliary Fan #2", "Auxiliary Fan #3", "Auxiliary Fan #4", "Fan #8", "Fan #9" };

            var hasBoardVoltageScaling = vendor != ProfileVendor.Generic;
            var vin1Name = hasBoardVoltageScaling ? "+12V" : "VIN1";
            var vin4Name = hasBoardVoltageScaling ? "+5V" : "VIN4";
            var vin1Multiplier = hasBoardVoltageScaling ? 12.0 : 1.0;
            var vin4Multiplier = hasBoardVoltageScaling ? 22.2 / 8.2 : 1.0;

            return new[]
            {
                new SuperIOSensorMapping("NCT6795D.VIN0"  , "Vcore"       ),
                new SuperIOSensorMapping("NCT6795D.VIN1"  , vin1Name, vin1Multiplier),
                new SuperIOSensorMapping("NCT6795D.VIN2"  , "AVCC"        ),
                new SuperIOSensorMapping("NCT6795D.VIN3"  , "3VCC"        ),
                new SuperIOSensorMapping("NCT6795D.VIN4"  , vin4Name, vin4Multiplier),
                new SuperIOSensorMapping("NCT6795D.VIN5"  , "VIN5"        ),
                new SuperIOSensorMapping("NCT6795D.VIN6"  , "VIN6"        ),
                new SuperIOSensorMapping("NCT6795D.VIN7"  , "3VSB"        ),
                new SuperIOSensorMapping("NCT6795D.VIN8"  , "VBAT"        ),
                new SuperIOSensorMapping("NCT6795D.VIN9"  , "VTT"         ),
                new SuperIOSensorMapping("NCT6795D.VIN10" , "VIN5"        ),
                new SuperIOSensorMapping("NCT6795D.VIN11" , "VIN6"        ),
                new SuperIOSensorMapping("NCT6795D.VIN12" , "VIN2"        ),
                new SuperIOSensorMapping("NCT6795D.VIN13" , "VIN3"        ),
                new SuperIOSensorMapping("NCT6795D.VIN14" , "VIN7"        ),
                new SuperIOSensorMapping("NCT6795D.VIN15" , "VIN9"        ),
                new SuperIOSensorMapping("NCT6795D.VIN16" , "VHIF"        ),
                new SuperIOSensorMapping("NCT6795D.VIN17" , "VIN10"       ),
                new SuperIOSensorMapping("NCT6795D.VIN18" , "VIN11"       ),
                new SuperIOSensorMapping("NCT6795D.VIN19" , "VIN12"       ),
                new SuperIOSensorMapping("NCT6795D.VIN20" , "VIN13"       ),
                new SuperIOSensorMapping("NCT6795D.VIN21" , "VIN14"       ),
                new SuperIOSensorMapping("NCT6795D.V0"    , "V0"          ),
                new SuperIOSensorMapping("NCT6795D.V1"    , "V1"          ),
                new SuperIOSensorMapping("NCT6795D.V2"    , "V2"          ),
                new SuperIOSensorMapping("NCT6795D.TEMP0" , "Motherboard" ),
                new SuperIOSensorMapping("NCT6795D.TEMP1" , "CPU"         ),
                new SuperIOSensorMapping("NCT6795D.TEMP2" , "AUXTIN0"     ),
                new SuperIOSensorMapping("NCT6795D.TEMP3" , "AUXTIN1"     ),
                new SuperIOSensorMapping("NCT6795D.TEMP4" , "AUXTIN2"     ),
                new SuperIOSensorMapping("NCT6795D.TEMP5" , "AUXTIN3"     ),
                new SuperIOSensorMapping("NCT6795D.TEMP6" , isHidden: true),
                new SuperIOSensorMapping("NCT6795D.TEMP7" , isHidden: true),
                new SuperIOSensorMapping("NCT6795D.TEMP11", isHidden: true),
                new SuperIOSensorMapping("NCT6795D.TEMP12", isHidden: true),
                new SuperIOSensorMapping("NCT6795D.TEMP13", isHidden: true),
                new SuperIOSensorMapping("NCT6795D.TEMP14", isHidden: true),
                new SuperIOSensorMapping("NCT6795D.TEMP15", isHidden: true),
                new SuperIOSensorMapping("NCT6795D.TEMP16", isHidden: true),
                new SuperIOSensorMapping("NCT6795D.TEMP17", isHidden: true),
                new SuperIOSensorMapping("NCT6795D.TEMP18", isHidden: true),
                new SuperIOSensorMapping("NCT6795D.FAN1"  , fanNames[0]   ),
                new SuperIOSensorMapping("NCT6795D.FAN2"  , fanNames[1]   ),
                new SuperIOSensorMapping("NCT6795D.FAN3"  , fanNames[2]   ),
                new SuperIOSensorMapping("NCT6795D.FAN4"  , fanNames[3]   ),
                new SuperIOSensorMapping("NCT6795D.FAN5"  , fanNames[4]   ),
                new SuperIOSensorMapping("NCT6795D.FAN6"  , fanNames[5]   ),
                new SuperIOSensorMapping("NCT6795D.FAN7"  , fanNames[6]   ),
                new SuperIOSensorMapping("NCT6795D.FAN8"  , fanNames[7]   ),
                new SuperIOSensorMapping("NCT6795D.FAN9"  , fanNames[8]   ),
                new SuperIOSensorMapping("NCT6795D.FLOW1" , isHidden: true),
            };
        }

        /// <summary>
        /// Creates NCT668x mappings.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The newly created NCT668x mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateNct668xMappings(ProfileVendor vendor)
        {
            string[] fanNames;

            // NCT668x register indices are stable, but motherboard vendors assign different physical headers to them.
            switch (vendor)
            {
                case ProfileVendor.ASRock:
                    {
                        fanNames = new[]
                        {
                            "CPU Fan",
                            "CPU Optional Fan",
                            "Chassis Fan #1",
                            "Chassis Fan #2",
                            "Chassis Fan #3",
                            "Chassis Fan #4",
                            "Chassis Fan #5",
                            "Chassis Fan #6",
                            "AIO Pump Fan",
                            "Water Pump Fan",
                            "Chassis Fan #7"
                        };
                    }
                    break;
                case ProfileVendor.Gigabyte:
                    {
                        fanNames = new[]
                        {
                            "CPU Fan",
                            "System Fan #1",
                            "System Fan #2",
                            "System Fan #3",
                            "System Fan #4",
                            "System Fan #5",
                            "System Fan #6",
                            "System Fan #7",
                            "System Fan #8",
                            "System Fan #9",
                            "System Fan #10"
                        };
                    }
                    break;
                case ProfileVendor.MSI:
                    {
                        fanNames = new[]
                        {
                            "CPU Fan",
                            "Pump Fan",
                            "System Fan #1",
                            "System Fan #2",
                            "System Fan #3",
                            "System Fan #4",
                            "System Fan #5",
                            "System Fan #6",
                            "Pump Fan #2",
                            "EZ-Connect Fan",
                            "System Fan #7"
                        };
                    }
                    break;
                case ProfileVendor.Colorful:
                    {
                        fanNames = new[]
                        {
                            "CPU Fan",
                            "Pump Fan",
                            "System Fan #1",
                            "System Fan #2",
                            "System Fan #3",
                            "System Fan #4",
                            "System Fan #5",
                            "System Fan #6",
                            "System Fan #7",
                            "System Fan #8",
                            "System Fan #9"
                        };
                    }
                    break;
                default:
                    {
                        fanNames = new[]
                        {
                            "Fan #1",
                            "Fan #2",
                            "Fan #3",
                            "Fan #4",
                            "Fan #5",
                            "Fan #6",
                            "Fan #7",
                            "Fan #8",
                            "Fan #9",
                            "Fan #10",
                            "Fan #11"
                        };
                    }
                    break;
            }

            var hasBoardVoltageScaling = vendor != ProfileVendor.Generic;
            var vin0Name = hasBoardVoltageScaling ? "+12V" : "VIN0";
            var vin1Name = hasBoardVoltageScaling ? "+5V" : "VIN1";
            var vin0Multiplier = hasBoardVoltageScaling ? 12.0 : 1.0;
            var vin1Multiplier = hasBoardVoltageScaling ? 5.0 : 1.0;

            return new[]
            {
                new SuperIOSensorMapping("NCT6687D.TEMP1" , "Temperature #1" ),
                new SuperIOSensorMapping("NCT6687D.TEMP2" , "Temperature #2" ),
                new SuperIOSensorMapping("NCT6687D.TEMP3" , "Temperature #3" ),
                new SuperIOSensorMapping("NCT6687D.TEMP4" , "Temperature #4" ),
                new SuperIOSensorMapping("NCT6687D.TEMP5" , "Temperature #5" ),
                new SuperIOSensorMapping("NCT6687D.TEMP6" , "Temperature #6" ),
                new SuperIOSensorMapping("NCT6687D.TEMP7" , "Temperature #7" ),
                new SuperIOSensorMapping("NCT6687D.TEMP8" , "Temperature #8" ),
                new SuperIOSensorMapping("NCT6687D.TEMP9" , "Temperature #9" ),
                new SuperIOSensorMapping("NCT6687D.TEMP10", "Temperature #10"),
                new SuperIOSensorMapping("NCT6687D.TEMP11", "Temperature #11"),
                new SuperIOSensorMapping("NCT6687D.TEMP12", "Temperature #12"),
                new SuperIOSensorMapping("NCT6687D.TEMP13", "Temperature #13"),
                new SuperIOSensorMapping("NCT6687D.TEMP14", "Temperature #14"),
                new SuperIOSensorMapping("NCT6687D.TEMP15", "Temperature #15"),
                new SuperIOSensorMapping("NCT6687D.TEMP16", "Temperature #16"),
                new SuperIOSensorMapping("NCT6687D.VIN0"  , vin0Name, vin0Multiplier),
                new SuperIOSensorMapping("NCT6687D.VIN1"  , vin1Name, vin1Multiplier),
                new SuperIOSensorMapping("NCT6687D.VIN2"  , "Vcore"          ),
                new SuperIOSensorMapping("NCT6687D.VIN3"  , "VIN3"           ),
                new SuperIOSensorMapping("NCT6687D.VIN4"  , "VIN4"           ),
                new SuperIOSensorMapping("NCT6687D.VIN5"  , "VIN5"           ),
                new SuperIOSensorMapping("NCT6687D.VIN6"  , "VIN6"           ),
                new SuperIOSensorMapping("NCT6687D.VIN7"  , "VIN7"           ),
                new SuperIOSensorMapping("NCT6687D.VIN8"  , "VIN8"           ),
                new SuperIOSensorMapping("NCT6687D.VIN9"  , "VIN9"           ),
                new SuperIOSensorMapping("NCT6687D.VIN10" , "VIN10"          ),
                new SuperIOSensorMapping("NCT6687D.VIN11" , "VIN11"          ),
                new SuperIOSensorMapping("NCT6687D.VIN12" , "VIN12"          ),
                new SuperIOSensorMapping("NCT6687D.VIN13" , "VIN13"          ),
                new SuperIOSensorMapping("NCT6687D.VIN14" , "VIN14"          ),
                new SuperIOSensorMapping("NCT6687D.VIN15" , "VIN15"          ),
                new SuperIOSensorMapping("NCT6687D.FAN1"  , fanNames[0]      ),
                new SuperIOSensorMapping("NCT6687D.FAN2"  , fanNames[1]      ),
                new SuperIOSensorMapping("NCT6687D.FAN3"  , fanNames[2]      ),
                new SuperIOSensorMapping("NCT6687D.FAN4"  , fanNames[3]      ),
                new SuperIOSensorMapping("NCT6687D.FAN5"  , fanNames[4]      ),
                new SuperIOSensorMapping("NCT6687D.FAN6"  , fanNames[5]      ),
                new SuperIOSensorMapping("NCT6687D.FAN7"  , fanNames[6]      ),
                new SuperIOSensorMapping("NCT6687D.FAN8"  , fanNames[7]      ),
                new SuperIOSensorMapping("NCT6687D.FAN9"  , fanNames[8]      ),
                new SuperIOSensorMapping("NCT6687D.FAN10" , fanNames[9]      ),
                new SuperIOSensorMapping("NCT6687D.FAN11" , fanNames[10]     ),
            };
        }

        /// <summary>
        /// Creates NCT61xx mappings.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The newly created NCT61xx mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateNct61xxMappings(ProfileVendor vendor)
        {
            var fanNames = vendor == ProfileVendor.ASUS
                ? new[] { "Chassis Fan", "CPU Fan", "Auxiliary Fan", "Auxiliary Fan #1", "Auxiliary Fan #2" }
                : new[] { "System Fan" , "CPU Fan", "Auxiliary Fan", "Auxiliary Fan #1", "Auxiliary Fan #2" };

            var hasBoardVoltageScaling = vendor != ProfileVendor.Generic;
            var vin1Name = hasBoardVoltageScaling ? "+12V" : "VIN1";

            // Known NCT61xx board profiles compensate the external VIN1/VIN2 resistor dividers.
            var vin2Name = hasBoardVoltageScaling ? "+5V" : "VIN2";
            var vin1Multiplier = hasBoardVoltageScaling ? 12.0 : 1.0;
            var vin2Multiplier = hasBoardVoltageScaling ? 22.2 / 8.2 : 1.0;

            return new[]
            {
                // Keep register-derived IDs stable while applying vendor labels and divider multipliers.
                new SuperIOSensorMapping("NCT61XX.VCORE", "Vcore"      ),
                new SuperIOSensorMapping("NCT61XX.VIN0" , "VIN0"       ),
                new SuperIOSensorMapping("NCT61XX.AVSB" , "AVSB"       ),
                new SuperIOSensorMapping("NCT61XX.3VCC" , "3VCC"       ),
                new SuperIOSensorMapping("NCT61XX.VIN1" , vin1Name, vin1Multiplier),
                new SuperIOSensorMapping("NCT61XX.VIN2" , vin2Name, vin2Multiplier),
                new SuperIOSensorMapping("NCT61XX.VHIF" , "VHIF"       ),
                new SuperIOSensorMapping("NCT61XX.3VSB" , "3VSB"       ),
                new SuperIOSensorMapping("NCT61XX.VBAT" , "VBAT"       ),
                new SuperIOSensorMapping("NCT61XX.VTT"  , "VTT"        ),
                new SuperIOSensorMapping("NCT61XX.V10"  , "V10"        ),
                new SuperIOSensorMapping("NCT61XX.TEMP0", "Motherboard"),
                new SuperIOSensorMapping("NCT61XX.TEMP1", "CPU"        ),
                new SuperIOSensorMapping("NCT61XX.TEMP2", "Auxiliary"  ),
                new SuperIOSensorMapping("NCT61XX.TEMP3", "CPU PECI"   ),
                new SuperIOSensorMapping("NCT61XX.TEMP4", "Temp #4"    ),
                new SuperIOSensorMapping("NCT61XX.TEMP5", "Temp #5"    ),
                new SuperIOSensorMapping("NCT61XX.FAN1" , fanNames[0]  ),
                new SuperIOSensorMapping("NCT61XX.FAN2" , fanNames[1]  ),
                new SuperIOSensorMapping("NCT61XX.FAN3" , fanNames[2]  ),
                new SuperIOSensorMapping("NCT61XX.FAN4" , fanNames[3]  ),
                new SuperIOSensorMapping("NCT61XX.FAN5" , fanNames[4]  ),
            };
        }

        /// <summary>
        /// Creates ITE mappings.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The newly created ITE mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateIteMappings(ProfileVendor vendor)
        {
            if (vendor == ProfileVendor.Gigabyte)
            {
                return CreateGigabyteIteMappings();
            }

            var fanNames = vendor == ProfileVendor.ASUS
                ? new[] { "CPU Fan", "Chassis Fan #1", "Chassis Fan #2", "Chassis Fan #3", "Chassis Fan #4", "Chassis Fan #5" }
                : new[] { "CPU Fan", "System Fan #1" , "System Fan #2" , "System Fan #3" , "System Fan #4" , "System Fan #5"  };

            return CreateIteSensorMappings
            (
                new SuperIOSensorMapping("ITE.VIN0" , "Vcore"      ),
                new SuperIOSensorMapping("ITE.VIN1" , "Vccp2"      ),
                new SuperIOSensorMapping("ITE.VIN2" , "+3.3V"      ),
                new SuperIOSensorMapping("ITE.VIN7" , "3VSB"       ),
                new SuperIOSensorMapping("ITE.VIN8" , "VBAT"       ),
                new SuperIOSensorMapping("ITE.TEMP1", "CPU"        ),
                new SuperIOSensorMapping("ITE.TEMP2", "Motherboard"),
                new SuperIOSensorMapping("ITE.TEMP3", "Auxiliary"  ),
                new SuperIOSensorMapping("ITE.FAN1" , fanNames[0]),
                new SuperIOSensorMapping("ITE.FAN2" , fanNames[1]),
                new SuperIOSensorMapping("ITE.FAN3" , fanNames[2]),
                new SuperIOSensorMapping("ITE.FAN4" , fanNames[3]),
                new SuperIOSensorMapping("ITE.FAN5" , fanNames[4]),
                new SuperIOSensorMapping("ITE.FAN6" , fanNames[5])
            );
        }

        /// <summary>
        /// Creates GIGABYTE ITE mappings.
        /// </summary>
        /// <returns>The newly created GIGABYTE ITE mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateGigabyteIteMappings()
        {
            return CreateIteSensorMappings
            (
                new SuperIOSensorMapping("ITE.VIN0" , "Vcore"         ),
                new SuperIOSensorMapping("ITE.VIN1" , "+3.3V"         , 1.65),
                new SuperIOSensorMapping("ITE.VIN2" , "+12V"          , 6.00),
                new SuperIOSensorMapping("ITE.VIN3" , "+5V"           , 2.50),
                new SuperIOSensorMapping("ITE.VIN4" , isHidden: true  ),
                new SuperIOSensorMapping("ITE.VIN5" , isHidden: true  ),
                new SuperIOSensorMapping("ITE.VIN6" , "DIMM"),
                new SuperIOSensorMapping("ITE.VIN7" , "5VSB"          , 2.00),
                new SuperIOSensorMapping("ITE.VIN8" , "VBAT"          , 2.00),
                new SuperIOSensorMapping("ITE.VIN9" , isHidden: true  ),
                new SuperIOSensorMapping("ITE.VIN10", isHidden: true  ),
                new SuperIOSensorMapping("ITE.VIN11", isHidden: true  ),
                new SuperIOSensorMapping("ITE.VIN12", isHidden: true  ),
                new SuperIOSensorMapping("ITE.TEMP1", "Temperature #1"),
                new SuperIOSensorMapping("ITE.TEMP2", "Temperature #2"),
                new SuperIOSensorMapping("ITE.TEMP3", "Temperature #3"),
                new SuperIOSensorMapping("ITE.TEMP4", "Temperature #4"),
                new SuperIOSensorMapping("ITE.TEMP5", "Temperature #5"),
                new SuperIOSensorMapping("ITE.TEMP6", "Temperature #6"),
                new SuperIOSensorMapping("ITE.FAN1" , "Fan #1"        ),
                new SuperIOSensorMapping("ITE.FAN2" , "Fan #2"        ),
                new SuperIOSensorMapping("ITE.FAN3" , "Fan #3"        ),
                new SuperIOSensorMapping("ITE.FAN4" , "Fan #4"        ),
                new SuperIOSensorMapping("ITE.FAN5" , "Fan #5"        ),
                new SuperIOSensorMapping("ITE.FAN6" , "Fan #6"        )
            );
        }

        /// <summary>
        /// Creates ITE sensor mappings.
        /// </summary>
        /// <param name="mappings">The mappings used by the operation.</param>
        /// <returns>The newly created ITE sensor mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateIteSensorMappings(params SuperIOSensorMapping[] mappings)
        {
            return mappings;
        }

        /// <summary>
        /// Creates Fintek mappings.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The newly created Fintek mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateFintekMappings(ProfileVendor vendor)
        {
            string[] names;

            // Fintek voltage indices are fixed, but divider assignments and labels follow the motherboard vendor's wiring.
            switch (vendor)
            {
                case ProfileVendor.ASUS:
                    {
                        names = new[] { "Vcore", "+3.3V", "+5V", "+12V", "VIN4", "VIN5", "VIN6", "VIN7" };
                    }
                    break;
                case ProfileVendor.ASRock:
                case ProfileVendor.MSI:
                    {
                        names = new[] { "Vcore", "+12V", "+5V", "+3.3V", "VIN4", "VIN5", "VIN6", "VIN7" };
                    }
                    break;
                case ProfileVendor.Gigabyte:
                    {
                        names = new[] { "Vcore", "+12V", "AVCC", "+3.3V", "+5V", "VIN5", "VIN6", "VIN7" };
                    }
                    break;
                case ProfileVendor.Biostar:
                    {
                        names = new[] { "Vcore", "+12V", "+5V", "+3.3V", "CPU VCCIO", "DRAM", "VIN6", "VIN7" };
                    }
                    break;
                default:
                    {
                        names = new[] { "VIN0", "VIN1", "VIN2", "VIN3", "VIN4", "VIN5", "VIN6", "VIN7" };
                    }
                    break;
            }

            var mappings = new List<SuperIOSensorMapping>();

            for (int i = 0; i < FintekMappingVoltageCount; ++i)
            {
                var name = i < names.Length ? names[i] : $"VIN{i}";

                mappings.Add(new SuperIOSensorMapping($"FINTEK.VIN{i}", name, GetFintekVoltageMultiplier(name)));
            }

            var temperatureNames = vendor == ProfileVendor.Generic
                ? new[] { "Temperature #1", "Temperature #2", "Temperature #3" }
                : new[] { "CPU"           , "Motherboard"   , "Auxiliary"      };

            for (int i = 1; i <= FintekMappingTemperatureCount; ++i)
            {
                mappings.Add(new SuperIOSensorMapping($"FINTEK.TEMP{i}", temperatureNames[i - 1]));
            }

            var fanNames = vendor == ProfileVendor.ASUS
                ? new[] { "CPU Fan", "Chassis Fan #1", "Chassis Fan #2", "Chassis Fan #3" }
                : new[] { "CPU Fan", "System Fan #1" , "System Fan #2" , "System Fan #3"  };

            for (int i = 0; i < FintekMappingFanCount; ++i)
            {
                mappings.Add(new SuperIOSensorMapping($"FINTEK.FAN{i + 1}", fanNames[i]));
            }

            return mappings.ToArray();
        }

        /// <summary>
        /// Retrieves Fintek voltage multiplier.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The requested Fintek voltage multiplier.</returns>
        private static double GetFintekVoltageMultiplier(string name)
        {
            switch (name)
            {
                case "+12V":
                    return TwelveVoltMultiplier;
                case "+5V":
                    return FiveVoltMultiplier;
                default:
                    return 1.0;
            }
        }

        /// <summary>
        /// Creates Winbond mappings.
        /// </summary>
        /// <param name="vendor">The detected hardware vendor.</param>
        /// <returns>The newly created Winbond mappings entries.</returns>
        private static SuperIOSensorMapping[] CreateWinbondMappings(ProfileVendor vendor)
        {
            string[] voltageNames;

            // Board vendors wire the same Winbond VIN indices in different conventional orders.
            switch (vendor)
            {
                case ProfileVendor.ASUS:
                    {
                        voltageNames = new[] { "Vcore", "+3.3V", "+5V", "+12V", "VIN4", "VIN5", "VIN6", "VIN7", "VIN8" };
                    }
                    break;
                case ProfileVendor.ASRock:
                case ProfileVendor.MSI:
                    {
                        voltageNames = new[] { "Vcore", "+12V", "+5V", "+3.3V", "VIN4", "VIN5", "VIN6", "VIN7", "VIN8" };
                    }
                    break;
                default:
                    {
                        voltageNames = new[] { "VIN0", "VIN1", "VIN2", "VIN3", "VIN4", "VIN5", "VIN6", "VIN7", "VIN8" };
                    }
                    break;
            }

            var fanNames = vendor == ProfileVendor.ASUS
                ? new[] { "CPU Fan", "Chassis Fan #1", "Chassis Fan #2", "Chassis Fan #3", "Chassis Fan #4" }
                : new[] { "CPU Fan", "System Fan #1" , "System Fan #2" , "System Fan #3" , "System Fan #4"  };

            // Stable register-derived IDs remain unchanged; only their user-facing labels vary by vendor.
            return new[]
            {
                new SuperIOSensorMapping("WINBOND.VIN0" , voltageNames[0] ),
                new SuperIOSensorMapping("WINBOND.VIN1" , voltageNames[1] ),
                new SuperIOSensorMapping("WINBOND.VIN2" , voltageNames[2] ),
                new SuperIOSensorMapping("WINBOND.VIN3" , voltageNames[3] ),
                new SuperIOSensorMapping("WINBOND.VIN4" , voltageNames[4] ),
                new SuperIOSensorMapping("WINBOND.VIN5" , voltageNames[5] ),
                new SuperIOSensorMapping("WINBOND.VIN6" , voltageNames[6] ),
                new SuperIOSensorMapping("WINBOND.VIN7" , voltageNames[7] ),
                new SuperIOSensorMapping("WINBOND.VIN8" , voltageNames[8] ),
                new SuperIOSensorMapping("WINBOND.TEMP1", "Temperature #1"),
                new SuperIOSensorMapping("WINBOND.TEMP2", "Temperature #2"),
                new SuperIOSensorMapping("WINBOND.TEMP3", "Temperature #3"),
                new SuperIOSensorMapping("WINBOND.FAN1" , fanNames[0]     ),
                new SuperIOSensorMapping("WINBOND.FAN2" , fanNames[1]     ),
                new SuperIOSensorMapping("WINBOND.FAN3" , fanNames[2]     ),
                new SuperIOSensorMapping("WINBOND.FAN4" , fanNames[3]     ),
                new SuperIOSensorMapping("WINBOND.FAN5" , fanNames[4]     ),
            };
        }

        /// <summary>
        /// Processes combine for the super I/O board profile database component.
        /// </summary>
        /// <param name="values">The values used by the operation.</param>
        /// <returns>The combine entries.</returns>
        private static string[] Combine(params string[][] values)
        {
            var result = new List<string>();

            foreach (var array in values)
            {
                foreach (var value in array)
                {
                    if (!result.Any(x => StringComparer.OrdinalIgnoreCase.Equals(x, value)))
                    {
                        result.Add(value);
                    }
                }
            }

            return result.ToArray();
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Defers creation of the immutable default profile graph until it is first requested.
        /// </summary>
        static class DefaultProfilesHolder
        {
            internal static readonly IReadOnlyList<ISuperIOBoardProfile> Profiles = CreateDefaultProfilesCore();
        }

        /// <summary>
        /// Defines the supported profile vendor values.
        /// </summary>
        enum ProfileVendor
        {
            /// <summary>
            /// Identifies the generic profile vendor option.
            /// </summary>
            Generic,

            /// <summary>
            /// Identifies the AS rock profile vendor option.
            /// </summary>
            ASRock,

            /// <summary>
            /// Identifies the ASUS profile vendor option.
            /// </summary>
            ASUS,

            /// <summary>
            /// Identifies the GIGABYTE profile vendor option.
            /// </summary>
            Gigabyte,

            /// <summary>
            /// Identifies the MSI profile vendor option.
            /// </summary>
            MSI,

            /// <summary>
            /// Identifies the biostar profile vendor option.
            /// </summary>
            Biostar,

            /// <summary>
            /// Identifies the colorful profile vendor option.
            /// </summary>
            Colorful,

            /// <summary>
            /// Identifies the VIA profile vendor option.
            /// </summary>
            VIA,
        }

        #endregion
    }
}
