// SPDX-License-Identifier: MPL-2.0

using System.Diagnostics;
using System.Runtime.InteropServices;

namespace BlackSharp.Hardware.Network.Platform
{
    /// <summary>
    /// Reads the SSID from the Windows Runtime connection profile for a WLAN adapter.
    /// </summary>
    internal static class WindowsWirelessNetworkNameReader
    {
        #region Fields

        /// <summary>
        /// Names the Windows Runtime class that exposes connection profiles and host names.
        /// </summary>
        private const string NetworkInformationClass = "Windows.Networking.Connectivity.NetworkInformation";

        /// <summary>
        /// Requests a single-threaded Windows Runtime apartment.
        /// </summary>
        private const uint SingleThreaded = 0;

        /// <summary>
        /// Requests a multithreaded Windows Runtime apartment.
        /// </summary>
        private const uint MultiThreaded  = 1;

        /// <summary>
        /// Contains the HRESULT for an already initialized apartment with a different model.
        /// </summary>
        private const int ChangedApartmentMode = unchecked((int)0x80010106);

        /// <summary>
        /// Limits the wait for a secondary adapter's connection profile, in milliseconds.
        /// </summary>
        private const int ProfileTimeoutMilliseconds      = 100;

        /// <summary>
        /// Sets the interval between connection profile status checks, in milliseconds.
        /// </summary>
        private const int ProfilePollIntervalMilliseconds = 5;

        /// <summary>
        /// Contains the interface identifier for INetworkInformationStatics.
        /// </summary>
        private static readonly Guid s_networkInformationID = new Guid("5074F851-950D-4165-9C15-365619481EEA");

        /// <summary>
        /// Contains the interface identifier for IConnectionProfile2.
        /// </summary>
        private static readonly Guid s_connectionProfile2ID  = new Guid("E2045145-4C9F-400C-9150-7EC7D6E2888A");

        /// <summary>
        /// Contains the interface identifier for IAsyncInfo.
        /// </summary>
        private static readonly Guid s_asyncInfoID           = new Guid("00000036-0000-0000-C000-000000000046");

        /// <summary>
        /// Contains the INetworkInformationStatics.GetInternetConnectionProfile slot.
        /// </summary>
        private const int GetInternetConnectionProfileSlot = 7;

        /// <summary>
        /// Contains the INetworkInformationStatics.GetHostNames slot.
        /// </summary>
        private const int GetHostNamesSlot                 = 9;

        /// <summary>
        /// Contains the IVectorView.GetAt slot.
        /// </summary>
        private const int GetAtSlot                        = 6;

        /// <summary>
        /// Contains the IVectorView.Size getter slot.
        /// </summary>
        private const int GetSizeSlot                      = 7;

        /// <summary>
        /// Contains the IHostName.IPInformation getter slot.
        /// </summary>
        private const int GetIPInformationSlot             = 6;

        /// <summary>
        /// Contains the IIPInformation.NetworkAdapter getter slot.
        /// </summary>
        private const int GetIPNetworkAdapterSlot          = 6;

        /// <summary>
        /// Contains the IConnectionProfile.NetworkAdapter getter slot.
        /// </summary>
        private const int GetProfileNetworkAdapterSlot     = 11;

        /// <summary>
        /// Contains the INetworkAdapter.NetworkAdapterId getter slot.
        /// </summary>
        private const int GetNetworkAdapterIDSlot          = 10;

        /// <summary>
        /// Contains the INetworkAdapter.GetConnectedProfileAsync slot.
        /// </summary>
        private const int GetConnectedProfileAsyncSlot     = 11;

        /// <summary>
        /// Contains the IAsyncInfo.Status getter slot.
        /// </summary>
        private const int GetAsyncStatusSlot               = 7;

        /// <summary>
        /// Contains the IAsyncInfo.Cancel slot.
        /// </summary>
        private const int CancelAsyncSlot                  = 9;

        /// <summary>
        /// Contains the IAsyncOperation.GetResults slot.
        /// </summary>
        private const int GetAsyncResultsSlot              = 8;

        /// <summary>
        /// Contains the IConnectionProfile2.WlanConnectionProfileDetails getter slot.
        /// </summary>
        private const int GetWlanDetailsSlot               = 9;

        /// <summary>
        /// Contains the IWlanConnectionProfileDetails.GetConnectedSsid slot.
        /// </summary>
        private const int GetConnectedSSIDSlot             = 6;

        /// <summary>
        /// Identifies a Windows Runtime operation that is still running.
        /// </summary>
        private const int AsyncStarted   = 0;

