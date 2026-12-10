// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Extensions;
using BlackSharp.Hardware.Storage.Constants;
using BlackSharp.Hardware.Storage.Devices;
using BlackSharp.Hardware.Storage.Interop;
using BlackSharp.Hardware.Storage.Probes;
using Microsoft.Win32.SafeHandles;
using System.Runtime.InteropServices;
using System.Text;

namespace BlackSharp.Hardware.Storage.Tests.Probes
{
    /// <summary>
    /// Verifies the behavior of storage USB and csmi probe.
    /// </summary>
    [TestClass]
    public sealed class StorageUsbAndCsmiProbeTests
    {
        #region Public

        /// <summary>
        /// Verifies that USB bridge classifier maps protocols and USB class.
        /// </summary>
        [TestMethod]
        public void UsbBridgeClassifierMapsProtocolsAndUsbClass()
        {
            // Arrange
            var uasp     = CreateUsbDevice(VendorIDConstants.JMicron, 1, "UASPStor"  );
            var bot      = CreateUsbDevice(VendorIDConstants.Realtek, 1, "USBSTOR "  );
            var asus     = CreateUsbDevice(VendorIDConstants.Asmedia, 1, "ASUSstpt"  );
            var usbClass = CreateUsbDevice(0                        , 0, string.Empty);

            usbClass.Controller.Class = "USB";

            UsbBridgeClassifier.Apply(uasp);
            UsbBridgeClassifier.Apply(bot);
            UsbBridgeClassifier.Apply(asus);
            UsbBridgeClassifier.Apply(usbClass);

            // Act
            UsbBridgeClassifier.Apply(null);

            // Assert
            Assert.IsTrue(uasp.Usb.IsMassStorageLike);

            Assert.AreEqual("UASP"   , uasp.Usb.MassStorageProtocolName);
            Assert.AreEqual("JMicron", uasp.Usb.BridgeFamily           );
            Assert.AreEqual("BOT"    , bot.Usb.MassStorageProtocolName );
            Assert.AreEqual("ASUS"   , asus.Usb.MassStorageProtocolName);

            Assert.IsTrue(usbClass.Usb.IsMassStorageLike);
        }

        /// <summary>
        /// Verifies that USB bridge classifier maps all known vendor families.
        /// </summary>
        [TestMethod]
        public void UsbBridgeClassifierMapsAllKnownVendorFamilies()
        {
            // Arrange
            var mappings = new Dictionary<ushort, string>
            {
                [VendorIDConstants.Asmedia]  = "ASMedia",
                [VendorIDConstants.Realtek]  = "Realtek",
                [VendorIDConstants.JMicron]  = "JMicron",
                [VendorIDConstants.Samsung]  = "Samsung",
                [VendorIDConstants.Buffalo]  = "Buffalo",
                [VendorIDConstants.IoData]   = "I-O DATA",
                [VendorIDConstants.Sunplus]  = "Sunplus",
                [VendorIDConstants.Logitec]  = "Logitec",
                [VendorIDConstants.Initio]   = "Initio",
                [VendorIDConstants.Cypress]  = "Cypress",
                [VendorIDConstants.Oxford]   = "Oxford",
                [VendorIDConstants.Prolific] = "Prolific",
                [VendorIDConstants.Genesys]  = "Genesys",
            };

            // Act and assert
            foreach (var mapping in mappings)
            {
                var device = CreateUsbDevice(mapping.Key, 1, string.Empty);

                UsbBridgeClassifier.Apply(device);

                Assert.AreEqual(mapping.Value, device.Usb.BridgeFamily);
                Assert.AreEqual(mapping.Value, device.VendorName      );
            }

            var owc = CreateUsbDevice(
                VendorIDConstants.OtherWorldComputing,
                UsbNvmeBridgeProductIDConstants.OtherWorldComputingExpress1M2,
                string.Empty);

            UsbBridgeClassifier.Apply(owc);

            Assert.AreEqual("ASMedia", owc.Usb.BridgeFamily);

            var preserved = CreateUsbDevice(VendorIDConstants.JMicron, 1, string.Empty);

            preserved.VendorName = "Enclosure Vendor";

            UsbBridgeClassifier.Apply(preserved);

            Assert.AreEqual("Enclosure Vendor", preserved.VendorName);
        }

