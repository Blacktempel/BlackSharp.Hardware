// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Storage.Core;
using BlackSharp.Hardware.Storage.Utilities;
using System.Diagnostics.CodeAnalysis;
using System.Text;

namespace BlackSharp.Hardware.Storage.Monitoring
{
    /// <summary>
    /// Monitors Linux storage device change state and reports relevant changes.
    /// </summary>
    [ExcludeFromCodeCoverage]
    internal static class LinuxStorageDeviceChangeMonitor
    {
        #region Fields

        /// <summary>
        /// Defines the fixed dev path value used by this component.
        /// </summary>
        private const string DevPath = "/dev";

        /// <summary>
        /// Defines the fixed dev disk path value used by this component.
        /// </summary>
        private const string DevDiskPath = "/dev/disk";

        /// <summary>
        /// Defines the fixed sys block path value used by this component.
        /// </summary>
        private const string SysBlockPath = "/sys/block";

        /// <summary>
        /// Defines the fixed sys class block path value used by this component.
        /// </summary>
        private const string SysClassBlockPath = "/sys/class/block";

        /// <summary>
        /// Defines the fixed change poll interval milliseconds value used by this component.
        /// </summary>
        private const int ChangePollIntervalMilliseconds = 1000;

        /// <summary>
        /// Defines the fixed change settle delay milliseconds value used by this component.
        /// </summary>
        private const int ChangeSettleDelayMilliseconds = 500;

        /// <summary>
        /// Defines the fixed max change settle attempts value used by this component.
        /// </summary>
        private const int MaxChangeSettleAttempts = 6;

        /// <summary>
        /// Defines the fixed forced rescan minimum interval milliseconds value used by this component.
        /// </summary>
        private const int ForcedRescanMinimumIntervalMilliseconds = 2000;

        /// <summary>
        /// Defines the fixed watcher signal minimum interval milliseconds value used by this component.
        /// </summary>
        private const int WatcherSignalMinimumIntervalMilliseconds = 500;

        /// <summary>
        /// Defines the fixed proc partitions path value used by this component.
        /// </summary>
        private const string ProcPartitionsPath = "/proc/partitions";

        #endregion

        #region Public

        /// <summary>
        /// Processes run for the Linux storage device change component.
        /// </summary>
        /// <param name="stopSignal">The stop signal used by the operation.</param>
        /// <param name="rescanSignal">The event that wakes the storage scan.</param>
        /// <exception cref="ArgumentNullException">
        /// Thrown when <paramref name="stopSignal"/> is <see langword="null"/>.
        /// </exception>
        public static void Run(WaitHandle stopSignal, AutoResetEvent rescanSignal)
        {
            if (stopSignal == null)
            {
                throw new ArgumentNullException(nameof(stopSignal));
            }

            if (rescanSignal == null)
            {
                throw new ArgumentNullException(nameof(rescanSignal));
            }

            var previousSnapshot = ReadLinuxStorageChangeSnapshot();

            var lastForcedRescanUtc = DateTime.MinValue;

            var watchers = new List<FileSystemWatcher>();

            using (var possibleChangeSignal = new AutoResetEvent(false))
            {
                var possibleChangeGate = new PossibleChangeSignalGate(possibleChangeSignal);

                try
                {
                    //Add watchers for relevant directories and files that may indicate storage device changes.
                    //The watchers will signal possible changes, which will then be verified by comparing snapshots of the system state.
                    AddWatcher(watchers, CreateWatcher(DevPath          , IsRelevantDevEntry            , possibleChangeGate));
                    AddWatcher(watchers, CreateWatcher(SysBlockPath     , IsRelevantSysBlockEntry       , possibleChangeGate));
                    AddWatcher(watchers, CreateWatcher(SysClassBlockPath, IsRelevantBlockOrPartitionName, possibleChangeGate));

                    AddDevDiskWatchers(watchers, possibleChangeGate);

                    var waitHandles = new[]
                    {
                        stopSignal,
                        possibleChangeSignal
                    };

                    // Wait for stop, watcher notifications or periodic polling and coalesce changes before rediscovery.
                    while (true)
                    {
                        var waitResult = WaitHandle.WaitAny(waitHandles, ChangePollIntervalMilliseconds);

                        if (waitResult == 0)
                        {
                            return;
                        }

                        if (waitResult == 1)
                        {
                            // A possible change was signaled by one of the watchers.
                            //We will now wait for a short period to allow changes to settle, and then compare snapshots to determine if a rescan is needed.
                            DrainSignal(possibleChangeSignal);

                            //Before doing potentially expensive snapshot reads, check if the snapshot can be updated after settle.
                            if (TryUpdateSnapshotAfterSettle(stopSignal, possibleChangeSignal, ref previousSnapshot))
                            {
                                //The snapshot changed after settling, so we should queue a rescan.
                                SystemStoragePlatform.SignalStorageChange(rescanSignal);
                            }
                            //If we couldn't verify a settled snapshot change, we can still force a rescan if enough time has passed since the last forced rescan.
                            else if (CanForceRescanForWatcherEvent(ref lastForcedRescanUtc, DateTime.UtcNow))
                            {
                                SystemStoragePlatform.SignalStorageChange(rescanSignal);
                            }

                            continue;
                        }

                        var currentSnapshot = ReadLinuxStorageChangeSnapshot();

                        if (!SetEquals(previousSnapshot, currentSnapshot)
                         && TryUpdateSnapshotAfterSettle(stopSignal, possibleChangeSignal, ref previousSnapshot))
                        {
                            SystemStoragePlatform.SignalStorageChange(rescanSignal);
                        }
                    }
                }
                finally
                {
                    DisposeWatchers(watchers);
                }
            }
        }

