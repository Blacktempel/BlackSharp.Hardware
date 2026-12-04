// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.GPU.Interop;
using BlackSharp.Hardware.GPU.Interop.AMD;
using BlackSharp.Hardware.GPU.Interop.Intel;
using System.Reflection;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.GPU.Tests.Interop
{
    /// <summary>
    /// Prevents optional vendor DLLs from being resolved from the application, CWD or PATH.
    /// </summary>
    [TestClass]
    public sealed class WindowsGpuLibraryLoaderTests
    {
        #region Public

        /// <summary>
        /// Verifies that every static vendor import restricts its library search to System32.
        /// </summary>
        [TestMethod]
        public void StaticVendorImportsRestrictTheirSearchToSystem32()
        {
            // Arrange
            var types = new[]
            {
                typeof(AmdDisplayLibrary32NativeMethods),
                typeof(AmdDisplayLibrary64NativeMethods),
                typeof(IntelGpuControlNativeMethods),
                typeof(IntelGpuSystemManagementNativeMethods),
            };

            foreach (var type in types)
            {
                // Act
                var imports = type.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                    .Where(method => method.GetCustomAttribute<DllImportAttribute>() != null)
                    .ToArray();

                // Assert
                Assert.IsTrue(imports.Length > 0, type.Name);

                foreach (var import in imports)
                {
                    // Act
                    var search = import.GetCustomAttribute<DefaultDllImportSearchPathsAttribute>();

                    // Assert
                    Assert.IsNotNull(search, type.Name + "." + import.Name);

                    Assert.AreEqual(DllImportSearchPath.System32, search.Paths, type.Name + "." + import.Name);
                }
            }
        }

        /// <summary>
        /// Verifies that the explicit loader rejects names that could trigger an uncontrolled library search.
        /// </summary>
        [TestMethod]
        public void ExplicitLoaderRejectsUnqualifiedAndDriveRelativeNames()
        {
            // Arrange
            var libraryNames = new[]
            {
                "nvapi64.dll",
                "nvml.dll",
                "C:nvml.dll",
            };

            foreach (var libraryName in libraryNames)
            {
                // Act
                var libraryHandle = WindowsGpuLibraryLoader.Load(libraryName);

                // Assert
                Assert.AreEqual(IntPtr.Zero, libraryHandle, libraryName);
            }
        }

        #endregion
    }
}