        /// <summary>
        /// Verifies that USB sat capability recognizes families and rejects NVMe candidates.
        /// </summary>
        [TestMethod]
        public void UsbSatCapabilityRecognizesFamiliesAndRejectsNvmeCandidates()
        {
            // Arrange
            string[] families =
            {
                "ASMedia", "JMicron", "Realtek", "Buffalo", "I-O DATA",
                "Sunplus", "Logitec", "Initio", "Cypress", "Oxford",
                "Prolific", "Genesys",
            };

            // Act and assert
            foreach (var family in families)
            {
                var device = new StorageDevice();

                device.Usb.BridgeFamily = family;

                Assert.IsTrue(UsbBridgeClassifier.IsUsbSatCapableBridge(device), family);
            }

            var serviceOnly = new StorageDevice();

            serviceOnly.Controller.Service = "USBSTOR";

            Assert.IsTrue(UsbBridgeClassifier.IsUsbSatCapableBridge(serviceOnly));

            var nvme = CreateUsbDevice(VendorIDConstants.JMicron, UsbNvmeBridgeProductIDConstants.JMicronJms583, "UASPStor");

            UsbBridgeClassifier.Apply(nvme);

            Assert.IsFalse(UsbBridgeClassifier.IsUsbSatCapableBridge(nvme));
            Assert.IsFalse(UsbBridgeClassifier.IsUsbSatCapableBridge(null));
        }

        /// <summary>
        /// Verifies that USB NVMe candidate recognizes services IDs and text markers.
        /// </summary>
        [TestMethod]
        public void UsbNvmeCandidateRecognizesServicesIdsAndTextMarkers()
        {
            // Arrange
            var samsungService = CreateUsbDevice(0, 0, "secnvme");
            var asmedia        = CreateUsbDevice(VendorIDConstants.Asmedia, UsbNvmeBridgeProductIDConstants.AsmediaAsm2364, string.Empty);
            var realtek        = CreateUsbDevice(VendorIDConstants.Realtek, UsbNvmeBridgeProductIDConstants.RealtekRtl9221, string.Empty);
            var jmicron        = CreateUsbDevice(VendorIDConstants.JMicron, UsbNvmeBridgeProductIDConstants.JMicronJms586, string.Empty);

            // Act
            var owc = CreateUsbDevice(
                VendorIDConstants.OtherWorldComputing,
                UsbNvmeBridgeProductIDConstants.OtherWorldComputingExpress1M2,
                string.Empty);
            var marker = new StorageDevice { DeviceDescription = "RTL9210 NVMe enclosure" };

            // Assert
            Assert.IsTrue(UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(samsungService));
            Assert.IsTrue(UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(asmedia));
            Assert.IsTrue(UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(realtek));
            Assert.IsTrue(UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(jmicron));
            Assert.IsTrue(UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(owc));
            Assert.IsTrue(UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(marker));

            Assert.IsFalse(UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(new StorageDevice()));
            Assert.IsFalse(UsbNvmeSetupModeDetector.IsUsbNvmeCandidate(null));
        }