        #endregion

        #region Internal

        /// <summary>
        /// Creates watcher.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <param name="isRelevantName">The is relevant name used by the operation.</param>
        /// <param name="possibleChangeGate">The rate-limited signal for storage changes.</param>
        /// <returns>A new watcher instance.</returns>
        internal static FileSystemWatcher CreateWatcher(
            string path,
            Predicate<string> isRelevantName,
            PossibleChangeSignalGate possibleChangeGate)
        {
            // One watcher covers direct children of the sysfs block directory. Its callbacks are
            // rate-limited because a single device event commonly creates several file changes.
            if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
            {
                return null;
            }

            FileSystemWatcher watcher = null;
            try
            {
                watcher = new FileSystemWatcher(path);

                watcher.IncludeSubdirectories = false;
                watcher.NotifyFilter          = NotifyFilters.FileName | NotifyFilters.DirectoryName;

                var watcherSignalLimiter = new SignalRateLimiter();

                FileSystemEventHandler fileChanged = (sender, args) =>
                {
                    if (IsRelevantChange(args.Name, isRelevantName) && watcherSignalLimiter.TryAccept())
                    {
                        possibleChangeGate?.Signal();
                    }
                };

                RenamedEventHandler renamed = (sender, args) =>
                {
                    if ((IsRelevantChange(args.Name, isRelevantName) || IsRelevantChange(args.OldName, isRelevantName))
                     && watcherSignalLimiter.TryAccept())
                    {
                        possibleChangeGate?.Signal();
                    }
                };

                ErrorEventHandler error = (sender, args) =>
                {
                    if (watcherSignalLimiter.TryAccept())
                    {
                        possibleChangeGate?.Signal();
                    }
                };

                watcher.Created += fileChanged;
                watcher.Deleted += fileChanged;
                watcher.Renamed += renamed;
                watcher.Error   += error;

                watcher.EnableRaisingEvents = true;

                return watcher;
            }
            catch
            {
                DisposeWatcher(watcher);

                return null;
            }
        }

        /// <summary>
        /// Processes dispose watchers for the Linux storage device change component.
        /// </summary>
        /// <param name="watchers">The watchers used by the operation.</param>
        internal static void DisposeWatchers(List<FileSystemWatcher> watchers)
        {
            if (watchers == null)
            {
                return;
            }

            foreach (var watcher in watchers)
            {
                DisposeWatcher(watcher);
            }
        }

