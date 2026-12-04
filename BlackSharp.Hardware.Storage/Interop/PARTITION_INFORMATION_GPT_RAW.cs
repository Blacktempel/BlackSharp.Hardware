// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Utilities;
using System.Text;

namespace BlackSharp.Hardware.Storage.Interop
{
    /// <summary>
    /// Represents PARTITION INFORMATION GPT RAW data exchanged with the underlying platform.
    /// </summary>
    public unsafe struct PARTITION_INFORMATION_GPT_RAW
    {
        #region Fields

        /// <summary>
        /// Carries the partition type value exchanged with the native API.
        /// </summary>
        public Guid PartitionType;

        /// <summary>
        /// Carries the partition ID value exchanged with the native API.
        /// </summary>
        public Guid PartitionID;

        /// <summary>
        /// Carries the attributes value exchanged with the native API.
        /// </summary>
        public ulong Attributes;

        /// <summary>
        /// Carries the name value exchanged with the native API.
        /// </summary>
        public fixed byte Name[72];

        #endregion

        #region Properties

        /// <summary>
        /// Gets the name str.
        /// </summary>
        public string NameStr
        {
            get
            {
                fixed (byte* ptr = Name)
                {
                    return StringUtilities.TrimNullPadding(Encoding.Unicode.GetString(ptr, 72));
                }
            }
        }

        #endregion
    }
}