        /// <summary>
        /// Verifies that USB NVMe setup mode maps every supported backend.
        /// </summary>
        [TestMethod]
        public void UsbNvmeSetupModeMapsEverySupportedBackend()
        {
            // Arrange
            var samsungService = CreateUsbDevice(0, 0, "secnvme");
            var jmicron        = CreateUsbDevice(VendorIDConstants.JMicron, UsbNvmeBridgeProductIDConstants.JMicronJms583, "UASPStor");
            var realtek        = CreateUsbDevice(VendorIDConstants.Realtek, UsbNvmeBridgeProductIDConstants.RealtekRtl9210, "UASPStor");
            var asmedia        = CreateUsbDevice(VendorIDConstants.Asmedia, UsbNvmeBridgeProductIDConstants.AsmediaAsm2362, "UASPStor");
            var samsung        = CreateUsbDevice(VendorIDConstants.Samsung, 1, "UASPStor");

            samsung.ProductName = "Samsung NVMe enclosure";

            var standard = new StorageDevice { ProductName = "Generic NVMe enclosure" };

            standard.Controller.Service = "UASPStor";

            var unrelated = new StorageDevice();

            unrelated.Usb.NvmeSetupMode = "old";

            UsbNvmeSetupModeDetector.Apply(samsungService);
            UsbNvmeSetupModeDetector.Apply(jmicron);
            UsbNvmeSetupModeDetector.Apply(realtek);
            UsbNvmeSetupModeDetector.Apply(asmedia);
            UsbNvmeSetupModeDetector.Apply(samsung);
            UsbNvmeSetupModeDetector.Apply(standard);
            UsbNvmeSetupModeDetector.Apply(unrelated);

            // Act
            UsbNvmeSetupModeDetector.Apply(null);

            // Assert
            Assert.AreEqual("SamsungVendorScsi"   , samsungService.Usb.NvmeSetupMode);
            Assert.AreEqual("Samsung"             , samsungService.Usb.BridgeFamily );
            Assert.AreEqual("JMicronPassThrough"  , jmicron.Usb.NvmeSetupMode       );
            Assert.AreEqual("RealtekPassThrough"  , realtek.Usb.NvmeSetupMode       );
            Assert.AreEqual("ASMediaPassThrough"  , asmedia.Usb.NvmeSetupMode       );
            Assert.AreEqual("SamsungVendorScsi"   , samsung.Usb.NvmeSetupMode       );
            Assert.AreEqual("StandardStorageQuery", standard.Usb.NvmeSetupMode      );
            Assert.AreEqual(string.Empty          , unrelated.Usb.NvmeSetupMode     );
        }

        /// <summary>
        /// Verifies that USB inquiry heuristics fix JMicron product and build controller kind.
        /// </summary>
        [TestMethod]
        public void UsbInquiryHeuristicsFixJMicronProductAndBuildControllerKind()
        {
            // Arrange
            var device = new StorageDevice
            {
                ProductName = "JMicron JMB3XX",
                VendorName  = "Standard vendor",
            };

            device.Controller.HardwareID       = new string('A', 19) + "58";
            device.Usb.BridgeFamily            = "JMicron";
            device.Usb.MassStorageProtocolName = "UASP";

            // Act
            UsbBridgeClassifier.ApplyInquiryHeuristics(device);

            // Assert
            Assert.AreEqual("JMicron"         , device.VendorName     );
            Assert.AreEqual("JMicron JMB358"  , device.ProductName    );
            Assert.AreEqual("USB UASP JMicron", device.Controller.Kind);

            var generic = new StorageDevice();

            UsbBridgeClassifier.ApplyInquiryHeuristics(generic);

            Assert.AreEqual("USB", generic.Controller.Kind);

            UsbBridgeClassifier.ApplyInquiryHeuristics(null);
        }