        /// <summary>
        /// Processes dispose watcher for the Linux storage device change component.
        /// </summary>
        /// <param name="watcher">The watcher used by the operation.</param>
        internal static void DisposeWatcher(FileSystemWatcher watcher)
        {
            if (watcher == null)
            {
                return;
            }

            try
            {
                watcher.EnableRaisingEvents = false;

                watcher.Dispose();
            }
            catch
            {
            }
        }

        /// <summary>
        /// Determines whether relevant change.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="isRelevantName">The is relevant name used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsRelevantChange(string name, Predicate<string> isRelevantName)
        {
            if (string.IsNullOrWhiteSpace(name) || isRelevantName == null)
            {
                return false;
            }

            var fileName = Path.GetFileName(name);

            return !string.IsNullOrWhiteSpace(fileName) && isRelevantName(fileName);
        }

        /// <summary>
        /// Determines whether relevant dev disk directory.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsRelevantDevDiskDirectory(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && name.StartsWith("by-", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Determines whether relevant dev disk entry.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsRelevantDevDiskEntry(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && !name.StartsWith(".", StringComparison.Ordinal);
        }

        /// <summary>
        /// Determines whether relevant sys block entry.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsRelevantSysBlockEntry(string name)
        {
            return !ShouldSkipSysBlockDevice(name);
        }

        /// <summary>
        /// Determines whether relevant block or partition name.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool IsRelevantBlockOrPartitionName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || ShouldSkipSysBlockDevice(TrimLinuxPartitionSuffix(name)))
            {
                return false;
            }

