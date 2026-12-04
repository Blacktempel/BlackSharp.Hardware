// SPDX-License-Identifier: MPL-2.0

using System.Globalization;
using System.Xml.Linq;

namespace BlackSharp.Hardware.Battery.Devices.Logitech
{
    /// <summary>
    /// Resolves battery calibration using the paired device's transport IDs.
    /// </summary>
    internal static class LogitechBatteryProfiles
    {
        #region Fields

        /// <summary>
        /// Names the embedded numerical calibration data.
        /// </summary>
        private const string ResourceName = "BlackSharp.Hardware.Battery.Devices.Logitech.BatteryProfiles.xml";

        /// <summary>
        /// Initializes the model calibration once when a voltage-only peripheral is discovered.
        /// </summary>
        private static readonly IReadOnlyDictionary<ushort, LogitechBatteryProfile> s_profiles = LoadProfiles();

        #endregion

        #region Internal

        /// <summary>
        /// Looks up a calibration from device-reported model IDs, or a direct USB product ID.
        /// </summary>
        /// <param name="productIDs">The paired device's own transport IDs.</param>
        /// <returns>The matching calibration, or <see langword="null"/> when no trustworthy mapping exists.</returns>
        internal static LogitechBatteryProfile Find(IEnumerable<ushort> productIDs)
        {
            LogitechBatteryProfile result = null;

            // Require all matching model IDs from a shared receiver to resolve to the same calibration.
            foreach (var productID in productIDs)
            {
                if (s_profiles.TryGetValue(productID, out var profile))
                {
                    if (result != null && !ReferenceEquals(result, profile))
                    {
                        return null;
                    }

                    result = profile;
                }
            }

            return result;
        }

        #endregion

        #region Private

        /// <summary>
        /// Reads model IDs and calibration measurements from the assembly's immutable resource.
        /// </summary>
        /// <returns>The transport-ID lookup shared by all receiver slots.</returns>
        private static IReadOnlyDictionary<ushort, LogitechBatteryProfile> LoadProfiles()
        {
            using var stream = typeof(LogitechBatteryProfiles).Assembly.GetManifestResourceStream(ResourceName);

            var document = XDocument.Load(stream);
            var result   = new Dictionary<ushort, LogitechBatteryProfile>();

            // Index regional keyboard layout IDs against their shared calibration.
            foreach (var element in document.Root.Elements("Profile"))
            {
                var profile = new LogitechBatteryProfile((string)element.Attribute("Name"),
                    ReadPoints(element.Element("Discharging")), ReadPoints(element.Element("Charging")));

                foreach (var token in ((string)element.Attribute("ProductIDs")).Split(','))
                {
                    result.Add(ushort.Parse(token, NumberStyles.HexNumber, CultureInfo.InvariantCulture), profile);
                }
            }

            return result;
        }

        /// <summary>
        /// Reads millivolt/percentage pairs using invariant culture.
        /// </summary>
        /// <param name="element">The calibration curve element, if supplied.</param>
        /// <returns>The original calibration points.</returns>
        private static IEnumerable<KeyValuePair<double, double>> ReadPoints(XElement element)
        {
            if (element == null)
            {
                yield break;
            }

            // Each record stores a measured voltage and a derived state of charge.
            foreach (var line in element.Value.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var values = line.Trim().Split(',');

                yield return new KeyValuePair<double, double>(
                    double.Parse(values[0], CultureInfo.InvariantCulture),
                    double.Parse(values[1], CultureInfo.InvariantCulture));
            }
        }

        #endregion
    }
}
