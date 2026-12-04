// SPDX-License-Identifier: MPL-2.0

namespace ConsoleLogCollector.Tests
{
    /// <summary>
    /// Supplies fixed report content and records the calls used to collect it.
    /// </summary>
    internal sealed class ConsoleHardwareReportSessionFixture : IHardwareReportSession
    {
        #region Properties

        /// <summary>
        /// Gets the operations performed on this session.
        /// </summary>
        internal List<string> Calls { get; } = new();

        /// <summary>
        /// Gets or sets the operation that should fail.
        /// </summary>
        internal string FailingOperation { get; set; }

        /// <summary>
        /// Gets or sets the prebuilt diagnostic report to return.
        /// </summary>
        internal string Report { get; set; }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Open()
        {
            Record(nameof(Open));
        }

        /// <inheritdoc/>
        public void Refresh()
        {
            Record(nameof(Refresh));
        }

        /// <inheritdoc/>
        public string GetReport()
        {
            Record(nameof(GetReport));

            return Report;
        }

        /// <inheritdoc/>
        public void Dispose()
        {
            Record(nameof(Dispose));
        }

        #endregion

        #region Private

        /// <summary>
        /// Records the call and throws the configured failure for the matching operation.
        /// </summary>
        /// <param name="operation">The operation called by the collector.</param>
        private void Record(string operation)
        {
            Calls.Add(operation);

            if (operation == FailingOperation)
            {
                throw new InvalidOperationException($"Synthetic {operation} failure.");
            }
        }

        #endregion
    }
}