            return IsRelevantDevEntry(name);
        }

        /// <summary>
        /// Processes trim Linux partition suffix for the Linux storage device change component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The value produced by trim Linux partition suffix.</returns>
        internal static string TrimLinuxPartitionSuffix(string name)
        {
            return LinuxStoragePathUtilities.TrimPartitionSuffix(name);
        }

        /// <summary>
        /// Records a forced rescan when the minimum interval has elapsed.
        /// </summary>
        /// <param name="lastForcedRescanUtc">The UTC time of the last accepted forced rescan.</param>
        /// <param name="nowUtc">The UTC time of the current event.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool CanForceRescanForWatcherEvent(ref DateTime lastForcedRescanUtc, DateTime nowUtc)
        {
            if (lastForcedRescanUtc != DateTime.MinValue
             && (nowUtc - lastForcedRescanUtc).TotalMilliseconds < ForcedRescanMinimumIntervalMilliseconds)
            {
                return false;
            }

            lastForcedRescanUtc = nowUtc;

            return true;
        }

        /// <summary>
        /// Reads Linux storage change snapshot from the underlying device or platform.
        /// </summary>
        /// <returns>The Linux storage change snapshot value read from the underlying device or platform.</returns>
        internal static HashSet<string> ReadLinuxStorageChangeSnapshot()
        {
            var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AddSysBlockSnapshot      (result);

            AddSysClassBlockSnapshot (result);

            AddProcPartitionsSnapshot(result);

            AddDevDiskSnapshot       (result);

            return result;
        }

        /// <summary>
        /// Adds sys block snapshot.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        internal static void AddSysBlockSnapshot(HashSet<string> result)
        {
            if (result == null || !Directory.Exists(SysBlockPath))
            {
                return;
            }

            try
            {
                foreach (var blockDirectory in Directory.EnumerateDirectories(SysBlockPath))
                {
                    var name = Path.GetFileName(blockDirectory);

                    if (!ShouldSkipSysBlockDevice(name))
                    {
                        result.Add("sysblock:" + BuildSysBlockDeviceSignature(blockDirectory, name));
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Adds sys class block snapshot.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        internal static void AddSysClassBlockSnapshot(HashSet<string> result)
        {
            if (result == null || !Directory.Exists(SysClassBlockPath))
            {
                return;
            }

            try
            {
                // Include device number and size so media replacement is detected even when the sysfs name remains.
                foreach (var blockEntry in Directory.EnumerateFileSystemEntries(SysClassBlockPath))
                {
                    var name = Path.GetFileName(blockEntry);

                    if (!IsRelevantBlockOrPartitionName(name))
                    {
                        continue;
                    }

                    result.Add("classblock:" + name + ":" + ReadFileString(Path.Combine(blockEntry, "dev")) + ":" + ReadFileString(Path.Combine(blockEntry, "size")));
                }
            }
            catch
            {
                // Sysfs can change during enumeration; the next poll will rebuild the complete signature.
            }
        }

        /// <summary>
        /// Adds proc partitions snapshot.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        internal static void AddProcPartitionsSnapshot(HashSet<string> result)
        {
            // /proc/partitions supplements sysfs watches on kernels that do not emit every geometry
            // change; retain only block-device names relevant to storage discovery.
            if (result == null || !File.Exists(ProcPartitionsPath))
            {
                return;
            }

            try
            {
                // Add every relevant block or partition name reported by /proc/partitions to the snapshot key.
                foreach (var line in File.ReadAllLines(ProcPartitionsPath))
                {
                    var parts = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);

                    if (parts.Length < 4)
                    {
                        continue;
                    }

                    var name = parts[3];

                    if (IsRelevantBlockOrPartitionName(name))
                    {
                        result.Add("procpart:" + name + ":" + parts[0] + ":" + parts[1] + ":" + parts[2]);
                    }
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Adds dev disk snapshot.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        internal static void AddDevDiskSnapshot(HashSet<string> result)
        {
            if (result == null || !Directory.Exists(DevDiskPath))
            {
                return;
            }

            AddDevDiskDirectorySnapshot(result, DevDiskPath                              );
            AddDevDiskDirectorySnapshot(result, Path.Combine(DevDiskPath, "by-id"       ));
            AddDevDiskDirectorySnapshot(result, Path.Combine(DevDiskPath, "by-label"    ));
            AddDevDiskDirectorySnapshot(result, Path.Combine(DevDiskPath, "by-partlabel"));
            AddDevDiskDirectorySnapshot(result, Path.Combine(DevDiskPath, "by-partuuid" ));
            AddDevDiskDirectorySnapshot(result, Path.Combine(DevDiskPath, "by-path"     ));
            AddDevDiskDirectorySnapshot(result, Path.Combine(DevDiskPath, "by-uuid"     ));
        }

        /// <summary>
        /// Adds dev disk directory snapshot.
        /// </summary>
        /// <param name="result">The result produced by the operation.</param>
        /// <param name="directory">The directory used by the operation.</param>
        internal static void AddDevDiskDirectorySnapshot(HashSet<string> result, string directory)
        {
            // Snapshot stable /dev/disk symlink names as an additional topology signal; ignore hidden
            // administrative entries and tolerate links changing during enumeration.
            if (result == null || string.IsNullOrWhiteSpace(directory) || !Directory.Exists(directory))
            {
                return;
            }

            try
            {
                // Capture every visible persistent-device link so link additions and removals trigger rediscovery.
                foreach (var entry in Directory.EnumerateFileSystemEntries(directory))
                {
                    var name = Path.GetFileName(entry);

                    if (string.IsNullOrWhiteSpace(name) || name.StartsWith(".", StringComparison.Ordinal))
                    {
                        continue;
                    }

                    result.Add("devdisk:" + directory + ":" + name);
                }
            }
            catch
            {
            }
        }

        /// <summary>
        /// Reads partition signatures from the underlying device or platform.
        /// </summary>
        /// <param name="blockDirectory">The block directory used by the operation.</param>
        /// <returns>The partition signatures entries read from the underlying device or platform.</returns>
        internal static List<string> ReadPartitionSignatures(string blockDirectory)
        {
            var result = new List<string>();

            // A partition signature combines its device number and geometry, detecting additions,
            // removals, and in-place repartitioning without opening the block device.
            if (string.IsNullOrWhiteSpace(blockDirectory) || !Directory.Exists(blockDirectory))
            {
                return result;
            }

            try
            {
                // Include each partition's identity and geometry in the parent block-device snapshot.
                foreach (var childDirectory in Directory.EnumerateDirectories(blockDirectory))
                {
                    if (!File.Exists(Path.Combine(childDirectory, "partition")))
                    {
                        continue;
                    }

                    var name = Path.GetFileName(childDirectory);

                    var dev   = ReadFileString(Path.Combine(childDirectory, "dev"  ));
                    var start = ReadFileString(Path.Combine(childDirectory, "start"));
                    var size  = ReadFileString(Path.Combine(childDirectory, "size" ));

                    result.Add((name ?? string.Empty) + ":" + dev + ":" + start + ":" + size);
                }
            }
            catch
            {
            }

            result.Sort(StringComparer.OrdinalIgnoreCase);

            return result;
        }

        /// <summary>
        /// Reads file string from the underlying device or platform.
        /// </summary>
        /// <param name="path">The platform path identifying the target resource.</param>
        /// <returns>The file string value read from the underlying device or platform.</returns>
        internal static string ReadFileString(string path)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    return string.Empty;
                }

                return File.ReadAllText(path).Trim();
            }
            catch
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Updates equals.
        /// </summary>
        /// <param name="left">The left operand.</param>
        /// <param name="right">The right operand.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool SetEquals(HashSet<string> left, HashSet<string> right)
        {
            if (ReferenceEquals(left, right))
            {
                return true;
            }

            if (left == null || right == null)
            {
                return false;
            }

            return left.SetEquals(right);
        }

        /// <summary>
        /// Processes should skip sys block device for the Linux storage device change component.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        internal static bool ShouldSkipSysBlockDevice(string name)
        {
            return LinuxStoragePathUtilities.ShouldSkipBlockDevice(name);
        }

        /// <summary>
        /// Processes signal possible change for the Linux storage device change component.
        /// </summary>
        /// <param name="possibleChangeSignal">The possible change signal used by the operation.</param>
        internal static void SignalPossibleChange(AutoResetEvent possibleChangeSignal)
        {
            if (possibleChangeSignal == null)
            {
                return;
            }

            try
            {
                possibleChangeSignal.Set();
            }
            catch
            {
            }
        }

        /// <summary>
        /// Processes drain signal for the Linux storage device change component.
        /// </summary>
        /// <param name="signal">The signal used by the operation.</param>
        internal static void DrainSignal(AutoResetEvent signal)
        {
            if (signal == null)
            {
                return;
            }

            try
            {
                while (signal.WaitOne(0))
                {
                }
            }
            catch
            {
            }
        }

        #endregion

        #region Private

        /// <summary>
        /// Adds dev disk watchers.
        /// </summary>
        /// <param name="watchers">The watchers used by the operation.</param>
        /// <param name="possibleChangeGate">The rate-limited signal for storage changes.</param>
        private static void AddDevDiskWatchers(List<FileSystemWatcher> watchers, PossibleChangeSignalGate possibleChangeGate)
        {
            if (watchers == null || !Directory.Exists(DevDiskPath))
            {
                return;
            }

            AddWatcher(watchers, CreateWatcher(DevDiskPath, IsRelevantDevDiskDirectory, possibleChangeGate));

            AddWatcher(watchers, CreateWatcher(Path.Combine(DevDiskPath, "by-id"       ), IsRelevantDevDiskEntry, possibleChangeGate));
            AddWatcher(watchers, CreateWatcher(Path.Combine(DevDiskPath, "by-label"    ), IsRelevantDevDiskEntry, possibleChangeGate));
            AddWatcher(watchers, CreateWatcher(Path.Combine(DevDiskPath, "by-partlabel"), IsRelevantDevDiskEntry, possibleChangeGate));
            AddWatcher(watchers, CreateWatcher(Path.Combine(DevDiskPath, "by-partuuid" ), IsRelevantDevDiskEntry, possibleChangeGate));
            AddWatcher(watchers, CreateWatcher(Path.Combine(DevDiskPath, "by-path"     ), IsRelevantDevDiskEntry, possibleChangeGate));
            AddWatcher(watchers, CreateWatcher(Path.Combine(DevDiskPath, "by-uuid"     ), IsRelevantDevDiskEntry, possibleChangeGate));
        }

        /// <summary>
        /// Adds watcher.
        /// </summary>
        /// <param name="watchers">The watchers used by the operation.</param>
        /// <param name="watcher">The watcher used by the operation.</param>
        private static void AddWatcher(List<FileSystemWatcher> watchers, FileSystemWatcher watcher)
        {
            if (watchers == null || watcher == null)
            {
                return;
            }

            watchers.Add(watcher);
        }

        /// <summary>
        /// Determines whether relevant dev entry.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsRelevantDevEntry(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                return false;
            }

            return StartsWithStoragePrefix(name, "sd"    , true )
                || StartsWithStoragePrefix(name, "hd"    , true )
                || StartsWithStoragePrefix(name, "vd"    , true )
                || StartsWithStoragePrefix(name, "xvd"   , true )
                || StartsWithStoragePrefix(name, "sr"    , false)
                || StartsWithStoragePrefix(name, "nvme"  , false)
                || StartsWithStoragePrefix(name, "mmcblk", false)
                || StartsWithStoragePrefix(name, "pmem"  , false)
                || StartsWithStoragePrefix(name, "dasd"  , true );
        }

        /// <summary>
        /// Starts s with storage prefix.
        /// </summary>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <param name="prefix">The prefix used by the operation.</param>
        /// <param name="requireLetterAfterPrefix">The require letter after prefix used by the operation.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool StartsWithStoragePrefix(string name, string prefix, bool requireLetterAfterPrefix)
        {
            if (name.Length <= prefix.Length || !name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            char next = name[prefix.Length];

            return requireLetterAfterPrefix
                 ? IsAsciiLetter(next)
                 : char.IsDigit(next);
        }

        /// <summary>
        /// Determines whether ascii letter.
        /// </summary>
        /// <param name="value">The value to use for is ascii letter.</param>
        /// <returns>
        /// <see langword="true"/> when the requested condition is satisfied; otherwise, <see langword="false"/>.
        /// </returns>
        private static bool IsAsciiLetter(char value)
        {
            return (value >= 'a' && value <= 'z') || (value >= 'A' && value <= 'Z');
        }

        /// <summary>
        /// Attempts to update snapshot after settle.
        /// </summary>
        /// <param name="stopSignal">The stop signal used by the operation.</param>
        /// <param name="possibleChangeSignal">The possible change signal used by the operation.</param>
        /// <param name="previousSnapshot">The previous snapshot used by the operation.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryUpdateSnapshotAfterSettle(WaitHandle stopSignal, AutoResetEvent possibleChangeSignal, ref HashSet<string> previousSnapshot)
        {
            if (!TryReadSettledSnapshot(stopSignal, possibleChangeSignal, out var currentSnapshot))
            {
                return false;
            }

            bool changed = !SetEquals(previousSnapshot, currentSnapshot);

            if (changed)
            {
                previousSnapshot = currentSnapshot;
            }

            return changed;
        }

        /// <summary>
        /// Attempts to read settled snapshot.
        /// </summary>
        /// <param name="stopSignal">The stop signal used by the operation.</param>
        /// <param name="possibleChangeSignal">The possible change signal used by the operation.</param>
        /// <param name="snapshot">When this method returns, contains the snapshot result.</param>
        /// <returns><see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.</returns>
        private static bool TryReadSettledSnapshot(WaitHandle stopSignal, AutoResetEvent possibleChangeSignal, out HashSet<string> snapshot)
        {
            snapshot = null;

            HashSet<string> previousRead = null;

            // Require two identical reads so a burst of uevents is collapsed into one stable topology change.
            for (int i = 0; i < MaxChangeSettleAttempts; ++i)
            {
                if (stopSignal.WaitOne(ChangeSettleDelayMilliseconds))
                {
                    return false;
                }

                // Clear queued hints before reading; any later hint will cause another settle cycle.
                DrainSignal(possibleChangeSignal);

                var currentRead = ReadLinuxStorageChangeSnapshot();

                if (previousRead != null && SetEquals(previousRead, currentRead))
                {
                    snapshot = currentRead;

                    return true;
                }

                previousRead = currentRead;
            }

            snapshot = previousRead ?? ReadLinuxStorageChangeSnapshot();

            return true;
        }

        /// <summary>
        /// Builds sys block device signature.
        /// </summary>
        /// <param name="blockDirectory">The block directory used by the operation.</param>
        /// <param name="name">The human-readable name associated with the target object.</param>
        /// <returns>The constructed sys block device signature value.</returns>
        private static string BuildSysBlockDeviceSignature(string blockDirectory, string name)
        {
            var builder = new StringBuilder();

            builder.Append(name ?? string.Empty);

            builder.Append("|dev=");
            builder.Append(ReadFileString(Path.Combine(blockDirectory, "dev")));

            builder.Append("|size=");
            builder.Append(ReadFileString(Path.Combine(blockDirectory, "size")));

            builder.Append("|removable=");
            builder.Append(ReadFileString(Path.Combine(blockDirectory, "removable")));

            builder.Append("|ro=");
            builder.Append(ReadFileString(Path.Combine(blockDirectory, "ro")));

            builder.Append("|diskseq=");
            builder.Append(ReadFileString(Path.Combine(blockDirectory, "diskseq")));

            var partitions = ReadPartitionSignatures(blockDirectory);

            foreach (var partition in partitions)
            {
                builder.Append("|part=");
                builder.Append(partition);
            }

            return builder.ToString();
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the possible change signal gate implementation used by the hardware monitoring system.
        /// </summary>
        internal sealed class PossibleChangeSignalGate
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="PossibleChangeSignalGate"/> class.
            /// </summary>
            /// <param name="signal">The signal used by the operation.</param>
            public PossibleChangeSignalGate(AutoResetEvent signal)
            {
                _signal = signal;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the signal state associated with this instance.
            /// </summary>
            private readonly AutoResetEvent _signal;

            /// <summary>
            /// Stores the limiter state associated with this instance.
            /// </summary>
            private readonly SignalRateLimiter _limiter = new();

            #endregion

            #region Public

            /// <summary>
            /// Processes signal for the possible change signal gate component.
            /// </summary>
            public void Signal()
            {
                if (_limiter.TryAccept())
                {
                    SignalPossibleChange(_signal);
                }
            }

            #endregion
        }

        /// <summary>
        /// Provides the signal rate limiter implementation used by the hardware monitoring system.
        /// </summary>
        internal sealed class SignalRateLimiter
        {
            #region Fields

            /// <summary>
            /// Synchronizes access to state shared by concurrent operations.
            /// </summary>
            private readonly object _syncRoot = new();

            /// <summary>
            /// Stores the last signal utc state associated with this instance.
            /// </summary>
            private DateTime _lastSignalUtc = DateTime.MinValue;

            #endregion

            #region Public

            /// <summary>
            /// Attempts to accept a signal at the current UTC time.
            /// </summary>
            /// <returns>
            /// <see langword="true"/> when the operation succeeds; otherwise, <see langword="false"/>.
            /// </returns>
            public bool TryAccept() => TryAccept(DateTime.UtcNow);

            #endregion

            #region Internal

            /// <summary>
            /// Records a signal when the minimum interval has elapsed.
            /// </summary>
            /// <param name="nowUtc">The UTC time of the current signal.</param>
            /// <returns>Whether the signal was accepted.</returns>
            internal bool TryAccept(DateTime nowUtc)
            {
                lock (_syncRoot)
                {
                    if (_lastSignalUtc != DateTime.MinValue
                     && (nowUtc - _lastSignalUtc).TotalMilliseconds < WatcherSignalMinimumIntervalMilliseconds)
                    {
                        return false;
                    }

                    _lastSignalUtc = nowUtc;

                    return true;
                }
            }

            #endregion
        }

        #endregion
    }
}
