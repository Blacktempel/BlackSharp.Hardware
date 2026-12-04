// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.PSU.Interop;
using BlackSharp.Hardware.PSU.Models;

namespace BlackSharp.Hardware.PSU.Decoding
{
    /// <summary>
    /// Provides measured efficiency profiles for supported Corsair power supplies.
    /// </summary>
    /// <remarks>
    /// Measurement points use Cybenetics laboratory reports, 80 PLUS reports and Corsair efficiency tables.
    /// </remarks>
    internal static class CorsairPSUEfficiencyProfiles
    {
        #region Fields

        /// <summary>
        /// Stores the Corsair AX760i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_ax760iProfile = CreateAX760iProfile();

        /// <summary>
        /// Stores the Corsair AX860i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_ax860iProfile = CreateAX860iProfile();

        /// <summary>
        /// Stores the Corsair AX1200i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_ax1200iProfile = CreateAX1200iProfile();

        /// <summary>
        /// Stores the Corsair AX1500i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_ax1500iProfile = CreateAX1500iProfile();

        /// <summary>
        /// Stores the Corsair AX1600i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_ax1600iProfile = CreateAX1600iProfile();

        /// <summary>
        /// Stores the Corsair HX550i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx550iProfile = CreateHX550iAndRM550iProfile();

        /// <summary>
        /// Stores the Corsair HX650i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx650iProfile = CreateHX650iProfile();

        /// <summary>
        /// Stores the Corsair HX750i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx750iProfile = CreateHX750iProfile();

        /// <summary>
        /// Stores the Corsair HX850i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx850iProfile = CreateHX850iProfile();

        /// <summary>
        /// Stores the original Corsair HX1000i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx1000iProfile = CreateHX1000iProfile();

        /// <summary>
        /// Stores the current Corsair HX1000i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx1000iATX31Profile = CreateHX1000iATX31Profile();

        /// <summary>
        /// Stores the original Corsair HX1200i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx1200iProfile = CreateHX1200iProfile();

        /// <summary>
        /// Stores the 2023 Corsair HX1200i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx1200i2023Profile = CreateHX1200i2023Profile();

        /// <summary>
        /// Stores the 2025 Corsair HX1200i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx1200i2025Profile = CreateHX1200i2025Profile();

        /// <summary>
        /// Stores the 2022 Corsair HX1500i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx1500i2022Profile = CreateHX1500i2022Profile();

        /// <summary>
        /// Stores the Corsair HX1500i ATX 3.1 efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_hx1500iATX31Profile = CreateHX1500iATX31Profile();

        /// <summary>
        /// Stores the Corsair RM550i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_rm550iProfile = CreateHX550iAndRM550iProfile();

        /// <summary>
        /// Stores the Corsair RM650i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_rm650iProfile = CreateRM650iProfile();

        /// <summary>
        /// Stores the Corsair RM750i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_rm750iProfile = CreateRM750iProfile();

        /// <summary>
        /// Stores the Corsair RM850i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_rm850iProfile = CreateRM850iProfile();

        /// <summary>
        /// Stores the Corsair RM1000i efficiency profile.
        /// </summary>
        private static readonly PSUEfficiencyProfile s_rm1000iProfile = CreateRM1000iProfile();

        #endregion

        #region Public

