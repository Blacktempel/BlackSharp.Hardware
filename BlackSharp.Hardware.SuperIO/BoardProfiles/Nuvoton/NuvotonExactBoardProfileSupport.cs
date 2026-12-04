// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;

namespace BlackSharp.Hardware.SuperIO.BoardProfiles.Nuvoton
{
    /// <summary>
    /// Provides the mainboard sensor profile implemented by <see cref="NuvotonExactBoardProfileSupport"/>.
    /// </summary>
    static class NuvotonExactBoardProfileSupport
    {
        #region Fields

        /// <summary>
        /// Stores the known NCT67xx and NCT668x entries used by this component.
        /// </summary>
        public static readonly MainboardChipModel[] Nct67xxAndNct668x = NuvotonBoardProfileChipSets.Nct67xx
            .Concat(NuvotonBoardProfileChipSets.Nct668x)
            .ToArray();

        #endregion

        #region Public

        /// <summary>
        /// Creates ASRock NCT67xx and NCT668x mappings.
        /// </summary>
        /// <returns>The newly created ASRock NCT67xx and NCT668x mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAsrockNct67xxAndNct668xMappings()
        {
            return SuperIOSensorMappingUtilities.Combine(
                NuvotonNct67xxMappings.CreateAsrockMappings(),
                NuvotonNct668xMappings.CreateAsrockMappings());
        }

        /// <summary>
        /// Creates colorful NCT67xx and NCT668x mappings.
        /// </summary>
        /// <returns>The newly created colorful NCT67xx and NCT668x mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateColorfulNct67xxAndNct668xMappings()
        {
            return SuperIOSensorMappingUtilities.Combine(
                NuvotonNct67xxMappings.CreateColorfulMappings(),
                NuvotonNct668xMappings.CreateColorfulMappings());
        }

        /// <summary>
        /// Creates colorful modern NCT67xx and NCT668x mappings.
        /// </summary>
        /// <returns>The newly created colorful modern NCT67xx and NCT668x mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateColorfulModernNct67xxAndNct668xMappings()
        {
            return SuperIOSensorMappingUtilities.Combine(
                NuvotonNct67xxMappings.CreateColorfulModernMappings(),
                NuvotonNct668xMappings.CreateColorfulMappings());
        }

        /// <summary>
        /// Creates GIGABYTE NCT67xx and NCT668x mappings.
        /// </summary>
        /// <returns>The newly created GIGABYTE NCT67xx and NCT668x mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGigabyteNct67xxAndNct668xMappings()
        {
            return SuperIOSensorMappingUtilities.Combine(
                NuvotonNct67xxMappings.CreateGigabyteMappings(),
                NuvotonNct668xMappings.CreateGigabyteMappings());
        }

        /// <summary>
        /// Creates GIGABYTE Intel 400 series NCT67xx and NCT668x mappings.
        /// </summary>
        /// <returns>The newly created GIGABYTE Intel 400 series NCT67xx and NCT668x mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGigabyteIntel400SeriesNct67xxAndNct668xMappings()
        {
            return SuperIOSensorMappingUtilities.Combine(
                NuvotonNct67xxMappings.CreateGigabyteIntel400SeriesMappings(),
                NuvotonNct668xMappings.CreateGigabyteMappings());
        }

        /// <summary>
        /// Creates GIGABYTE waterforce NCT67xx and NCT668x mappings.
        /// </summary>
        /// <returns>The newly created GIGABYTE waterforce NCT67xx and NCT668x mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateGigabyteWaterforceNct67xxAndNct668xMappings()
        {
            return SuperIOSensorMappingUtilities.Combine(
                NuvotonNct67xxMappings.CreateGigabyteWaterforceMappings(),
                NuvotonNct668xMappings.CreateGigabyteMappings());
        }

        /// <summary>
        /// Creates ASUS NCT67xx and NCT668x mappings.
        /// </summary>
        /// <returns>The newly created ASUS NCT67xx and NCT668x mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAsusNct67xxAndNct668xMappings()
        {
            return SuperIOSensorMappingUtilities.Combine(
                NuvotonNct67xxMappings.CreateAsusMappings(),
                NuvotonNct668xMappings.CreateAsusMappings());
        }

        /// <summary>
        /// Creates ASUS NCT67xx and NCT668x mappings.
        /// </summary>
        /// <param name="productName">The product name used by the operation.</param>
        /// <returns>The newly created ASUS NCT67xx and NCT668x mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateAsusNct67xxAndNct668xMappings(string productName)
        {
            return SuperIOSensorMappingUtilities.Combine(
                NuvotonNct67xxMappings.CreateAsusMappings(productName),
                NuvotonNct668xMappings.CreateAsusMappings());
        }

        /// <summary>
        /// Creates desktop NCT67xx and NCT668x mappings.
        /// </summary>
        /// <returns>The newly created desktop NCT67xx and NCT668x mappings entries.</returns>
        public static SuperIOSensorMapping[] CreateDesktopNct67xxAndNct668xMappings()
        {
            return SuperIOSensorMappingUtilities.Combine(
                NuvotonNct67xxMappings.CreateDesktopMappings(),
                NuvotonNct668xMappings.CreateDesktopMappings());
        }

        #endregion
    }
}
