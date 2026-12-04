// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Devices;
using BlackSharp.Hardware.GPU.Models;
using BlackSharp.Hardware.GPU.Sensors.AMD;
using BlackSharp.Hardware.GPU.Sensors.Intel;
using BlackSharp.Hardware.GPU.Sensors.Linux;
using BlackSharp.Hardware.GPU.Sensors.Nvidia;
using BlackSharp.Hardware.GPU.Sensors.Windows;
using System.Runtime.InteropServices;
using PlatformOperatingSystem = BlackSharp.Core.Platform.OperatingSystem;

namespace BlackSharp.Hardware.GPU.Sensors
{
    /// <summary>
    /// Creates GPU sensor reader instances from the available platform data.
    /// </summary>
    internal sealed class GPUSensorReaderFactory : IGPUSensorReaderFactory
    {
        #region Constructor

        /// <summary>
        /// Initializes the platform factory with optional driver-backed telemetry.
        /// </summary>
        /// <param name="device">The optional driver used to supplement platform reads.</param>
        internal GPUSensorReaderFactory(DriverDevice device = null)
        {
            if (device == null)
            {
                return;
            }

            _nvidiaThermalRegisterAccess   = new DriverNvidiaGpuThermalRegisterAccess  (device);
            _nvidiaI2CAccess               = new DriverNvidiaGpuI2CAccess              (device);
            _nvidiaMemoryTemperatureAccess = new DriverNvidiaGpuMemoryTemperatureAccess(device);
            _amdMemoryTemperatureAccess    = new DriverAmdGpuMemoryTemperatureAccess   (device);
            _amdCedarTelemetryAccess       = new DriverAmdCedarGpuTelemetryAccess      (device);
            _intelCometLakeAccess          = new DriverIntelCometLakeGpuAccess         (device);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Supplies driver-backed NVIDIA thermal registers, when available.
        /// </summary>
        private readonly INvidiaGpuThermalRegisterAccess   _nvidiaThermalRegisterAccess;

        /// <summary>
        /// Supplies driver-backed NVIDIA I2C thermal sensors, when available.
        /// </summary>
        private readonly INvidiaGpuI2CAccess               _nvidiaI2CAccess;

        /// <summary>
        /// Supplies driver-backed NVIDIA memory temperatures, when available.
        /// </summary>
        private readonly INvidiaGpuMemoryTemperatureAccess _nvidiaMemoryTemperatureAccess;

        /// <summary>
        /// Supplies driver-backed AMD memory temperatures, when available.
        /// </summary>
        private readonly IAmdGpuMemoryTemperatureAccess    _amdMemoryTemperatureAccess;

        /// <summary>
        /// Supplies driver-backed AMD Cedar telemetry, when available.
        /// </summary>
        private readonly IAmdCedarGpuTelemetryAccess       _amdCedarTelemetryAccess;

        /// <summary>
        /// Supplies driver-backed Intel Comet Lake telemetry, when available.
        /// </summary>
        private readonly IIntelCometLakeGpuAccess          _intelCometLakeAccess;

        #endregion

        #region Public

        /// <summary>
        /// Processes create for the GPU sensor reader component.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <returns>The value produced by create.</returns>
        public static IGPUSensorReader Create(GPUDeviceIdentity identity)
        {
            return Create(identity, null, null, null, null, null);
        }

        /// <summary>
        /// Processes create for the GPU sensor reader component.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="nvidiaThermalRegisterAccess">The NVIDIA thermal register access used by the operation.</param>
        /// <returns>The value produced by create.</returns>
        public static IGPUSensorReader Create(
            GPUDeviceIdentity identity,
            INvidiaGpuThermalRegisterAccess nvidiaThermalRegisterAccess)
        {
            return Create(identity, nvidiaThermalRegisterAccess, null, null, null, null);
        }

        /// <summary>
        /// Processes create for the GPU sensor reader component.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="nvidiaThermalRegisterAccess">The NVIDIA thermal register access used by the operation.</param>
        /// <param name="nvidiaI2CAccess">The NVIDIA I2C access used by the operation.</param>
        /// <returns>The value produced by create.</returns>
        public static IGPUSensorReader Create(
            GPUDeviceIdentity identity,
            INvidiaGpuThermalRegisterAccess nvidiaThermalRegisterAccess,
            INvidiaGpuI2CAccess nvidiaI2CAccess)
        {
            return Create(identity, nvidiaThermalRegisterAccess, nvidiaI2CAccess, null, null, null);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Processes create for the GPU sensor reader component.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="nvidiaThermalRegisterAccess">The NVIDIA thermal register access used by the operation.</param>
        /// <param name="nvidiaI2CAccess">The NVIDIA I2C access used by the operation.</param>
        /// <param name="nvidiaMemoryTemperatureAccess">
        /// The NVIDIA memory temperature access used by the operation.
        /// </param>
        /// <param name="amdMemoryTemperatureAccess">The AMD memory temperature access used by the operation.</param>
        /// <param name="amdCedarTelemetryAccess">The AMD Cedar register telemetry source, if available.</param>
        /// <param name="intelCometLakeAccess">The Intel Comet Lake register telemetry source, if available.</param>
        /// <param name="platformReaderFactory">The platform reader factory, or <see langword="null"/> to create native readers.</param>
        /// <returns>The value produced by create.</returns>
        internal static IGPUSensorReader Create(
            GPUDeviceIdentity identity,
            INvidiaGpuThermalRegisterAccess nvidiaThermalRegisterAccess,
            INvidiaGpuI2CAccess nvidiaI2CAccess,
            INvidiaGpuMemoryTemperatureAccess nvidiaMemoryTemperatureAccess,
            IAmdGpuMemoryTemperatureAccess amdMemoryTemperatureAccess,
            IAmdCedarGpuTelemetryAccess amdCedarTelemetryAccess,
            IIntelCometLakeGpuAccess intelCometLakeAccess = null,
            IGPUPlatformReaderFactory platformReaderFactory = null)
        {
            return new CompositeGPUSensorReader(
                CreateReaders(
                        identity,
                        nvidiaThermalRegisterAccess,
                        nvidiaI2CAccess,
                        nvidiaMemoryTemperatureAccess,
                        amdMemoryTemperatureAccess,
                        amdCedarTelemetryAccess,
                        GetCurrentPlatform(),
                        intelCometLakeAccess,
                        platformReaderFactory)
                    .ToArray());
        }

        /// <summary>
        /// Creates readers.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="nvidiaThermalRegisterAccess">The NVIDIA thermal register access used by the operation.</param>
        /// <param name="nvidiaI2CAccess">The NVIDIA I2C access used by the operation.</param>
        /// <param name="platform">The platform used by the operation.</param>
        /// <param name="platformReaderFactory">The platform reader factory, or <see langword="null"/> to create native readers.</param>
        /// <returns>The newly created readers entries.</returns>
        internal static IReadOnlyList<IGPUSensorReader> CreateReaders(
            GPUDeviceIdentity identity,
            INvidiaGpuThermalRegisterAccess nvidiaThermalRegisterAccess,
            INvidiaGpuI2CAccess nvidiaI2CAccess,
            OSPlatform platform,
            IGPUPlatformReaderFactory platformReaderFactory = null)
        {
            return CreateReaders(identity, nvidiaThermalRegisterAccess, nvidiaI2CAccess,
                null, null, null, platform, null, platformReaderFactory);
        }

        /// <summary>
        /// Creates readers.
        /// </summary>
        /// <param name="identity">The identity used by the operation.</param>
        /// <param name="nvidiaThermalRegisterAccess">The NVIDIA thermal register access used by the operation.</param>
        /// <param name="nvidiaI2CAccess">The NVIDIA I2C access used by the operation.</param>
        /// <param name="nvidiaMemoryTemperatureAccess">
        /// The NVIDIA memory temperature access used by the operation.
        /// </param>
        /// <param name="amdMemoryTemperatureAccess">The AMD memory temperature access used by the operation.</param>
        /// <param name="amdCedarTelemetryAccess">The AMD Cedar register telemetry source, if available.</param>
        /// <param name="platform">The platform used by the operation.</param>
        /// <param name="intelCometLakeAccess">The Intel Comet Lake register telemetry source, if available.</param>
        /// <param name="platformReaderFactory">The platform reader factory, or <see langword="null"/> to create native readers.</param>
        /// <returns>The newly created readers entries.</returns>
        internal static IReadOnlyList<IGPUSensorReader> CreateReaders(
            GPUDeviceIdentity identity,
            INvidiaGpuThermalRegisterAccess nvidiaThermalRegisterAccess,
            INvidiaGpuI2CAccess nvidiaI2CAccess,
            INvidiaGpuMemoryTemperatureAccess nvidiaMemoryTemperatureAccess,
            IAmdGpuMemoryTemperatureAccess amdMemoryTemperatureAccess,
            IAmdCedarGpuTelemetryAccess amdCedarTelemetryAccess,
            OSPlatform platform,
            IIntelCometLakeGpuAccess intelCometLakeAccess = null,
            IGPUPlatformReaderFactory platformReaderFactory = null)
        {
            var readers = new List<IGPUSensorReader>();

            var isWindows = platform == OSPlatform.Windows;
            var isLinux   = platform == OSPlatform.Linux;

            // Compose readers by vendor and operating system; multiple readers may contribute complementary sensor families.
            switch (GPUValueDecoder.GetVendor(identity.VendorID))
            {
                case GPUVendor.NVIDIA:
                {
                    if (isWindows || (isLinux && nvidiaI2CAccess != null))
                    {
                        readers.Add(CreatePlatformReader(GPUPlatformReaderKind.Nvidia, identity, platformReaderFactory, nvidiaI2CAccess));
                    }

                    if ((isWindows || isLinux)
                     && nvidiaThermalRegisterAccess != null)
                    {
                        readers.Add(new NvidiaGpuThermalRegisterReader(identity, nvidiaThermalRegisterAccess));
                    }

                    if ((isWindows || isLinux)
                     && nvidiaMemoryTemperatureAccess != null)
                    {
                        readers.Add(new NvidiaGpuMemoryTemperatureReader(identity, nvidiaMemoryTemperatureAccess));
                    }

                    if (isWindows || isLinux)
                    {
                        readers.Add(CreatePlatformReader(GPUPlatformReaderKind.NvidiaManagement, identity, platformReaderFactory));
                    }

                    if (isLinux)
                    {
                        readers.Add(CreatePlatformReader(GPUPlatformReaderKind.Hwmon, identity, platformReaderFactory));
                    }
                } break;
                case GPUVendor.AMD:
                {
                    if (isWindows)
                    {
                        readers.Add(CreatePlatformReader(GPUPlatformReaderKind.Amd, identity, platformReaderFactory));
                    }
                    else if (isLinux)
                    {
                        readers.Add(CreatePlatformReader(GPUPlatformReaderKind.Hwmon, identity, platformReaderFactory));
                    }

                    if ((isWindows || isLinux)
                     && amdMemoryTemperatureAccess != null)
                    {
                        readers.Add(new AmdGpuMemoryTemperatureReader(identity, amdMemoryTemperatureAccess));
                    }

                    if ((isWindows || isLinux)
                     && amdCedarTelemetryAccess != null
                     && identity.DeviceID == AmdCedarGpuTelemetryReader.CedarRadeonDeviceID
                     && identity.PciAddress != null)
                    {
                        readers.Add(new AmdCedarGpuTelemetryReader(identity.PciAddress, amdCedarTelemetryAccess));
                    }
                } break;
                case GPUVendor.Intel:
                {
                    if (isWindows)
                    {
                        readers.Add(CreatePlatformReader(GPUPlatformReaderKind.Intel                , identity, platformReaderFactory));
                        readers.Add(CreatePlatformReader(GPUPlatformReaderKind.IntelSystemManagement, identity, platformReaderFactory));
                    }
                    else if (isLinux)
                    {
                        readers.Add(CreatePlatformReader(GPUPlatformReaderKind.Hwmon, identity, platformReaderFactory));
                    }

                    if (isWindows || isLinux)
                    {
                        var cometLakeReader = IntelCometLakeGpuSensorReader.Create(identity, intelCometLakeAccess);

                        if (cometLakeReader != null)
                        {
                            readers.Add(cometLakeReader);
                        }
                    }
                } break;
            }

            if (isWindows)
            {
                // Bind the Windows counter reader to the enumerated adapter identity.
                readers.Add(CreatePlatformReader(GPUPlatformReaderKind.Windows, identity, platformReaderFactory));
            }

            return readers;
        }

        #endregion

        #region Private

        /// <inheritdoc/>
        IGPUSensorReader IGPUSensorReaderFactory.Create(GPUDeviceIdentity identity)
        {
            return Create(
                identity,
                _nvidiaThermalRegisterAccess,
                _nvidiaI2CAccess,
                _nvidiaMemoryTemperatureAccess,
                _amdMemoryTemperatureAccess,
                _amdCedarTelemetryAccess,
                _intelCometLakeAccess);
        }

        /// <summary>
        /// Instantiates a selected platform reader through the supplied factory or the native constructor.
        /// </summary>
        /// <param name="kind">The selected platform source.</param>
        /// <param name="identity">The adapter to read.</param>
        /// <param name="factory">The alternative platform factory, if supplied.</param>
        /// <param name="nvidiaI2CAccess">The optional I2C access for the NVAPI reader.</param>
        /// <returns>The reader for the selected source.</returns>
        private static IGPUSensorReader CreatePlatformReader(
            GPUPlatformReaderKind kind,
            GPUDeviceIdentity identity,
            IGPUPlatformReaderFactory factory,
            INvidiaGpuI2CAccess nvidiaI2CAccess = null)
        {
            if (factory != null)
            {
                return factory.Create(kind, identity, nvidiaI2CAccess);
            }

            return kind switch
            {
                GPUPlatformReaderKind.Amd                   => new AmdGPUSensorReader(identity),
                GPUPlatformReaderKind.Hwmon                 => new LinuxGpuHwmonSensorReader(identity),
                GPUPlatformReaderKind.Intel                 => new IntelGPUSensorReader(identity),
                GPUPlatformReaderKind.IntelSystemManagement => new IntelGpuSystemManagementSensorReader(identity),
                GPUPlatformReaderKind.Nvidia                => new NvidiaGPUSensorReader(identity, nvidiaI2CAccess),
                GPUPlatformReaderKind.NvidiaManagement      => new NvidiaManagementLibrarySensorReader(identity),
                GPUPlatformReaderKind.Windows               => new WindowsGPUSensorReader(identity),
                _                                           => throw new ArgumentOutOfRangeException(nameof(kind)),
            };
        }

        /// <summary>
        /// Retrieves current platform.
        /// </summary>
        /// <returns>The requested current platform.</returns>
        private static OSPlatform GetCurrentPlatform()
        {
            if (PlatformOperatingSystem.IsWindows())
            {
                return OSPlatform.Windows;
            }

            if (PlatformOperatingSystem.IsLinux())
            {
                return OSPlatform.Linux;
            }

            return OSPlatform.Create("UNKNOWN");
        }

        #endregion
    }
}
