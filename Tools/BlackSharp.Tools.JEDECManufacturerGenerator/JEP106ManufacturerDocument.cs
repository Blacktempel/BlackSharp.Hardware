// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Tools.JEDECManufacturerGenerator
{
    /// <summary>
    /// Provides the JEP106 manufacturer document implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class JEP106ManufacturerDocument
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="JEP106ManufacturerDocument"/> class.
        /// </summary>
        /// <param name="documentID">The document identifier.</param>
        /// <param name="revision">The revision used by the operation.</param>
        /// <param name="entries">The entries used by the operation.</param>
        public JEP106ManufacturerDocument(
            string documentID,
            string revision,
            IReadOnlyList<JEP106ManufacturerEntry> entries)
        {
            DocumentID = documentID;
            Revision   = revision;
            Entries    = entries;
        }

        #endregion

        #region Properties

        /// <summary>
        /// Gets the document identifier.
        /// </summary>
        public string DocumentID { get; }

        /// <summary>
        /// Gets the revision.
        /// </summary>
        public string Revision { get; }

        /// <summary>
        /// Gets the revision suffix.
        /// </summary>
        public string RevisionSuffix => string.IsNullOrWhiteSpace(Revision)
            ? string.Empty
            : " - " + Revision;

        /// <summary>
        /// Gets the entries associated with this instance.
        /// </summary>
        public IReadOnlyList<JEP106ManufacturerEntry> Entries { get; }

        #endregion
    }
}