        /// <summary>
        /// Verifies that csmi apply helpers decode ATA SMART and phy metadata.
        /// </summary>
        [TestMethod]
        public void CsmiApplyHelpersDecodeAtaSmartAndPhyMetadata()
        {
            // Arrange
            var identify = StorageTestData.CreateAtaIdentify("CSMI-SN", "C1", "CSMI SATA SSD");
            var device   = new StorageDevice { DisplayName = "Unknown Disk" };

            CsmiProbe.ApplyAtaIdentify(device, identify     );
            CsmiProbe.ApplyAtaIdentify(device, new byte[511]);

            // Act
            CsmiProbe.ApplyAtaIdentify(device, null         );

            // Assert
            Assert.AreEqual("CSMI SATA SSD", device.ProductName    );
            Assert.AreEqual("CSMI-SN"      , device.SerialNumber   );
            Assert.AreEqual("C1"           , device.ProductRevision);

            var smart      = StorageTestData.CreateSmartDataPage(0xC2, 38);
            var thresholds = StorageTestData.CreateThresholdPage(0xC2, 45);
            var parsed     = CsmiProbe.ParseSmartPages(smart, thresholds);

            Assert.AreEqual(1        , parsed.Count                                        );
            Assert.AreEqual((ulong)38, parsed[0].RawValue                                  );
            Assert.AreEqual((byte)45 , parsed[0].ThresholdValue                            );
            Assert.AreEqual(0        , CsmiProbe.ParseSmartPages(new byte[361], null).Count);

            var phy = CreatePhy(CsmiProbe.CsmiProtocolSata, 0x0A);

            Assert.IsTrue(CsmiProbe.IsAtaCapablePhy(phy));

            phy.Attached.bTargetPortProtocol = CsmiProbe.CsmiProtocolStp;

            Assert.IsTrue(CsmiProbe.IsAtaCapablePhy(phy));

            phy.Attached.bTargetPortProtocol = 0;

            Assert.IsFalse(CsmiProbe.IsAtaCapablePhy(phy));

            phy = CreatePhy(CsmiProbe.CsmiProtocolSata, 0x0B);

            CsmiProbe.ApplyPhyInfo(device, phy);

            Assert.AreEqual((byte)3           , device.Csmi.PortIdentifier        );
            Assert.AreEqual((byte)4           , device.Csmi.AttachedPhyIdentifier );
            Assert.AreEqual("12.0 Gbps"       , device.Csmi.NegotiatedLinkRateName);
            Assert.AreEqual("0102030405060708", device.Csmi.AttachedSasAddress    );

            CsmiProbe.ApplyPhyInfo(null, phy);
        }

        /// <summary>
        /// Verifies that csmi driver and topology queries use miniport responses.
        /// </summary>
        [TestMethod]
        public void CsmiDriverAndTopologyQueriesUseMiniportResponses()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = HandleCsmiDriverAndTopology,
            };

            var device = new StorageDevice { DevicePath = @"\\.\PhysicalDrive4" };

            device.Controller.Name = string.Empty;

            // Act and assert
            Assert.IsTrue(CsmiProbe.TryPopulateDriverInfo(device, io));

            Assert.AreEqual("csmi-test"       , device.Controller.Service);
            Assert.AreEqual("CSMI test driver", device.Controller.Name   );
            Assert.AreEqual("CSMI"            , device.Controller.Kind   );
            Assert.AreEqual("2.7"             , device.ProductRevision   );

            device.Scsi.PortNumber = 5;

            Assert.IsTrue(CsmiProbe.TryPopulateTopologyData(device, io));