        /// <summary>
        /// Identifies a Windows Runtime operation that completed successfully.
        /// </summary>
        private const int AsyncCompleted = 1;

        #endregion

        #region Public

        /// <summary>
        /// Resolves a connected wireless network name for the specified adapter.
        /// </summary>
        /// <param name="interfaceID">The Windows network adapter GUID.</param>
        /// <returns>The SSID, or an empty string if a matching WLAN profile is unavailable.</returns>
        public static string ReadSSID(Guid interfaceID)
        {
            return ReadSSID(interfaceID, WindowsWirelessNetworkNameApi.Instance);
        }

        #endregion

        #region Internal

        /// <summary>
        /// Resolves the connected profile for the requested adapter through the supplied Windows Runtime API.
        /// </summary>
        /// <param name="interfaceID">The Windows network adapter identifier.</param>
        /// <param name="api">The profile API used for this lookup.</param>
        /// <returns>The connected wireless network name, or an empty string when unavailable.</returns>
        internal static string ReadSSID(Guid interfaceID, IWindowsWirelessNetworkNameApi api)
        {
            var  factory     = IntPtr.Zero;
            var  profile     = IntPtr.Zero;
            bool initialized = false;

            try
            {
                var apartmentType = Thread.CurrentThread.GetApartmentState() == ApartmentState.STA
                    ? SingleThreaded
                    : MultiThreaded;

                var result = api.Initialize(apartmentType);

                if (result < 0 && result != ChangedApartmentMode)
                {
                    return string.Empty;
                }

                initialized = result >= 0;

                if (!api.TryGetFactory(NetworkInformationClass, s_networkInformationID, out factory))
                {
                    return string.Empty;
                }

                // Use the preferred connection directly when Windows associates it with this adapter.
                if (api.TryReadPointer(factory, GetInternetConnectionProfileSlot, out profile) && IsProfileForAdapter(api, profile, interfaceID))
                {
                    return ReadProfileSSID(api, profile);
                }

                // Host IP entries expose connected adapters that are not the preferred connection.
                return ReadSecondaryAdapterSSID(api, factory, interfaceID);
            }
            catch (DllNotFoundException)
            {
                return string.Empty;
            }
            catch (EntryPointNotFoundException)
            {
                return string.Empty;
            }
            finally
            {
                Release(api, profile);
                Release(api, factory);

                if (initialized)
                {
                    api.Uninitialize();
                }
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Finds the host IP entry for the adapter and obtains its connected WLAN profile.
        /// </summary>
        /// <param name="api">The Windows Runtime profile API.</param>
        /// <param name="factory">The INetworkInformationStatics interface pointer.</param>
        /// <param name="interfaceID">The Windows network adapter GUID.</param>
        /// <returns>The matching adapter's SSID, or an empty string.</returns>
        private static string ReadSecondaryAdapterSSID(IWindowsWirelessNetworkNameApi api, IntPtr factory, Guid interfaceID)
        {
            var hosts = IntPtr.Zero;

            try
            {
                if (!api.TryReadPointer(factory, GetHostNamesSlot, out hosts)
                 || !api.TryReadUInt32(hosts, GetSizeSlot, out var count))
                {
                    return string.Empty;
                }

                // Match the host IP entries to the requested network adapter by GUID.
                for (uint index = 0; index < count; ++index)
                {
                    var host          = IntPtr.Zero;
                    var ipInformation = IntPtr.Zero;
                    var adapter       = IntPtr.Zero;

                    try
                    {
                        if (api.TryReadAt(hosts, GetAtSlot, index, out host)
                         && api.TryReadPointer(host, GetIPInformationSlot, out ipInformation)
                         && api.TryReadPointer(ipInformation, GetIPNetworkAdapterSlot, out adapter)
                         && IsMatchingAdapter(api, adapter, interfaceID))
                        {
                            return ReadConnectedProfileSSID(api, adapter);
                        }
                    }
                    finally
                    {
                        Release(api, adapter);
                        Release(api, ipInformation);
                        Release(api, host);
                    }
                }

                return string.Empty;
            }
            finally
            {
                Release(api, hosts);
            }
        }

        /// <summary>
        /// Reads the adapter's connected profile and extracts its WLAN network name.
        /// </summary>
        /// <param name="api">The Windows Runtime profile API.</param>
        /// <param name="adapter">The INetworkAdapter interface pointer.</param>
        /// <returns>The connected SSID, or an empty string on failure or timeout.</returns>
        private static string ReadConnectedProfileSSID(IWindowsWirelessNetworkNameApi api, IntPtr adapter)
        {
            var operation = IntPtr.Zero;
            var asyncInfo = IntPtr.Zero;
            var profile   = IntPtr.Zero;

            try
            {
                if (!api.TryReadPointer(adapter, GetConnectedProfileAsyncSlot, out operation)
                 || !api.TryQueryInterface(operation, s_asyncInfoID, out asyncInfo))
                {
                    return string.Empty;
                }

                var stopwatch = Stopwatch.StartNew();

                // Check the WinRT operation until it completes or the profile lookup reaches its time limit.
                while (api.TryReadUInt32(asyncInfo, GetAsyncStatusSlot, out var status))
                {
                    if (status == AsyncCompleted)
                    {
                        return api.TryReadPointer(operation, GetAsyncResultsSlot, out profile) ? ReadProfileSSID(api, profile) : string.Empty;
                    }

                    if (status != AsyncStarted)
                    {
                        break;
                    }

                    if (stopwatch.ElapsedMilliseconds >= ProfileTimeoutMilliseconds)
                    {
                        api.Invoke(asyncInfo, CancelAsyncSlot);
                        break;
                    }

                    Thread.Sleep(ProfilePollIntervalMilliseconds);
                }

                return string.Empty;
            }
            finally
            {
                Release(api, profile);
                Release(api, asyncInfo);
                Release(api, operation);
            }
        }

        /// <summary>
        /// Checks the network adapter GUID associated with a connection profile.
        /// </summary>
        /// <param name="api">The Windows Runtime profile API.</param>
        /// <param name="profile">The IConnectionProfile interface pointer.</param>
        /// <param name="interfaceID">The Windows network adapter GUID to match.</param>
        /// <returns>Whether the profile belongs to the requested adapter.</returns>
        private static bool IsProfileForAdapter(IWindowsWirelessNetworkNameApi api, IntPtr profile, Guid interfaceID)
        {
            var adapter = IntPtr.Zero;

            try
            {
                return api.TryReadPointer(profile, GetProfileNetworkAdapterSlot, out adapter) && IsMatchingAdapter(api, adapter, interfaceID);
            }
            finally
            {
                Release(api, adapter);
            }
        }

        /// <summary>
        /// Compares a native network adapter's GUID with the requested GUID.
        /// </summary>
        /// <param name="api">The Windows Runtime profile API.</param>
        /// <param name="adapter">The INetworkAdapter interface pointer.</param>
        /// <param name="interfaceID">The Windows network adapter GUID to match.</param>
        /// <returns>Whether the native query returned the requested GUID.</returns>
        private static bool IsMatchingAdapter(IWindowsWirelessNetworkNameApi api, IntPtr adapter, Guid interfaceID)
        {
            return api.TryReadGuid(adapter, GetNetworkAdapterIDSlot, out var adapterID)
                && adapterID == interfaceID;
        }

        /// <summary>
        /// Reads the SSID from the WLAN details of a connection profile.
        /// </summary>
        /// <param name="api">The Windows Runtime profile API.</param>
        /// <param name="profile">The IConnectionProfile interface pointer.</param>
        /// <returns>The network name as UTF-16 text, or an empty string if absent.</returns>
        private static string ReadProfileSSID(IWindowsWirelessNetworkNameApi api, IntPtr profile)
        {
            var profile2 = IntPtr.Zero;
            var details  = IntPtr.Zero;
            var ssid     = IntPtr.Zero;

            try
            {
                if (!api.TryQueryInterface(profile, s_connectionProfile2ID, out profile2)
                 || !api.TryReadPointer(profile2, GetWlanDetailsSlot, out details)
                 || !api.TryReadPointer(details, GetConnectedSSIDSlot, out ssid))
                {
                    return string.Empty;
                }

                var buffer = api.GetStringBuffer(ssid, out var length);

                return buffer != IntPtr.Zero && length is > 0 and <= int.MaxValue
                     ? Marshal.PtrToStringUni(buffer, (int)length) ?? string.Empty
                     : string.Empty;
            }
            finally
            {
                if (ssid != IntPtr.Zero)
                {
                    api.DeleteString(ssid);
                }

                Release(api, details);
                Release(api, profile2);
            }
        }

        /// <summary>
        /// Releases an interface reference received from the API.
        /// </summary>
        /// <param name="api">The API to release the reference through.</param>
        /// <param name="instance">The interface pointer, or zero when no reference was received.</param>
        private static void Release(IWindowsWirelessNetworkNameApi api, IntPtr instance)
        {
            if (instance != IntPtr.Zero)
            {
                api.Release(instance);
            }
        }

        #endregion
    }
}
