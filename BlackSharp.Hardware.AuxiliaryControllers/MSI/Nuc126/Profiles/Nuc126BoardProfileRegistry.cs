// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Units;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Monitoring;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles
{
    /// <summary>
    /// Provides the nuc 126 board profile registry implementation used by the hardware monitoring system.
    /// </summary>
    public static class Nuc126BoardProfileRegistry
    {
        #region Fields

        /// <summary>
        /// Defines the fixed MSI vendor ID value used by this component.
        /// </summary>
        private const int MsiVendorID     = 0x1462;

        /// <summary>
        /// Defines the fixed shared vendor ID value used by this component.
        /// </summary>
        private const int SharedVendorID  = 0x0DB0;

        /// <summary>
        /// Defines the fixed shared product ID value used by this component.
        /// </summary>
        private const int SharedProductID = 0x0076;

        private const string SensorLayout001 = "SensorLayout-001";
        private const string SensorLayout002 = "SensorLayout-002";
        private const string SensorLayout003 = "SensorLayout-003";
        private const string SensorLayout004 = "SensorLayout-004";
        private const string SensorLayout005 = "SensorLayout-005";
        private const string SensorLayout006 = "SensorLayout-006";
        private const string SensorLayout007 = "SensorLayout-007";
        private const string SensorLayout008 = "SensorLayout-008";
        private const string SensorLayout009 = "SensorLayout-009";
        private const string SensorLayout010 = "SensorLayout-010";
        private const string SensorLayout011 = "SensorLayout-011";
        private const string SensorLayout012 = "SensorLayout-012";
        private const string SensorLayout013 = "SensorLayout-013";
        private const string SensorLayout014 = "SensorLayout-014";
        private const string SensorLayout015 = "SensorLayout-015";
        private const string SensorLayout016 = "SensorLayout-016";
        private const string SensorLayout017 = "SensorLayout-017";
        private const string SensorLayout018 = "SensorLayout-018";
        private const string SensorLayout019 = "SensorLayout-019";
        private const string SensorLayout020 = "SensorLayout-020";
        private const string SensorLayout021 = "SensorLayout-021";
        private const string SensorLayout022 = "SensorLayout-022";
        private const string SensorLayout023 = "SensorLayout-023";
        private const string SensorLayout024 = "SensorLayout-024";
        private const string SensorLayout025 = "SensorLayout-025";
        private const string SensorLayout026 = "SensorLayout-026";
        private const string SensorLayout027 = "SensorLayout-027";
        private const string SensorLayout028 = "SensorLayout-028";
        private const string SensorLayout029 = "SensorLayout-029";
        private const string SensorLayout030 = "SensorLayout-030";
        private const string SensorLayout031 = "SensorLayout-031";
        private const string SensorLayout032 = "SensorLayout-032";
        private const string SensorLayout033 = "SensorLayout-033";
        private const string SensorLayout034 = "SensorLayout-034";
        private const string SensorLayout035 = "SensorLayout-035";
        private const string SensorLayout036 = "SensorLayout-036";
        private const string SensorLayout037 = "SensorLayout-037";
        private const string SensorLayout038 = "SensorLayout-038";
        private const string SensorLayout039 = "SensorLayout-039";
        private const string SensorLayout040 = "SensorLayout-040";
        private const string SensorLayout041 = "SensorLayout-041";
        private const string SensorLayout042 = "SensorLayout-042";
        private const string SensorLayout043 = "SensorLayout-043";
        private const string SensorLayout044 = "SensorLayout-044";
        private const string SensorLayout045 = "SensorLayout-045";
        private const string SensorLayout046 = "SensorLayout-046";
        private const string SensorLayout047 = "SensorLayout-047";
        private const string SensorLayout048 = "SensorLayout-048";
        private const string SensorLayout049 = "SensorLayout-049";
        private const string SensorLayout050 = "SensorLayout-050";
        private const string SensorLayout051 = "SensorLayout-051";

        /// <summary>
        /// Stores the known sensor definitions entries used by this component.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, IReadOnlyList<Nuc126SensorDefinition>> s_sensorDefinitions      = CreateSensorDefinitions();

        /// <summary>
        /// Stores the known profiles entries used by this component.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, Nuc126BoardProfile>                    s_profiles               = CreateProfiles();

        /// <summary>
        /// Stores the known product profile matches entries used by this component.
        /// </summary>
        private static readonly Nuc126ProductProfileMatch[] s_productProfileMatches = new Nuc126ProductProfileMatch[]
        {
            new("A620"                   , SensorLayout046),
            new("B360"                   , SensorLayout003),
            new("B460"                   , SensorLayout009),
            new("B560"                   , SensorLayout012),
            new("B650"                   , SensorLayout045),
            new("B760"                   , SensorLayout016),
            new("B840"                   , SensorLayout051),
            new("B850"                   , SensorLayout051),
            new("B860"                   , SensorLayout020),
            new("H310"                   , SensorLayout003),
            new("H370"                   , SensorLayout003),
            new("H510"                   , SensorLayout012),
            new("H810"                   , SensorLayout022),
            new("MEG X399"               , SensorLayout024),
            new("MPG Z790 CARBON MAX"    , SensorLayout016),
            new("MPG Z790 CARBON WIFI II", SensorLayout016),
            new("X570"                   , SensorLayout028),
            new("X670"                   , SensorLayout042),
            new("X870"                   , SensorLayout051),
            new("X870E"                  , SensorLayout049),
            new("Z390"                   , SensorLayout003),
            new("Z490"                   , SensorLayout009),
            new("Z590"                   , SensorLayout012),
            new("Z790"                   , SensorLayout016),
            new("Z890"                   , SensorLayout020),
        };

        /// <summary>
        /// Stores the known required product names entries used by this component.
        /// </summary>
        private static readonly IReadOnlyDictionary<string, string> s_requiredProductNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "MS-7D85", "MAX" },
            { "MS-7D86", "MAX" },
            { "MS-7D89", "MAX" },
            { "MS-7E06", "GAMING PLUS" },
            { "MS-7E07", "MAX" },
        };

        /// <summary>
        /// Stores the known direct device IDs entries used by this component.
        /// </summary>
        private static readonly HashSet<int> s_directDeviceIDs = new()
        {
            CreateDeviceID(MsiVendorID, 0x7B10),
            CreateDeviceID(MsiVendorID, 0x7B12),
            CreateDeviceID(MsiVendorID, 0x7B16),
            CreateDeviceID(MsiVendorID, 0x7B17),
            CreateDeviceID(MsiVendorID, 0x1720),
            CreateDeviceID(MsiVendorID, 0x7B92),
            CreateDeviceID(MsiVendorID, 0x7B93),
            CreateDeviceID(MsiVendorID, 0x7C34),
            CreateDeviceID(MsiVendorID, 0x7C35),
            CreateDeviceID(MsiVendorID, 0x7C36),
            CreateDeviceID(MsiVendorID, 0x7B94),
            CreateDeviceID(MsiVendorID, 0x7B96),
            CreateDeviceID(MsiVendorID, 0x7C59),
            CreateDeviceID(MsiVendorID, 0x7C60),
            CreateDeviceID(MsiVendorID, 0x7C71),
            CreateDeviceID(MsiVendorID, 0x7C73),
            CreateDeviceID(MsiVendorID, 0x7C75),
            CreateDeviceID(MsiVendorID, 0x7C76),
            CreateDeviceID(MsiVendorID, 0x7C79),
            CreateDeviceID(MsiVendorID, 0x7C80),
            CreateDeviceID(MsiVendorID, 0x7C56),
            CreateDeviceID(MsiVendorID, 0x7C90),
            CreateDeviceID(MsiVendorID, 0x7C91),
            CreateDeviceID(MsiVendorID, 0x7C92),
            CreateDeviceID(MsiVendorID, 0x7C94),
            CreateDeviceID(MsiVendorID, 0x7C95),
            CreateDeviceID(MsiVendorID, 0x7D04),
            CreateDeviceID(MsiVendorID, 0x7D38),
            CreateDeviceID(MsiVendorID, 0x7D05),
            CreateDeviceID(MsiVendorID, 0x7D06),
            CreateDeviceID(MsiVendorID, 0x7D07),
            CreateDeviceID(MsiVendorID, 0x7D08),
            CreateDeviceID(MsiVendorID, 0x7D09),
            CreateDeviceID(MsiVendorID, 0x7D10),
            CreateDeviceID(MsiVendorID, 0x7D11),
            CreateDeviceID(MsiVendorID, 0x7D13),
            CreateDeviceID(MsiVendorID, 0x7D15),
            CreateDeviceID(MsiVendorID, 0x7D17),
            CreateDeviceID(MsiVendorID, 0x7D18),
            CreateDeviceID(MsiVendorID, 0x7D19),
            CreateDeviceID(MsiVendorID, 0x7D20),
            CreateDeviceID(MsiVendorID, 0x7D21),
            CreateDeviceID(MsiVendorID, 0x7D22),
            CreateDeviceID(MsiVendorID, 0x7D50),
            CreateDeviceID(MsiVendorID, 0x7D51),
            CreateDeviceID(MsiVendorID, 0x7D52),
            CreateDeviceID(MsiVendorID, 0x7D53),
            CreateDeviceID(MsiVendorID, 0x7D54),
            CreateDeviceID(MsiVendorID, 0x7D55),
            CreateDeviceID(MsiVendorID, 0x7D67),
            CreateDeviceID(MsiVendorID, 0x7D68),
            CreateDeviceID(MsiVendorID, 0x7D69),
            CreateDeviceID(MsiVendorID, 0x7D70),
            CreateDeviceID(MsiVendorID, 0x7D73),
            CreateDeviceID(MsiVendorID, 0x7D74),
            CreateDeviceID(MsiVendorID, 0x7D75),
            CreateDeviceID(MsiVendorID, 0x7D76),
            CreateDeviceID(MsiVendorID, 0x7D77),
            CreateDeviceID(MsiVendorID, 0x7D78),
            CreateDeviceID(MsiVendorID, 0x7D79),
            CreateDeviceID(MsiVendorID, 0x7D85),
            CreateDeviceID(MsiVendorID, 0x7D86),
            CreateDeviceID(MsiVendorID, 0x7D89),
            CreateDeviceID(MsiVendorID, 0x7E06),
            CreateDeviceID(MsiVendorID, 0x7E07),
            CreateDeviceID(MsiVendorID, 0x7E09),
            CreateDeviceID(MsiVendorID, 0x7E10),
            CreateDeviceID(MsiVendorID, 0x7E23),
            CreateDeviceID(MsiVendorID, 0x7E25),
        };

        /// <summary>
        /// Stores the known shared device board codes entries used by this component.
        /// </summary>
        private static readonly HashSet<string> s_sharedDeviceBoardCodes = new(StringComparer.OrdinalIgnoreCase)
        {
            "MS-7E23",
            "MS-7E25",
            "MS-7E29",
            "MS-7E17",
            "MS-7E19",
            "MS-7E20",
            "MS-7E21",
            "MS-7E22",
            "MS-7E32",
            "MS-7E33",
            "MS-7E34",
            "MS-7E39",
            "MS-7E40",
            "MS-7E41",
            "MS-7E42",
            "MS-7E43",
            "MS-7E63",
            "MS-7E67",
            "MS-7E69",
            "MS-7E47",
            "MS-7E48",
            "MS-7E73",
            "MS-7E49",
            "MS-7E50",
            "MS-7E51",
            "MS-7E53",
            "MS-7E56",
            "MS-7E57",
            "MS-7E59",
            "MS-7E61",
            "MS-7E62",
            "MS-7E66",
            "MS-7E70",
            "MS-7E71",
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
            "MS-7F02",
            "MS-7F04",
        };

        #endregion

        #region Properties

        /// <summary>
        /// Gets the supported board codes associated with this instance.
        /// </summary>
        public static IReadOnlyCollection<string> SupportedBoardCodes => s_profiles.Keys.ToArray();

        #endregion

        #region Public

        /// <summary>
        /// Determines whether supported device.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="productID">The product identifier.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        public static bool IsSupportedDevice(int vendorID, int productID)
        {
            return s_directDeviceIDs.Contains(CreateDeviceID(vendorID, productID))
                || vendorID == SharedVendorID && productID == SharedProductID;
        }

        /// <summary>
        /// Attempts to get effective product ID.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="productID">The product identifier.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="effectiveProductID">When this method returns, contains the effective product ID result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryGetEffectiveProductID(
            int vendorID,
            int productID,
            Nuc126BoardProfile profile,
            out ushort effectiveProductID)
        {
            effectiveProductID = 0;

            // Some boards expose one shared USB ID. For those, the SMBIOS board profile supplies the
            // protocol product ID; all other devices retain their physical product ID.
            if (profile == null)
            {
                return false;
            }

            if (vendorID == SharedVendorID && productID == SharedProductID)
            {
                if (!s_sharedDeviceBoardCodes.Contains(profile.BoardCode))
                {
                    return false;
                }

                effectiveProductID = profile.ProductID;

                return true;
            }

            if (!s_directDeviceIDs.Contains(CreateDeviceID(vendorID, productID)))
            {
                return false;
            }

            effectiveProductID = productID == 0x1720 ? (ushort)0x7B17 : (ushort)productID;

            return true;
        }

        /// <summary>
        /// Attempts to resolve.
        /// </summary>
        /// <param name="manufacturer">The manufacturer used by the operation.</param>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="profile">When this method returns, contains the profile result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryResolve(string manufacturer, string productName, out Nuc126BoardProfile profile)
        {
            return TryResolveProductName(productName, out profile);
        }

        /// <summary>
        /// Attempts to resolve.
        /// </summary>
        /// <param name="boardCode">The board code used by the operation.</param>
        /// <param name="profile">When this method returns, contains the profile result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        public static bool TryResolve(string boardCode, out Nuc126BoardProfile profile)
        {
            return s_profiles.TryGetValue(boardCode ?? string.Empty, out profile);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates device ID.
        /// </summary>
        /// <param name="vendorID">The vendor identifier.</param>
        /// <param name="productID">The product identifier.</param>
        /// <returns>A new device ID instance.</returns>
        private static int CreateDeviceID(int vendorID, int productID)
        {
            return vendorID << 16 | (productID & 0xFFFF);
        }

        /// <summary>
        /// Creates profiles.
        /// </summary>
        /// <returns>The newly created profiles entries.</returns>
        private static IReadOnlyDictionary<string, Nuc126BoardProfile> CreateProfiles()
        {
            var result = new Dictionary<string, Nuc126BoardProfile>(StringComparer.OrdinalIgnoreCase);

            // Each entry binds the SMBIOS board code to the USB product ID and an internal,
            // reusable sensor layout. Several boards deliberately share one layout.
            AddProfile(result, "MS-7B10", 0x7B10, SensorLayout005);
            AddProfile(result, "MS-7B12", 0x7B12, SensorLayout007);
            AddProfile(result, "MS-7B16", 0x7B16, SensorLayout004);
            AddProfile(result, "MS-7B17", 0x7B17, SensorLayout006);
            AddProfile(result, "MS-7B92", 0x7B92, SensorLayout024);
            AddProfile(result, "MS-7B93", 0x7B93, SensorLayout029);
            AddProfile(result, "MS-7C34", 0x7C34, SensorLayout025);
            AddProfile(result, "MS-7C35", 0x7C35, SensorLayout026);
            AddProfile(result, "MS-7C36", 0x7C36, SensorLayout027);
            AddProfile(result, "MS-7B94", 0x7B94, SensorLayout001);
            AddProfile(result, "MS-7B96", 0x7B96, SensorLayout002);
            AddProfile(result, "MS-7C59", 0x7C59, SensorLayout031);
            AddProfile(result, "MS-7C60", 0x7C60, SensorLayout032);
            AddProfile(result, "MS-7C71", 0x7C71, SensorLayout008);
            AddProfile(result, "MS-7C73", 0x7C73, SensorLayout009);
            AddProfile(result, "MS-7C75", 0x7C75, SensorLayout009);
            AddProfile(result, "MS-7C76", 0x7C76, SensorLayout009);
            AddProfile(result, "MS-7C79", 0x7C79, SensorLayout009);
            AddProfile(result, "MS-7C80", 0x7C80, SensorLayout009);
            AddProfile(result, "MS-7C56", 0x7C56, SensorLayout035);
            AddProfile(result, "MS-7C90", 0x7C90, SensorLayout033);
            AddProfile(result, "MS-7C91", 0x7C91, SensorLayout034);
            AddProfile(result, "MS-7C92", 0x7C92, SensorLayout036);
            AddProfile(result, "MS-7C94", 0x7C94, SensorLayout034);
            AddProfile(result, "MS-7C95", 0x7C95, SensorLayout034);
            AddProfile(result, "MS-7D04", 0x7D04, SensorLayout010);
            AddProfile(result, "MS-7D38", 0x7D38, SensorLayout010);
            AddProfile(result, "MS-7D05", 0x7D05, SensorLayout011);
            AddProfile(result, "MS-7D06", 0x7D06, SensorLayout012);
            AddProfile(result, "MS-7D07", 0x7D07, SensorLayout012);
            AddProfile(result, "MS-7D08", 0x7D08, SensorLayout012);
            AddProfile(result, "MS-7D09", 0x7D09, SensorLayout012);
            AddProfile(result, "MS-7D10", 0x7D10, SensorLayout012);
            AddProfile(result, "MS-7D11", 0x7D11, SensorLayout012);
            AddProfile(result, "MS-7D13", 0x7D13, SensorLayout034);
            AddProfile(result, "MS-7D15", 0x7D15, SensorLayout012);
            AddProfile(result, "MS-7D17", 0x7D17, SensorLayout012);
            AddProfile(result, "MS-7D18", 0x7D18, SensorLayout012);
            AddProfile(result, "MS-7D19", 0x7D19, SensorLayout012);
            AddProfile(result, "MS-7D20", 0x7D20, SensorLayout012);
            AddProfile(result, "MS-7D21", 0x7D21, SensorLayout012);
            AddProfile(result, "MS-7D22", 0x7D22, SensorLayout012);
            AddProfile(result, "MS-7D50", 0x7D50, SensorLayout037);
            AddProfile(result, "MS-7D51", 0x7D51, SensorLayout038);
            AddProfile(result, "MS-7D52", 0x7D52, SensorLayout041);
            AddProfile(result, "MS-7D53", 0x7D53, SensorLayout039);
            AddProfile(result, "MS-7D54", 0x7D54, SensorLayout030);
            AddProfile(result, "MS-7D55", 0x7D55, SensorLayout040);
            AddProfile(result, "MS-7D67", 0x7D67, SensorLayout043);
            AddProfile(result, "MS-7D68", 0x7D68, SensorLayout042);
            AddProfile(result, "MS-7D69", 0x7D69, SensorLayout042);
            AddProfile(result, "MS-7D70", 0x7D70, SensorLayout042);
            AddProfile(result, "MS-7D73", 0x7D73, SensorLayout045);
            AddProfile(result, "MS-7D74", 0x7D74, SensorLayout045);
            AddProfile(result, "MS-7D75", 0x7D75, SensorLayout044);
            AddProfile(result, "MS-7D76", 0x7D76, SensorLayout045);
            AddProfile(result, "MS-7D77", 0x7D77, SensorLayout045);
            AddProfile(result, "MS-7D78", 0x7D78, SensorLayout045);
            AddProfile(result, "MS-7D79", 0x7D79, string.Empty   );
            AddProfile(result, "MS-7D85", 0x7D85, SensorLayout013);
            AddProfile(result, "MS-7D86", 0x7D86, SensorLayout014);
            AddProfile(result, "MS-7D89", 0x7D89, SensorLayout015);
            AddProfile(result, "MS-7E06", 0x7E06, SensorLayout016);
            AddProfile(result, "MS-7E07", 0x7E07, SensorLayout016);
            AddProfile(result, "MS-7E09", 0x7E09, SensorLayout045);
            AddProfile(result, "MS-7E10", 0x7E10, SensorLayout045);
            AddProfile(result, "MS-7E12", 0x7E12, SensorLayout043);
            AddProfile(result, "MS-7E16", 0x7E16, SensorLayout043);
            AddProfile(result, "MS-7E18", 0x7E18, SensorLayout045);
            AddProfile(result, "MS-7E23", 0x7E23, SensorLayout016);
            AddProfile(result, "MS-7E24", 0x7E24, SensorLayout045);
            AddProfile(result, "MS-7E25", 0x7E25, SensorLayout016);
            AddProfile(result, "MS-7E26", 0x7E26, SensorLayout045);
            AddProfile(result, "MS-7E27", 0x7E27, SensorLayout045);
            AddProfile(result, "MS-7E37", 0x7E37, string.Empty   );
            AddProfile(result, "MS-7E17", 0x7E17, SensorLayout020);
            AddProfile(result, "MS-7E19", 0x7E19, SensorLayout019);
            AddProfile(result, "MS-7E20", 0x7E20, SensorLayout017);
            AddProfile(result, "MS-7E21", 0x7E21, SensorLayout017);
            AddProfile(result, "MS-7E22", 0x7E22, SensorLayout017);
            AddProfile(result, "MS-7E32", 0x7E32, SensorLayout020);
            AddProfile(result, "MS-7E33", 0x7E33, SensorLayout018);
            AddProfile(result, "MS-7E34", 0x7E34, SensorLayout046);
            AddProfile(result, "MS-7E39", 0x7E39, SensorLayout020);
            AddProfile(result, "MS-7E40", 0x7E40, SensorLayout020);
            AddProfile(result, "MS-7E41", 0x7E41, SensorLayout020);
            AddProfile(result, "MS-7E42", 0x7E42, SensorLayout020);
            AddProfile(result, "MS-7E43", 0x7E43, SensorLayout020);
            AddProfile(result, "MS-7E63", 0x7E63, string.Empty   );
            AddProfile(result, "MS-7E67", 0x7E67, string.Empty   );
            AddProfile(result, "MS-7E69", 0x7E69, string.Empty   );
            AddProfile(result, "MS-7E47", 0x7E47, SensorLayout051);
            AddProfile(result, "MS-7E48", 0x7E48, SensorLayout047);
            AddProfile(result, "MS-7E73", 0x7E73, SensorLayout050);
            AddProfile(result, "MS-7E49", 0x7E49, SensorLayout048);
            AddProfile(result, "MS-7E50", 0x7E50, SensorLayout051);
            AddProfile(result, "MS-7E51", 0x7E51, SensorLayout051);
            AddProfile(result, "MS-7E53", 0x7E53, SensorLayout051);
            AddProfile(result, "MS-7E56", 0x7E56, SensorLayout051);
            AddProfile(result, "MS-7E57", 0x7E57, SensorLayout051);
            AddProfile(result, "MS-7E59", 0x7E59, SensorLayout049);
            AddProfile(result, "MS-7E61", 0x7E61, SensorLayout051);
            AddProfile(result, "MS-7E62", 0x7E62, SensorLayout051);
            AddProfile(result, "MS-7E66", 0x7E66, SensorLayout051);
            AddProfile(result, "MS-7E70", 0x7E70, SensorLayout049);
            AddProfile(result, "MS-7E71", 0x7E71, SensorLayout051);
            AddProfile(result, "MS-7E75", 0x7E75, SensorLayout051);
            AddProfile(result, "MS-7E76", 0x7E76, SensorLayout051);
            AddProfile(result, "MS-7E77", 0x7E77, SensorLayout051);
            AddProfile(result, "MS-7E78", 0x7E78, SensorLayout051);
            AddProfile(result, "MS-7E79", 0x7E79, SensorLayout051);
            AddProfile(result, "MS-7E80", 0x7E80, SensorLayout051);
            AddProfile(result, "MS-7E81", 0x7E81, SensorLayout051);
            AddProfile(result, "MS-7E82", 0x7E82, SensorLayout051);
            AddProfile(result, "MS-7E83", 0x7E83, SensorLayout051);
            AddProfile(result, "MS-7E84", 0x7E84, SensorLayout049);
            AddProfile(result, "MS-7E85", 0x7E85, SensorLayout050);
            AddProfile(result, "MS-7E86", 0x7E86, SensorLayout049);
            AddProfile(result, "MS-7E87", 0x7E87, string.Empty   );
            AddProfile(result, "MS-7E88", 0x7E88, SensorLayout051);
            AddProfile(result, "MS-7E89", 0x7E89, SensorLayout051);
            AddProfile(result, "MS-7E90", 0x7E90, string.Empty   );
            AddProfile(result, "MS-7E91", 0x7E91, SensorLayout051);
            AddProfile(result, "MS-7E92", 0x7E92, string.Empty   );
            AddProfile(result, "MS-7E93", 0x7E93, SensorLayout051);
            AddProfile(result, "MS-7E95", 0x7E95, string.Empty   );
            AddProfile(result, "MS-7E96", 0x7E96, SensorLayout046);
            AddProfile(result, "MS-7E97", 0x7E97, SensorLayout051);
            AddProfile(result, "MS-7E98", 0x7E98, string.Empty   );
            AddProfile(result, "MS-7F02", 0x7F02, string.Empty   );
            AddProfile(result, "MS-7F04", 0x7F04, string.Empty   );

            return result;
        }

        /// <summary>
        /// Creates sensor definitions.
        /// </summary>
        /// <returns>The newly created sensor definitions entries.</returns>
        private static IReadOnlyDictionary<string, IReadOnlyList<Nuc126SensorDefinition>> CreateSensorDefinitions()
        {
            var result = new Dictionary<string, IReadOnlyList<Nuc126SensorDefinition>>(StringComparer.OrdinalIgnoreCase);

            // Each key identifies an internal, reusable set of sensor definitions. Keep the source
            // index beside its display metadata so packet offsets remain auditable.
            result[SensorLayout003] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU VCCIO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU VCCSA", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout004] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU VCCIO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU VCCSA", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout005] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Fan        , 0, "System 6", SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Fan        , 1, "System 7", SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Fan        , 4, "System 8", SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Fan        , 5, "W_FLOW"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Voltage    , 4, "VCCIO"   , SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Voltage    , 5, "VCCSA"   , SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Temperature, 0, "PCIE_1"  , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 1, "M2_1"    , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 2, "PCIE_4"  , SensorType.Temperature, HardwareUnits.Celsius             ),
            };

            result[SensorLayout006] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU VCCIO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU VCCSA", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout007] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU VCCIO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU VCCSA", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout008] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CPU VCCIO", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 1, "CPU VCCSA", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 2, "CPU_IO 2" , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"       , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"       , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"       , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout009] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "V0"      , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 1, "V1"      , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 2, "CPU_IO 2", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"      , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout010] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 2, "+5V"    , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T_SEN_1", SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "M.2"    , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"     , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout011] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 2, "+5V", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout012] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 2, "+5V", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0" , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1" , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2" , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout013] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Temperature, 0 , "T0"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1 , "T1"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2 , "T2"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 3 , "T3"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 4 , "T4"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 5 , "T5"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 6 , "T6"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 7 , "T7"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 8 , "T8"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Voltage    , 0 , "V0"           , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 1 , "V1"           , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 2 , "V2"           , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 3 , "V3"           , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 4 , "V4"           , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 5 , "V5"           , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 6 , "CPU E-Core L2", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 7 , "V7"           , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 8 , "V8"           , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 9 , "V9"           , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 10, "V10"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 11, "V11"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 12, "V12"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 13, "V13"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 14, "V14"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 15, "V15"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 16, "V16"          , SensorType.Voltage    , HardwareUnits.Volts  ),
            };

            result[SensorLayout014] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 2, "CPU E-Core L2", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout016] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 2, "CPU E-Core L2", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout017] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU IO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "VCC SA", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "VNNAON", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout018] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU IO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "VCC SA", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "VNNAON", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout019] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU IO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "VCC SA", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "VNNAON", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout020] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU IO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "VCC SA", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "VNNAON", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout021] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU IO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "VCC SA", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "VNNAON", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout022] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU IO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "VCC SA", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "VNNAON", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout023] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CPU IO", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "VCC SA", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "VNNAON", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout024] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "PROM Core", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU +1.8V", SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "PROM PHY" , SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout025] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Fan        , 0, "System 5"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Fan        , 1, "System 6"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Fan        , 4, "System 7"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Voltage    , 4, "CPU +1.8V" , SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Voltage    , 5, "CHIP SoC"  , SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Voltage    , 6, "CHIP CLDO ", SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Temperature, 0, "PCIE 1"    , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 1, "PCIE 3"    , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 2, "M.2_3"     , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 7, "T_SEN1"    , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 8, "T_SEN2"    , SensorType.Temperature, HardwareUnits.Celsius             ),
            };

            result[SensorLayout026] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Fan        , 0, "System 5"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Fan        , 1, "System 6"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Fan        , 4, "System 7"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Voltage    , 4, "CPU +1.8V" , SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Voltage    , 5, "CHIP SoC"  , SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Voltage    , 6, "CHIP CLDO ", SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Temperature, 0, "PCIE 1"    , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 1, "PCIE 3"    , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 2, "M.2_1"     , SensorType.Temperature, HardwareUnits.Celsius             ),
            };

            result[SensorLayout027] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Fan        , 0, "System 5"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Fan        , 1, "System 6"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Fan        , 4, "System 7"  , SensorType.Fan        , HardwareUnits.RevolutionsPerMinute),
                new(Nuc126SensorSource.Voltage    , 4, "CPU +1.8V" , SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Voltage    , 5, "CHIP SoC"  , SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Voltage    , 6, "CHIP CLDO ", SensorType.Voltage    , HardwareUnits.Volts               ),
                new(Nuc126SensorSource.Temperature, 0, "PCIE 2"    , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 1, "PCIE 5"    , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 2, "M.2_1"     , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 7, "T_SEN1"    , SensorType.Temperature, HardwareUnits.Celsius             ),
                new(Nuc126SensorSource.Temperature, 8, "T_SEN2"    , SensorType.Temperature, HardwareUnits.Celsius             ),
            };

            result[SensorLayout028] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Temperature, 0, "T0", SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1", SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2", SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout029] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CPU +1.8V" , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 1, "CHIP SoC"  , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 2, "CHIP CLDO ", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"        , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"        , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"        , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout030] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "CHIP SoC"  , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU +1.8V" , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "CHIP CLDO ", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout031] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CHIPSET SoC"  , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 1, "CPU +1.8V"    , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 2, "CHIPSET CLDO ", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"           , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout032] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CHIPSET SoC"  , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 1, "CPU +1.8V"    , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 2, "CHIPSET CLDO ", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"           , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"           , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout033] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CPU VDDP", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T_SEN1"  , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout034] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CPU VDDP", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"      , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout035] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CPU VDDP", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"      , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout036] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CPU VDDP", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"      , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout037] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "Chipset SoC", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"         , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T_SEN1"     , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T_SEN2"     , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout038] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CPU VDDP", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T_SEN1"  , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T_SEN2"  , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout039] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "CPU VDDP", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"      , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T_SEN1"  , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout040] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "Chipset SoC", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"         , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"         , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"         , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout041] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "Chipset SoC", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 0, "T0"         , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 1, "T1"         , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T_SEN1"     , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout042] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "VDD MISC"    , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU +1.8V"   , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "Chipset Core", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout043] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "VDD MISC"    , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU +1.8V"   , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "Chipset Core", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout044] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "VDD MISC"    , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU +1.8V"   , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "Chipset Core", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout045] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage, 0, "VDD MISC"    , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 1, "CPU +1.8V"   , SensorType.Voltage, HardwareUnits.Volts),
                new(Nuc126SensorSource.Voltage, 2, "Chipset Core", SensorType.Voltage, HardwareUnits.Volts),
            };

            result[SensorLayout047] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 3, "Chipset Core", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 4, "CPU +1.8V"   , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 5, "VDD MISC"    , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 1, "T1"          , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"          , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout048] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 3, "Chipset Core", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 4, "CPU +1.8V"   , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 5, "VDD MISC"    , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 1, "T1"          , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"          , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout049] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "V0"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 1, "V1"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 3, "Chipset Core", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 4, "CPU +1.8V"   , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 5, "VDD MISC"    , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 1, "T1"          , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"          , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout050] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 3, "Chipset Core", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 4, "CPU +1.8V"   , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 5, "VDD MISC"    , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 1, "T1"          , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"          , SensorType.Temperature, HardwareUnits.Celsius),
            };

            result[SensorLayout051] = new Nuc126SensorDefinition[]
            {
                new(Nuc126SensorSource.Voltage    , 0, "V0"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 1, "V1"          , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 3, "Chipset Core", SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 4, "CPU +1.8V"   , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Voltage    , 5, "VDD MISC"    , SensorType.Voltage    , HardwareUnits.Volts  ),
                new(Nuc126SensorSource.Temperature, 1, "T1"          , SensorType.Temperature, HardwareUnits.Celsius),
                new(Nuc126SensorSource.Temperature, 2, "T2"          , SensorType.Temperature, HardwareUnits.Celsius),
            };

            return result;
        }

        /// <summary>
        /// Attempts to resolve product name.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <param name="profile">When this method returns, contains the profile result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryResolveProductName(string productName, out Nuc126BoardProfile profile)
        {
            // Prefer exact product aliases before applying normalized MSI family-name matching.
            profile = null;

            if (string.IsNullOrWhiteSpace(productName))
            {
                return false;
            }

            Nuc126BoardProfile boardProfile = null;

            foreach (var pair in s_profiles)
            {
                if (productName.IndexOf(pair.Key, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    boardProfile = pair.Value;
                    break;
                }
            }

            if (boardProfile == null)
            {
                return false;
            }

            if (s_requiredProductNames.TryGetValue(boardProfile.BoardCode, out var requiredProductName)
             && productName.IndexOf(requiredProductName, StringComparison.OrdinalIgnoreCase) < 0)
            {
                return false;
            }

            if (!string.IsNullOrEmpty(boardProfile.ProfileID))
            {
                profile = boardProfile;

                return true;
            }

            // Resolve product-name aliases to their most specific matching board profile and sensor
            // definition set independently of the collection order.
            Nuc126ProductProfileMatch productProfileMatch = null;

            foreach (var match in s_productProfileMatches)
            {
                if (productName.IndexOf(match.ProductName, StringComparison.OrdinalIgnoreCase) < 0
                 || productProfileMatch != null && match.ProductName.Length <= productProfileMatch.ProductName.Length)
                {
                    continue;
                }

                productProfileMatch = match;
            }

            if (productProfileMatch != null)
            {
                s_sensorDefinitions.TryGetValue(productProfileMatch.ProfileID, out var definitions);

                profile = new Nuc126BoardProfile(
                    boardProfile.BoardCode,
                    boardProfile.ProductID,
                    productProfileMatch.ProfileID,
                    definitions ?? Array.Empty<Nuc126SensorDefinition>());

                return true;
            }

            profile = boardProfile;

            return true;
        }

        /// <summary>
        /// Adds profile.
        /// </summary>
        /// <param name="profiles">The profiles used by the operation.</param>
        /// <param name="boardCode">The board code used by the operation.</param>
        /// <param name="productID">The product identifier.</param>
        /// <param name="profileID">The profile identifier.</param>
        private static void AddProfile(
            IDictionary<string, Nuc126BoardProfile> profiles,
            string boardCode,
            ushort productID,
            string profileID)
        {
            s_sensorDefinitions.TryGetValue(profileID, out var definitions);

            profiles.Add(
                boardCode,
                new Nuc126BoardProfile(
                    boardCode,
                    productID,
                    profileID,
                    definitions ?? Array.Empty<Nuc126SensorDefinition>()));
        }

        #endregion
    }
}