            Assert.AreEqual(@"\\.\SCSI5:"           , io.LastOpenedPath                 );
            Assert.AreEqual(1                       , device.Csmi.PhyCount              );
            Assert.AreEqual(StorageTransportKind.Ata, device.TransportKind              );
            Assert.AreEqual("6.0 Gbps"              , device.Csmi.NegotiatedLinkRateName);
        }

        /// <summary>
        /// Verifies that csmi ATA probe reads identify SMART and threshold data.
        /// </summary>
        [TestMethod]
        public void CsmiAtaProbeReadsIdentifySmartAndThresholdData()
        {
            // Arrange
            var io = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = HandleCsmiAta,
            };

            var device = new StorageDevice();

            device.Scsi.PortNumber = 2;

            // Act and assert
            Assert.IsTrue(CsmiProbe.TryPopulateAtaData(device, io));

            Assert.AreEqual(@"\\.\SCSI2:"  , io.LastOpenedPath  );
            Assert.AreEqual("CSMI SATA SSD", device.ProductName );
            Assert.AreEqual("CSMI-SN"      , device.SerialNumber);

            Assert.IsTrue(device.SupportsSmart);

            Assert.AreEqual((ulong)99, device.SmartAttributes.Single().RawValue      );
            Assert.AreEqual((byte)20 , device.SmartAttributes.Single().ThresholdValue);
            Assert.AreEqual("CSMI"   , device.Controller.Kind                        );
        }

        /// <summary>
        /// Verifies the FIS features and payload directions were sent during SMART ENABLE recovery.
        /// Checks the recovered attribute and threshold.
        /// </summary>
        [TestMethod]
        public void CsmiAtaProbeEnablesSmartWithNoDataTransfer()
        {
            // Arrange
            const uint StpPassThrough = 25;
            const uint PioDataIn      = 0x11;
            const uint PioNonData     = 0x14;
            const byte SmartReadData  = 0xD0;
            const byte SmartEnable    = 0xD8;

            var requests      = new List<CSMI_SAS_STP_PASSTHRU>();
            bool smartEnabled = false;
            var device        = new StorageDevice();
            var io            = new StorageProbeTestIoControl();

            device.Scsi.PortNumber = 2;

            io.ScsiMiniportHandler = (
                SafeFileHandle handle,
                byte[] request,
                byte[] response,
                out int bytesReturned) =>
            {
                var header = MarshalExtensions.FromBytes<SRB_IO_CONTROL>(request);

                if (header.ControlCode == StpPassThrough)
                {
                    var parameters = MarshalExtensions.FromBytes<CSMI_SAS_STP_PASSTHRU_BUFFER>(request).Parameters;
                    var feature    = parameters.bCommandFIS[3];

                    requests.Add(parameters);

                    if (feature == SmartEnable)
                    {
                        smartEnabled  = true;
                        bytesReturned = response.Length;

                        return true;
                    }

                    if (!smartEnabled && feature == SmartReadData)
                    {
                        bytesReturned = 0;

                        return false;
                    }
                }

                return HandleCsmiAta(handle, request, response, out bytesReturned);
            };

            // Act
            bool succeeded = CsmiProbe.TryPopulateAtaData(device, io);

            // Assert
            Assert.IsTrue(succeeded);
            Assert.IsTrue(device.SupportsSmart);

            CollectionAssert.AreEqual(new byte[] { 0xEC, 0xB0, 0xB0, 0xB0, 0xB0 },
                requests.Select(request => request.bCommandFIS[2]).ToArray());
            CollectionAssert.AreEqual(new byte[] { 0x00, SmartReadData, SmartEnable, SmartReadData, 0xD1 },
                requests.Select(request => request.bCommandFIS[3]).ToArray());
            CollectionAssert.AreEqual(new uint[] { PioDataIn, PioDataIn, PioNonData, PioDataIn, PioDataIn },
                requests.Select(request => request.uFlags).ToArray());
            CollectionAssert.AreEqual(new uint[] { 512, 512, 0, 512, 512 },
                requests.Select(request => request.uDataLength).ToArray());

            Assert.AreEqual(99ul    , device.SmartAttributes.Single().RawValue      );
            Assert.AreEqual((byte)20, device.SmartAttributes.Single().ThresholdValue);
        }

        /// <summary>
        /// Verifies that csmi probe rejects invalid inputs and non ATA phys.
        /// </summary>
        [TestMethod]
        public void CsmiProbeRejectsInvalidInputsAndNonAtaPhys()
        {
            // Arrange
            var failedOpen = new StorageProbeTestIoControl { OpenDeviceSucceeds = false };

            var device = new StorageDevice { DevicePath = @"\\.\PhysicalDrive1" };

            // Act and assert
            Assert.IsFalse(CsmiProbe.TryPopulateDriverInfo(null, failedOpen));
            Assert.IsFalse(CsmiProbe.TryPopulateDriverInfo(device, null));
            Assert.IsFalse(CsmiProbe.TryPopulateDriverInfo(new StorageDevice(), failedOpen));
            Assert.IsFalse(CsmiProbe.TryPopulateDriverInfo(device, failedOpen));
            Assert.IsFalse(CsmiProbe.TryPopulateTopologyData(null, failedOpen));
            Assert.IsFalse(CsmiProbe.TryPopulateTopologyData(device, failedOpen));
            Assert.IsFalse(CsmiProbe.TryPopulateAtaData(null, failedOpen));
            Assert.IsFalse(CsmiProbe.TryPopulateAtaData(device, failedOpen));

            using var invalid = new SafeFileHandle(new IntPtr(-1), false);

            Assert.IsFalse(CsmiProbe.TryGetPhyInfoFromHandle(null, invalid, out _));
            Assert.IsFalse(CsmiProbe.TryReadAtaIdentifyFromHandle(null, invalid, default, out _));

            var nonAta = CreatePhy(0, 0x09);

            using var valid = new SafeFileHandle(new IntPtr(1), false);

            Assert.IsFalse(CsmiProbe.TryReadAtaIdentifyFromHandle(failedOpen, valid, nonAta, out _));
        }

        /// <summary>
        /// Verifies that csmi port composite runs driver topology and ATA phases.
        /// </summary>
        [TestMethod]
        public void CsmiPortCompositeRunsDriverTopologyAndAtaPhases()
        {
            // Act
            var io = new StorageProbeTestIoControl
            {
                ScsiMiniportHandler = (
                    SafeFileHandle handle,
                    byte[] request,
                    byte[] response,
                    out int bytesReturned) =>
                {
                    var header = MarshalExtensions.FromBytes<SRB_IO_CONTROL>(request);

                    return header.ControlCode == 25
                         ? HandleCsmiAta(handle, request, response, out bytesReturned)
                         : HandleCsmiDriverAndTopology(handle, request, response, out bytesReturned);
                }
            };

            var device = new StorageDevice();

            device.Scsi.PortNumber = 5;

            // Assert
            Assert.IsTrue(CsmiPortCompositeProbe.TryPopulateData(device, io));

            Assert.AreEqual(@"\\.\SCSI5:"  , device.AlternateDevicePath);
            Assert.AreEqual("CSMI SATA SSD", device.ProductName        );
            Assert.AreEqual("csmi-test"    , device.Controller.Service );
            Assert.AreEqual(1              , device.Csmi.PhyCount      );

            Assert.IsTrue(device.SupportsSmart);

            var master = new StorageDevice();

            master.Scsi.PortNumber = 6;

            Assert.IsTrue(RaidMasterPortCompositeProbe.TryPopulateData(master, io));

            Assert.AreEqual(@"\\.\SCSI6:"  , master.AlternateDevicePath);
            Assert.AreEqual("CSMI SATA SSD", master.ProductName        );
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create USB device.
        /// </summary>
        /// <param name="vendorID">The vendor ID used by the operation.</param>
        /// <param name="productID">The product ID used by the operation.</param>
        /// <param name="service">The service used by the operation.</param>
        /// <returns>A new USB device instance.</returns>
        private static StorageDevice CreateUsbDevice(ushort vendorID, ushort productID, string service)
        {
            var device = new StorageDevice();

            device.Controller.VendorID = vendorID;
            device.Controller.DeviceID = productID;
            device.Controller.Service  = service;

            return device;
        }

        /// <summary>
        /// Verifies that handle csmi driver and topology.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HandleCsmiDriverAndTopology(
            SafeFileHandle handle,
            byte[] request,
            byte[] response,
            out int bytesReturned)
        {
            // Validate the request before mutating shared state or invoking device access.
            var header = MarshalExtensions.FromBytes<SRB_IO_CONTROL>(request);

            if (header.ControlCode == 1)
            {
                var packet = CSMI_SAS_DRIVER_INFO_BUFFER.CreateDefault();

                WriteAscii(packet.Information.szName       , "csmi-test"       );
                WriteAscii(packet.Information.szDescription, "CSMI test driver");

                packet.Information.usMajorRevision = 2;
                packet.Information.usMinorRevision = 7;
                bytesReturned                      = StorageTestData.CopyStructure(packet, response);

                return true;
            }

            if (header.ControlCode == 20)
            {
                var phyPacket = CSMI_SAS_PHY_INFO_BUFFER.CreateDefault();

                phyPacket.Information.bNumberOfPhys = 1;
                phyPacket.Information.Phy[0]        = CreatePhy(CsmiProbe.CsmiProtocolSata, 0x0A);
                bytesReturned                       = StorageTestData.CopyStructure(phyPacket, response);

                return true;
            }

            bytesReturned = 0;

            return false;
        }

        /// <summary>
        /// Verifies that handle csmi ATA.
        /// </summary>
        /// <param name="handle">The native handle used by the operation.</param>
        /// <param name="request">The request used by the operation.</param>
        /// <param name="response">The response used by the operation.</param>
        /// <param name="bytesReturned">When this method returns, contains the bytes returned result.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool HandleCsmiAta(SafeFileHandle handle, byte[] request, byte[] response, out int bytesReturned)
        {
            // Validate the request before mutating shared state or invoking device access.
            var header = MarshalExtensions.FromBytes<SRB_IO_CONTROL>(request);

            if (header.ControlCode == 20)
            {
                var phyPacket = CSMI_SAS_PHY_INFO_BUFFER.CreateDefault();

                phyPacket.Information.bNumberOfPhys = 1;
                phyPacket.Information.Phy[0]        = CreatePhy(CsmiProbe.CsmiProtocolSata, 0x0A);
                bytesReturned                       = StorageTestData.CopyStructure(phyPacket, response);

                return true;
            }

            if (header.ControlCode != 25)
            {
                bytesReturned = 0;

                return false;
            }

            var packet = MarshalExtensions.FromBytes<CSMI_SAS_STP_PASSTHRU_BUFFER>(request);
            var main   = packet.Parameters.bCommandFIS[2];
            var sub    = packet.Parameters.bCommandFIS[3];
            byte[] data;

            if (main == 0xEC)
            {
                data = StorageTestData.CreateAtaIdentify("CSMI-SN", "C1", "CSMI SATA SSD");
            }
            else if (sub == 0xD1)
            {
                data = StorageTestData.CreateThresholdPage(0x05, 20);
            }
            else
            {
                data = StorageTestData.CreateSmartDataPage(0x05, 99);
            }

            var offset = Marshal.OffsetOf<CSMI_SAS_STP_PASSTHRU_BUFFER>(nameof(CSMI_SAS_STP_PASSTHRU_BUFFER.bDataBuffer)).ToInt32();

            Buffer.BlockCopy(data, 0, response, offset, data.Length);

            bytesReturned = response.Length;

            return true;
        }

        /// <summary>
        /// Verifies that create phy.
        /// </summary>
        /// <param name="protocol">The protocol used by the operation.</param>
        /// <param name="linkRate">The link rate used by the operation.</param>
        /// <returns>A new phy instance.</returns>
        private static CSMI_SAS_PHY_ENTITY CreatePhy(byte protocol, byte linkRate)
        {
            var phy = CSMI_SAS_PHY_ENTITY.CreateDefault();

            phy.bPortIdentifier              = 3;
            phy.bNegotiatedLinkRate          = linkRate;
            phy.Attached.bPhyIdentifier      = 4;
            phy.Attached.bTargetPortProtocol = protocol;
            phy.Attached.bSASAddress         = new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 };

            return phy;
        }

        /// <summary>
        /// Verifies that write ascii.
        /// </summary>
        /// <param name="destination">The destination used by the operation.</param>
        /// <param name="value">The value to write to the target device or register.</param>
        private static void WriteAscii(byte[] destination, string value)
        {
            var bytes = Encoding.ASCII.GetBytes(value);

            Buffer.BlockCopy(bytes, 0, destination, 0, Math.Min(bytes.Length, destination.Length));
        }

        #endregion
    }
}
