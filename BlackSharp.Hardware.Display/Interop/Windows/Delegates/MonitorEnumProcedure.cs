// SPDX-License-Identifier: MPL-2.0

namespace BlackSharp.Hardware.Display.Interop.Windows.Delegates
{
    /// <summary>
    /// Represents the callback used to process monitor enum.
    /// </summary>
    /// <param name="monitor">The monitor used by the operation.</param>
    /// <param name="deviceContext">The device context involved in the operation.</param>
    /// <param name="monitorRectangle">The monitor rectangle used by the operation.</param>
    /// <param name="data">The raw data to process.</param>
    /// <returns>
    /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
    /// </returns>
    internal delegate bool MonitorEnumProcedure(
        IntPtr monitor,
        IntPtr deviceContext,
        IntPtr monitorRectangle,
        IntPtr data);
}