        /// <summary>
        /// Resolves an efficiency profile from the device identity.
        /// </summary>
        /// <param name="model">The model reported by the PSU.</param>
        /// <param name="productID">The USB product ID when it is available.</param>
        /// <returns>The resolved efficiency profile, or <see langword="null"/> when the model is unsupported.</returns>
        public static PSUEfficiencyProfile Resolve(string model, int? productID)
        {
            switch (productID)
            {
                case PSUUSBProductIDs.CorsairHX550i:
                    return s_hx550iProfile;
                case PSUUSBProductIDs.CorsairHX650i:
                    return s_hx650iProfile;
                case PSUUSBProductIDs.CorsairHX750i:
                    return s_hx750iProfile;
                case PSUUSBProductIDs.CorsairHX850i:
                    return s_hx850iProfile;
                case PSUUSBProductIDs.CorsairHX1000i:
                    return s_hx1000iProfile;
                case PSUUSBProductIDs.CorsairHX1200i:
                    return s_hx1200iProfile;
                case PSUUSBProductIDs.CorsairRM550i:
                    return s_rm550iProfile;
                case PSUUSBProductIDs.CorsairRM650i:
                    return s_rm650iProfile;
                case PSUUSBProductIDs.CorsairRM750i:
                    return s_rm750iProfile;
                case PSUUSBProductIDs.CorsairRM850i:
                    return s_rm850iProfile;
                case PSUUSBProductIDs.CorsairRM1000i:
                    return s_rm1000iProfile;
                case PSUUSBProductIDs.CorsairHX1000i2023:
                    return s_hx1000iATX31Profile;
                case PSUUSBProductIDs.CorsairHX1500i:
                    return ResolveHX1500iProfile(model);
                case PSUUSBProductIDs.CorsairHX1200i2023:
                    return s_hx1200i2023Profile;
                case PSUUSBProductIDs.CorsairHX1200i2025:
                    return s_hx1200i2025Profile;
            }

            if (IsModelPrefix(model, "AX1600i"))
            {
                return s_ax1600iProfile;
            }

            if (IsModelPrefix(model, "AX1500i"))
            {
                return s_ax1500iProfile;
            }

            if (IsModelPrefix(model, "AX1200i"))
            {
                return s_ax1200iProfile;
            }

            if (IsModelPrefix(model, "AX860i"))
            {
                return s_ax860iProfile;
            }

            if (IsModelPrefix(model, "AX760i"))
            {
                return s_ax760iProfile;
            }

            if (IsModelPrefix(model, "HX1500i"))
            {
                return ResolveHX1500iProfile(model);
            }

            if (IsModelPrefix(model, "HX1200i"))
            {
                return s_hx1200iProfile;
            }

            if (IsModelPrefix(model, "HX1000i"))
            {
                return s_hx1000iProfile;
            }

            if (IsModelPrefix(model, "HX850i"))
            {
                return s_hx850iProfile;
            }

            if (IsModelPrefix(model, "HX750i"))
            {
                return s_hx750iProfile;
            }

            if (IsModelPrefix(model, "HX650i"))
            {
                return s_hx650iProfile;
            }

            if (IsModelPrefix(model, "HX550i"))
            {
                return s_hx550iProfile;
            }

            if (IsModelPrefix(model, "RM1000i"))
            {
                return s_rm1000iProfile;
            }

            if (IsModelPrefix(model, "RM850i"))
            {
                return s_rm850iProfile;
            }

            if (IsModelPrefix(model, "RM750i"))
            {
                return s_rm750iProfile;
            }

            if (IsModelPrefix(model, "RM650i"))
            {
                return s_rm650iProfile;
            }

            if (IsModelPrefix(model, "RM550i"))
            {
                return s_rm550iProfile;
            }

            return null;
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates efficiency points from alternating output and input power values.
        /// </summary>
        /// <param name="values">Alternating output and input power values.</param>
        /// <returns>The created efficiency points.</returns>
        internal static PSUEfficiencyPoint[] Points(params double[] values)
        {
            if (values == null)
            {
                throw new ArgumentNullException(nameof(values));
            }

            if (values.Length == 0 || values.Length % 2 != 0)
            {
                throw new ArgumentException("Output and input power values must be supplied in pairs.", nameof(values));
            }

            var points = new PSUEfficiencyPoint[values.Length / 2];

            for (int index = 0; index < points.Length; ++index)
            {
                points[index] = new PSUEfficiencyPoint(values[index * 2], values[index * 2 + 1]);
            }

            return points;
        }

        /// <summary>
        /// Creates efficiency points from output power and efficiency measurements.
        /// </summary>
        /// <param name="outputPowers">The measured output powers.</param>
        /// <param name="efficiencyPercentages">The measured efficiency percentages.</param>
        /// <returns>The created efficiency points.</returns>
        internal static PSUEfficiencyPoint[] PointsFromEfficiencies(
            double[] outputPowers,
            double[] efficiencyPercentages)
        {
            if (outputPowers == null)
            {
                throw new ArgumentNullException(nameof(outputPowers));
            }

            if (efficiencyPercentages == null)
            {
                throw new ArgumentNullException(nameof(efficiencyPercentages));
            }

            if (outputPowers.Length == 0 || outputPowers.Length != efficiencyPercentages.Length)
            {
                throw new ArgumentException("Every output-power value requires one efficiency measurement.");
            }

            var points = new PSUEfficiencyPoint[outputPowers.Length];

            for (int index = 0; index < points.Length; ++index)
            {
                points[index] = new PSUEfficiencyPoint(
                    outputPowers[index],
                    outputPowers[index] / (efficiencyPercentages[index] / 100.0));
            }

            return points;
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates the Corsair AX760i efficiency profile from published Corsair measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateAX760iProfile()
        {
            return FromEfficiencyPercentages(
                new[] { 76.00, 152.00, 380.00, 760.00 },
                new[] { 84.99,  90.03,  92.22,  90.17 },
                new[] { 85.96,  91.08,  93.57,  92.35 });
        }

        /// <summary>
        /// Creates the Corsair AX860i efficiency profile from measured 115-volt and published 230-volt data.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateAX860iProfile()
        {
            // Cybenetics source: https://www.cybenetics.com/ISO17025/psus/104/
            return new PSUEfficiencyProfile(
                860.0,
                Points(
                     85.820, 100.325,
                    171.657, 189.645,
                    257.934, 281.129,
                    343.748, 373.415,
                    429.631, 467.256,
                    515.641, 562.893,
                    601.563, 660.467,
                    687.507, 760.148,
                    773.545, 861.394,
                    859.331, 967.103),
                PointsFromEfficiencies(
                    new[] { 86.00, 172.00, 430.00, 860.00 },
                    new[] { 87.40,  92.12,  93.71,  92.05 }));
        }

        /// <summary>
        /// Creates the Corsair AX1200i efficiency profile from measured 115-volt and published 230-volt data.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateAX1200iProfile()
        {
            // Cybenetics source: https://www.cybenetics.com/ISO17025/psus/103/
            return new PSUEfficiencyProfile(
                1200.0,
                Points(
                     120.319,  138.727,
                     240.646,  266.188,
                     361.277,  395.595,
                     481.666,  524.066,
                     602.100,  657.896,
                     722.541,  792.619,
                     842.888,  930.362,
                     963.360, 1073.850,
                    1083.725, 1218.567,
                    1204.264, 1367.747),
                PointsFromEfficiencies(
                    new[] { 120.00, 240.00, 600.00, 1200.00 },
                    new[] {  87.45,  92.04,  93.50,   92.36 }));
        }

        /// <summary>
        /// Creates the Corsair AX1500i efficiency profile from measured 115-volt and published 230-volt data.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateAX1500iProfile()
        {
            // Cybenetics source: https://www.cybenetics.com/ISO17025/psus/102/
            return new PSUEfficiencyProfile(
                1500.0,
                Points(
                     149.780,  164.859,
                     299.751,  323.817,
                     449.757,  481.402,
                     599.596,  641.079,
                     749.457,  803.526,
                     899.392,  969.727,
                    1049.260, 1141.285,
                    1199.262, 1315.910,
                    1349.343, 1495.303,
                    1499.188, 1679.245),
                PointsFromEfficiencies(
                    new[] { 150.00, 300.00, 750.00, 1500.00 },
                    new[] {  90.71,  92.99,  94.78,   93.90 }));
        }

        /// <summary>
        /// Creates the Corsair AX1600i efficiency profile from independent measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateAX1600iProfile()
        {
            // Cybenetics source: https://www.cybenetics.com/ISO17025/psus/1631/
            return new PSUEfficiencyProfile(
                1600.0,
                Points(
                      19.987,   29.136,
                      39.977,   48.868,
                      60.008,   70.171,
                      79.957,   90.683,
                     160.007,  173.198,
                     320.053,  339.515,
                     479.326,  507.374,
                     639.740,  679.584,
                     799.905,  853.130,
                     959.916, 1028.729,
                    1119.780, 1207.411,
                    1280.026, 1390.133,
                    1439.652, 1575.812,
                    1600.112, 1766.529),
                Points(
                     159.964,  171.361,
                     319.998,  336.257,
                     479.145,  500.429,
                     639.589,  669.991,
                     799.772,  839.021,
                     959.776, 1008.149,
                    1119.677, 1178.989,
                    1279.946, 1352.318,
                    1439.576, 1527.239,
                    1600.024, 1705.635));
        }

        /// <summary>
        /// Creates the Corsair HX550i and RM550i efficiency profile.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX550iAndRM550iProfile()
        {
            return new PSUEfficiencyProfile(
                550.0,
                Points(
                      1.0,   2.500000,
                      5.0,  12.500000,
                     10.0,  25.000000,
                     15.0,  31.984115,
                     20.0,  36.969677,
                     40.0,  56.934612,
                     55.0,  71.932134,
                     60.0,  76.935845,
                     80.0,  96.973376,
                    110.0, 127.097732,
                    165.0, 182.537834,
                    220.0, 238.252440,
                    275.0, 294.241551,
                    330.0, 350.505165,
                    385.0, 407.043283,
                    440.0, 463.855906,
                    495.0, 520.943032,
                    550.0, 578.304662),
                Points(
                      1.0,   2.500000,
                      5.0,  12.500000,
                     10.0,  25.000000,
                     15.0,  34.178464,
                     20.0,  39.199167,
                     40.0,  59.302096,
                     55.0,  74.400421,
                     60.0,  79.437220,
                     80.0,  99.604536,
                    110.0, 129.915873,
                    165.0, 185.674786,
                    220.0, 241.677160,
                    275.0, 297.922996,
                    330.0, 354.412293,
                    385.0, 411.145051,
                    440.0, 468.121270,
                    495.0, 525.340951,
                    550.0, 582.804093));
        }

        /// <summary>
        /// Creates the Corsair HX650i efficiency profile.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX650iProfile()
        {
            return new PSUEfficiencyProfile(
                Points(
                      1.0,   2.500000,
                      5.0,  12.500000,
                     10.0,  19.793581,
                     15.0,  24.886524,
                     20.0,  29.985542,
                     40.0,  50.442369,
                     60.0,  70.996399,
                     65.0,  76.150095,
                     80.0,  91.647635,
                    130.0, 143.700991,
                    195.0, 212.278608,
                    260.0, 281.882945,
                    325.0, 352.514003,
                    390.0, 424.171781,
                    455.0, 496.856280,
                    520.0, 570.567500,
                    585.0, 645.305441,
                    650.0, 721.070101),
                Points(
                      1.0,   2.500000,
                      5.0,  12.500000,
                     10.0,  18.609632,
                     15.0,  23.714792,
                     20.0,  28.824100,
                     40.0,  49.302813,
                     60.0,  69.847893,
                     65.0,  74.994533,
                     80.0,  90.459342,
                    130.0, 142.278325,
                    195.0, 210.263132,
                    260.0, 278.948954,
                    325.0, 348.335790,
                    390.0, 418.423641,
                    455.0, 489.212506,
                    520.0, 560.702387,
                    585.0, 632.893282,
                    650.0, 705.785191));
        }

        /// <summary>
        /// Creates the original Corsair HX750i efficiency profile from published measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX750iProfile()
        {
            return FromEfficiencyPercentages(
                new[] { 75.00, 150.00, 375.00, 750.00 },
                new[] { 87.02,  90.88,  92.41,  90.29 },
                new[] { 84.81,  91.77,  92.82,  91.01 });
        }

        /// <summary>
        /// Creates the original Corsair HX850i efficiency profile from published measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX850iProfile()
        {
            return FromEfficiencyPercentages(
                new[] { 85.00, 170.00, 425.00, 850.00 },
                new[] { 87.54,  91.19,  92.38,  89.82 },
                new[] { 87.68,  91.58,  93.19,  91.10 });
        }

        /// <summary>
        /// Creates the original Corsair HX1000i efficiency profile from published measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX1000iProfile()
        {
            return FromEfficiencyPercentages(
                new[] { 100.00, 200.00, 500.00, 1000.00 },
                new[] {  88.76,  92.20,  92.69,   89.76 },
                new[] {  87.85,  91.65,  92.83,   90.43 });
        }

        /// <summary>
        /// Creates the current Corsair HX1000i efficiency profile from independent measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX1000iATX31Profile()
        {
            // Cybenetics source: https://www.cybenetics.com/ISO17025/psus/2513/
            return new PSUEfficiencyProfile(
                1000.0,
                Points(
                     19.992,   26.602,
                     39.994,   51.063,
                     79.927,   91.075,
                     99.978,  112.210,
                    199.925,  216.557,
                    299.962,  322.097,
                    399.458,  430.250,
                    499.199,  539.771,
                    599.735,  652.013,
                    699.471,  769.092,
                    799.496,  889.992,
                    899.321, 1013.350,
                    999.292, 1132.600),
                Points(
                     99.978,  110.074,
                    199.925,  214.335,
                    299.964,  319.113,
                    399.450,  424.750,
                    499.196,  531.350,
                    599.743,  647.943,
                    699.469,  754.663,
                    799.498,  866.357,
                    899.305,  978.909,
                    999.314, 1097.959));
        }

        /// <summary>
        /// Creates the original Corsair HX1200i efficiency profile from published measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX1200iProfile()
        {
            return FromEfficiencyPercentages(
                new[] { 120.00, 240.00, 600.00, 1200.00 },
                new[] {  89.78,  92.88,  93.16,   90.37 },
                new[] {  87.66,  92.38,  93.90,   92.28 });
        }

        /// <summary>
        /// Creates the 2023 Corsair HX1200i efficiency profile from independent measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX1200i2023Profile()
        {
            // Cybenetics source: https://www.cybenetics.com/ISO17025/psus/2510/
            return new PSUEfficiencyProfile(
                1200.0,
                Points(
                      19.994,   27.647,
                      39.994,   50.518,
                      59.995,   73.141,
                      79.932,   94.257,
                     119.983,  135.123,
                     239.934,  261.431,
                     359.088,  388.348,
                     479.471,  519.029,
                     599.248,  650.700,
                     719.792,  791.467,
                     839.505,  930.678,
                     959.493, 1071.804,
                    1079.350, 1215.150,
                    1199.372, 1360.671),
                Points(
                     119.988,  133.491,
                     239.945,  258.161,
                     359.122,  382.303,
                     479.490,  512.676,
                     599.268,  644.047,
                     719.796,  774.115,
                     839.524,  905.595,
                     959.519, 1039.304,
                    1079.332, 1173.994,
                    1199.367, 1313.841));
        }

        /// <summary>
        /// Creates the 2025 Corsair HX1200i efficiency profile from independent measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX1200i2025Profile()
        {
            // Cybenetics source: https://www.cybenetics.com/ISO17025/psus/2733/
            return new PSUEfficiencyProfile(
                1200.0,
                Points(
                      20.000,   28.809,
                      40.001,   53.543,
                      60.002,   75.457,
                      79.946,   93.900,
                     119.997,  135.073,
                     239.957,  261.117,
                     359.164,  388.710,
                     479.531,  519.200,
                     599.318,  650.241,
                     719.837,  785.207,
                     839.551,  924.919,
                     959.531, 1065.370,
                    1079.352, 1207.094,
                    1199.302, 1351.659),
                Points(
                     120.006,  133.397,
                     239.968,  257.646,
                     359.186,  382.889,
                     479.565,  510.547,
                     599.338,  643.168,
                     719.848,  771.960,
                     839.582,  902.132,
                     959.585, 1034.502,
                    1079.386, 1167.670,
                    1199.448, 1303.538));
        }

        /// <summary>
        /// Creates the 2022 Corsair HX1500i efficiency profile from independent measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX1500i2022Profile()
        {
            // Cybenetics source: https://www.cybenetics.com/ISO17025/psus/1913/
            return new PSUEfficiencyProfile(
                1500.0,
                Points(
                      19.996,   29.395,
                      39.995,   52.675,
                      59.995,   75.208,
                      79.960,   98.562,
                     150.012,  166.588,
                     299.973,  324.390,
                     449.628,  485.710,
                     599.572,  650.528,
                     749.645,  818.733,
                     899.770,  994.699,
                    1049.889, 1172.910,
                    1199.526, 1353.659,
                    1349.730, 1540.197,
                    1499.440, 1732.760),
                Points(
                     149.973,  164.557,
                     299.918,  319.792,
                     449.503,  476.879,
                     599.481,  638.739,
                     749.616,  803.408,
                     899.729,  968.337,
                    1049.853, 1135.787,
                    1199.491, 1305.062,
                    1349.717, 1477.829,
                    1499.435, 1653.660));
        }

        /// <summary>
        /// Creates the Corsair HX1500i ATX 3.1 efficiency profile from independent measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateHX1500iATX31Profile()
        {
            // Cybenetics source: https://www.cybenetics.com/ISO17025/psus/2099/
            return new PSUEfficiencyProfile(
                1500.0,
                Points(
                      19.987,   27.957,
                      39.986,   50.957,
                      59.986,   73.413,
                      79.935,   96.313,
                     149.980,  167.629,
                     299.928,  324.297,
                     449.452,  484.130,
                     599.421,  646.536,
                     749.556,  812.991,
                     899.664,  989.899,
                    1049.761, 1165.726,
                    1199.380, 1342.752,
                    1349.561, 1524.381,
                    1499.308, 1709.800),
                Points(
                     149.995,  165.553,
                     299.950,  320.595,
                     449.443,  476.703,
                     599.379,  639.463,
                     749.493,  804.682,
                     899.570,  968.279,
                    1049.679, 1134.241,
                    1199.303, 1302.338,
                    1349.490, 1472.616,
                    1499.206, 1649.709));
        }

        /// <summary>
        /// Creates the original Corsair RM650i efficiency profile from published measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateRM650iProfile()
        {
            return FromEfficiencyPercentages(
                new[] { 65.00, 130.00, 325.00, 650.00 },
                new[] { 83.63,  88.60,  90.64,  88.25 },
                new[] { 86.40,  89.86,  92.04,  90.02 });
        }

        /// <summary>
        /// Creates the original Corsair RM750i efficiency profile from published measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateRM750iProfile()
        {
            return FromEfficiencyPercentages(
                new[] { 75.00, 150.00, 375.00, 750.00 },
                new[] { 84.97,  89.21,  90.70,  88.15 },
                new[] { 87.03,  89.76,  91.66,  90.12 });
        }

        /// <summary>
        /// Creates the original Corsair RM850i efficiency profile from published measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateRM850iProfile()
        {
            return FromEfficiencyPercentages(
                new[] { 85.00, 170.00, 425.00, 850.00 },
                new[] { 85.78,  89.82,  91.09,  88.14 },
                new[] { 87.42,  90.93,  92.16,  90.32 });
        }

        /// <summary>
        /// Creates the original Corsair RM1000i efficiency profile from published measurements.
        /// </summary>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile CreateRM1000iProfile()
        {
            return FromEfficiencyPercentages(
                new[] { 100.00, 200.00, 500.00, 1000.00 },
                new[] {  86.34,  90.63,  91.49,   88.28 },
                new[] {  88.20,  91.72,  92.98,   90.74 });
        }

        /// <summary>
        /// Creates an efficiency profile from low-line and high-line efficiency percentages.
        /// </summary>
        /// <param name="outputPowers">The measured output powers.</param>
        /// <param name="lowLineEfficiencies">The 115-volt efficiency percentages.</param>
        /// <param name="highLineEfficiencies">The 230-volt efficiency percentages.</param>
        /// <returns>The created efficiency profile.</returns>
        private static PSUEfficiencyProfile FromEfficiencyPercentages(
            double[] outputPowers,
            double[] lowLineEfficiencies,
            double[] highLineEfficiencies)
        {
            return new PSUEfficiencyProfile(
                PointsFromEfficiencies(outputPowers, lowLineEfficiencies),
                PointsFromEfficiencies(outputPowers, highLineEfficiencies));
        }

        /// <summary>
        /// Determines whether the specified model string starts with the given model name.
        /// </summary>
        /// <param name="model">The model reported by the PSU.</param>
        /// <param name="modelName">The expected model prefix.</param>
        /// <returns>
        /// <see langword="true"/> when the model starts with the prefix; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsModelPrefix(string model, string modelName)
        {
            if (string.IsNullOrWhiteSpace(model))
            {
                return false;
            }

            string normalizedModel = model.TrimStart();

            const string CorsairPrefix = "Corsair ";

            if (normalizedModel.StartsWith(CorsairPrefix, StringComparison.OrdinalIgnoreCase))
            {
                normalizedModel = normalizedModel.Substring(CorsairPrefix.Length).TrimStart();
            }

            return normalizedModel.StartsWith(modelName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Resolves the best available HX1500i profile.
        /// </summary>
        /// <param name="model">The model reported by the PSU.</param>
        /// <returns>The resolved HX1500i efficiency profile.</returns>
        private static PSUEfficiencyProfile ResolveHX1500iProfile(string model)
        {
            if (!string.IsNullOrWhiteSpace(model)
             && model.IndexOf("2022", StringComparison.OrdinalIgnoreCase) >= 0
             && model.IndexOf("ATX", StringComparison.OrdinalIgnoreCase) < 0)
            {
                return s_hx1500i2022Profile;
            }

            // All known HX1500i revisions share product ID 0x1C1F. Use the measured ATX 3.1 profile when the firmware
            // model string does not expose a generation.
            return s_hx1500iATX31Profile;
        }

        #endregion
    }
}
