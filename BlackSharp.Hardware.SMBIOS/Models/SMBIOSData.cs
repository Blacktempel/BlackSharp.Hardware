// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.SMBIOS.Enums;
using System.Collections.ObjectModel;

namespace BlackSharp.Hardware.SMBIOS.Models
{
    /// <summary>
    /// Provides the SMBIOS data implementation used by the hardware monitoring system.
    /// </summary>
    public sealed class SMBIOSData
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="SMBIOSData"/> class.
        /// </summary>
        /// <param name="version">The version used by the operation.</param>
        /// <param name="dmiRevision">The DMI revision used by the operation.</param>
        /// <param name="used20CallingMethod">The used 20 calling method used by the operation.</param>
        /// <param name="tableData">The table data used by the operation.</param>
        /// <param name="structures">The structures used by the operation.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="tableData"/> is <see langword="null"/>.
        /// </exception>
        internal SMBIOSData(
            SMBIOSVersion version,
            byte dmiRevision,
            bool used20CallingMethod,
            byte[] tableData,
            IReadOnlyList<SMBIOSStructure> structures)
        {
            Version             = version;
            DMIRevision         = dmiRevision;
            Used20CallingMethod = used20CallingMethod;
            _tableData          = Array.AsReadOnly(tableData ?? throw new ArgumentNullException(nameof(tableData)));

            Structures = structures ?? throw new ArgumentNullException(nameof(structures));

            Baseboards       = CreateBaseboards(structures);
            PrimaryBaseboard = FindPrimaryBaseboard(Baseboards);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Stores the shared empty state used across component instances.
        /// </summary>
        public static readonly SMBIOSData Empty = new(SMBIOSVersion.Empty, 0, false, Array.Empty<byte>(), Array.Empty<SMBIOSStructure>());

        private readonly ReadOnlyCollection<byte> _tableData;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the version.
        /// </summary>
        public SMBIOSVersion Version { get; }

        /// <summary>
        /// Gets the DMI revision.
        /// </summary>
        public byte DMIRevision { get; }

        /// <summary>
        /// Gets a value indicating whether d 20 calling method is enabled.
        /// </summary>
        public bool Used20CallingMethod { get; }

        /// <summary>
        /// Gets the table data associated with this instance.
        /// </summary>
        public IReadOnlyList<byte> TableData => _tableData;

        /// <summary>
        /// Gets the structures associated with this instance.
        /// </summary>
        public IReadOnlyList<SMBIOSStructure> Structures { get; }

        /// <summary>
        /// Gets the baseboards associated with this instance.
        /// </summary>
        public IReadOnlyList<SMBIOSBaseboardInformation> Baseboards { get; }

        /// <summary>
        /// Gets the primary baseboard.
        /// </summary>
        public SMBIOSBaseboardInformation PrimaryBaseboard { get; }

        /// <summary>
        /// Gets a value indicating whether the empty condition is present.
        /// </summary>
        public bool IsEmpty => Structures.Count == 0;

        #endregion

        #region Public

        /// <summary>
        /// Processes find structure for the SMBIOS data component.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <returns>The value produced by find structure.</returns>
        public SMBIOSStructure FindStructure(ushort handle)
        {
            foreach (var structure in Structures)
            {
                if (structure.Handle == handle)
                {
                    return structure;
                }
            }

            return null;
        }

        /// <summary>
        /// Retrieves structures.
        /// </summary>
        /// <param name="structureType">The structure type used by the operation.</param>
        /// <returns>The requested structures entries.</returns>
        public IReadOnlyList<SMBIOSStructure> GetStructures(SMBIOSStructureType structureType)
        {
            var result = new List<SMBIOSStructure>();

            foreach (var structure in Structures)
            {
                if (structure.Type == (byte)structureType)
                {
                    result.Add(structure);
                }
            }

            return new ReadOnlyCollection<SMBIOSStructure>(result);
        }

        #endregion

        #region Private

        /// <summary>
        /// Creates baseboards.
        /// </summary>
        /// <param name="structures">The structures used by the operation.</param>
        /// <returns>The newly created baseboards entries.</returns>
        private static IReadOnlyList<SMBIOSBaseboardInformation> CreateBaseboards(IReadOnlyList<SMBIOSStructure> structures)
        {
            var result = new List<SMBIOSBaseboardInformation>();

            foreach (var structure in structures)
            {
                if (structure.Type == (byte)SMBIOSStructureType.BaseboardOrModuleInformation && structure.Length >= 0x08)
                {
                    result.Add(new SMBIOSBaseboardInformation(structure));
                }
            }

            return new ReadOnlyCollection<SMBIOSBaseboardInformation>(result);
        }

        /// <summary>
        /// Processes find primary baseboard for the SMBIOS data component.
        /// </summary>
        /// <param name="baseboards">The baseboards used by the operation.</param>
        /// <returns>The value produced by find primary baseboard.</returns>
        private static SMBIOSBaseboardInformation FindPrimaryBaseboard(IReadOnlyList<SMBIOSBaseboardInformation> baseboards)
        {
            foreach (var baseboard in baseboards)
            {
                if (baseboard.IsHostingBoard)
                {
                    return baseboard;
                }
            }

            return baseboards.Count > 0 ? baseboards[0] : null;
        }

        #endregion
    }
}
