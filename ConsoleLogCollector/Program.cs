// SPDX-License-Identifier: MPL-2.0

namespace ConsoleLogCollector
{
    /// <summary>
    /// Provides the program implementation used by the hardware monitoring system.
    /// </summary>
    internal class Program
    {
        #region Private

        /// <summary>
        /// Processes main for the program component.
        /// </summary>
        private static void Main()
        {
            HardwareReportCollector.Run();

            Console.WriteLine("Press enter to exit...");

            Console.ReadLine();
        }

        #endregion
    }
}
