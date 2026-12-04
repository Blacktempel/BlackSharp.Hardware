// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Core.Threading;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Profiles;
using BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Protocol;
using BlackSharp.IO.HID;

namespace BlackSharp.Hardware.AuxiliaryControllers.MSI.Nuc126.Devices
{
    /// <summary>
    /// Provides the nuc 126 device implementation used by the hardware monitoring system.
    /// </summary>
    internal sealed class Nuc126Device : INuc126SensorDevice
    {
        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="Nuc126Device"/> class.
        /// </summary>
        /// <param name="device">The device involved in the operation.</param>
        /// <param name="productID">The product identifier.</param>
        /// <param name="profile">The hardware or device profile that controls interpretation of the data.</param>
        /// <param name="connection">An optional report connection for this device.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="device"/> or <paramref name="profile"/> is <see langword="null"/>.
        /// </exception>
        public Nuc126Device(HIDDevice device, ushort productID, Nuc126BoardProfile profile, IHIDReportConnection connection = null)
        {
            device = device ?? throw new ArgumentNullException(nameof(device));

            _productID = productID;

            Profile = profile ?? throw new ArgumentNullException(nameof(profile));

            ID = $"AUXILIARY-CONTROLLER:MSI:NUC126:{device.DevicePath ?? string.Empty}";

            _connection = connection ?? new HIDDeviceConnection(device, IOTimeoutMilliseconds);
        }

        #endregion

        #region Fields

        /// <summary>
        /// Defines the maximum duration allowed for I/O timeout milliseconds.
        /// </summary>
        private const int IOTimeoutMilliseconds = 1500;

        /// <summary>
        /// Supplies report sizes and opens streams for sensor transactions.
        /// </summary>
        private readonly IHIDReportConnection _connection;

        /// <summary>
        /// Stores the product ID state associated with this instance.
        /// </summary>
        private readonly ushort _productID;

        /// <summary>
        /// Synchronizes access to state shared by concurrent operations.
        /// </summary>
        private readonly object _syncRoot = new();

        /// <summary>
        /// Stores the disposed state associated with this instance.
        /// </summary>
        private bool _disposed;

        #endregion

        #region Properties

        /// <inheritdoc/>
        public string ID
        {
            get;
        }

        /// <inheritdoc/>
        public Nuc126BoardProfile Profile
        {
            get;
        }

        #endregion

        #region Public

        /// <inheritdoc/>
        public void Dispose()
        {
            lock (_syncRoot)
            {
                _disposed = true;
            }
        }

        /// <inheritdoc/>
        public bool TryReadSensors(out Nuc126SensorSnapshot snapshot)
        {
            // Serialize the multi-report request because the controller has no transaction IDs for interleaved responses.
            lock (_syncRoot)
            {
                snapshot = new Nuc126SensorSnapshot();

                if (_disposed)
                {
                    return false;
                }

                if (!_connection.TryOpenStream(out var stream))
                {
                    return false;
                }

                using (stream)
                {
                    var baseRequest = Nuc126Protocol.CreateReadSensorsPayload(_productID);

                    if (!TryExchange(
                        stream,
                        Nuc126Protocol.ReadSensorsCommand,
                        baseRequest,
                        baseRequest.Length,
                        out var baseResponse))
                    {
                        return false;
                    }

                    byte[] waterFlowResponse = null;

                    if (Nuc126Protocol.UsesWaterFlow(_productID))
                    {
                        var waterFlowRequest = Nuc126Protocol.CreateWaterFlowPayload();

                        TryExchange(
                            stream,
                            Nuc126Protocol.ReadSensorsCommand,
                            waterFlowRequest,
                            waterFlowRequest.Length,
                            out waterFlowResponse);
                    }

                    byte[][] legacyGroupA = null;
                    byte[][] legacyGroupB = null;

                    if (Nuc126Protocol.UsesLegacySensors(_productID))
                    {
                        legacyGroupA = new byte[3][];
                        legacyGroupB = new byte[3][];

                        // Request all legacy sensor blocks from both register groups for the final snapshot decode.
                        for (int blockIndex = 0; blockIndex < 3; ++blockIndex)
                        {
                            var request = Nuc126Protocol.CreateLegacySensorPayload(blockIndex);

                            TryExchange(
                                stream,
                                Nuc126Protocol.ReadLegacyGroupACommand,
                                request,
                                request.Length,
                                out legacyGroupA[blockIndex]);

                            TryExchange(
                                stream,
                                Nuc126Protocol.ReadLegacyGroupBCommand,
                                request,
                                request.Length,
                                out legacyGroupB[blockIndex]);
                        }
                    }

                    snapshot = Nuc126Protocol.DecodeSensorData(
                        _productID,
                        baseResponse,
                        waterFlowResponse,
                        legacyGroupA,
                        legacyGroupB);

                    return true;
                }
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates output report.
        /// </summary>
        /// <param name="frame">The frame used by the operation.</param>
        /// <returns>The newly created output report entries.</returns>
        internal byte[] CreateOutputReport(byte[] frame)
        {
            var reportLength = _connection.OutputReportLength;

            if (reportLength < Nuc126Protocol.RequiredFrameLength)
            {
                return null;
            }

            var report = new byte[reportLength];
            var frameOffset = reportLength == Nuc126Protocol.RequiredFrameLength ? 0 : 1;

            if (frameOffset + frame.Length > report.Length)
            {
                return null;
            }

            Buffer.BlockCopy(frame, 0, report, frameOffset, frame.Length);

            return report;
        }

        #endregion

        #region Private

        /// <summary>
        /// Attempts to exchange.
        /// </summary>
        /// <param name="stream">The stream used by the operation.</param>
        /// <param name="command">The command used by the operation.</param>
        /// <param name="payload">The payload used by the operation.</param>
        /// <param name="responsePayloadLength">The response payload length used by the operation.</param>
        /// <param name="responsePayload">When this method returns, contains the response payload result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private bool TryExchange(
            Stream stream,
            byte command,
            byte[] payload,
            int responsePayloadLength,
            out byte[] responsePayload)
        {
            responsePayload = null;
            try
            {
                // Wrap the protocol frame in the HID report size advertised by the device, then validate the echoed command on receipt.
                var frame = Nuc126Protocol.CreateCommandRequest(command, payload);
                var outputReport = CreateOutputReport(frame);

                if (outputReport == null)
                {
                    return false;
                }

                stream.Write(outputReport, 0, outputReport.Length);

                var inputReport = new byte[Math.Max(_connection.InputReportLength, Nuc126Protocol.RequiredFrameLength)];

                var started = Environment.TickCount;

                // Consume input reports until the matching response arrives or the shared timeout expires.
                while (true)
                {
                    var remaining = TimeoutUtilities.GetRemainingMilliseconds(started, IOTimeoutMilliseconds);

                    if (remaining == 0)
                    {
                        return false;
                    }

                    stream.ReadTimeout = remaining;

                    var bytesRead = stream.Read(inputReport, 0, inputReport.Length);

                    if (Nuc126Protocol.TryExtractResponsePayload(
                        inputReport,
                        bytesRead,
                        command,
                        payload.Length > 1 ? payload[1] : (byte)0,
                        responsePayloadLength,
                        out responsePayload))
                    {
                        stream.ReadTimeout = IOTimeoutMilliseconds;

                        return true;
                    }
                }
            }
            catch (IOException)
            {
                return false;
            }
            catch (TimeoutException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (NotSupportedException)
            {
                return false;
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
        }

        #endregion
    }
}
