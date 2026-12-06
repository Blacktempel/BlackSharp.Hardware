// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Hardware.Abstractions;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using System.Globalization;

namespace BlackSharp.Hardware.SuperIO.FanControl
{
    /// <summary>
    /// Synchronizes mutable mainboard fan-control channel collections while preserving existing channel instances.
    /// </summary>
    public static class MainboardFanControlCollection
    {
        #region Public

        /// <summary>
        /// Replaces the logical contents of a target collection with a source snapshot and updates matching target
        /// instances in place.
        /// </summary>
        /// <param name="target">The mutable collection to update.</param>
        /// <param name="source">The latest channel snapshot.</param>
        public static void Synchronize(
            List<MainboardFanControlChannel> target,
            IReadOnlyList<MainboardFanControlChannel> source)
        {
            if (target == null)
            {
                throw new ArgumentNullException(nameof(target));
            }

            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            var existingControls = new Dictionary<string, MainboardFanControlChannel>(StringComparer.OrdinalIgnoreCase);

            // Preserve existing channel objects by control ID so UI bindings and requested values survive rediscovery.
            foreach (var control in target)
            {
                var controlID = GetControlID(control);

                if (!existingControls.ContainsKey(controlID))
                {
                    existingControls.Add(controlID, control);
                }
            }

            var uniqueSourceControls = new List<MainboardFanControlChannel>(source.Count);
            var sourceIndexes        = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            // Deduplicate discovered channels by stable ID while preferring a source that can perform writes.
            foreach (var sourceControl in source)
            {
                var controlID = GetControlID(sourceControl);

                if (sourceIndexes.TryGetValue(controlID, out var existingIndex))
                {
                    var existingSourceControl =
                        uniqueSourceControls[existingIndex];

                    if (!existingSourceControl.HasWritePath && sourceControl.HasWritePath)
                    {
                        uniqueSourceControls[existingIndex] = sourceControl;
                    }

                    continue;
                }

                sourceIndexes.Add(controlID, uniqueSourceControls.Count);
                uniqueSourceControls.Add(sourceControl);
            }

            var synchronizedControls = new List<MainboardFanControlChannel>(uniqueSourceControls.Count);

            // Reuse established channel objects and copy the latest discovered state into each one.
            foreach (var sourceControl in uniqueSourceControls)
            {
                var controlID = GetControlID(sourceControl);

                if (existingControls.TryGetValue(controlID, out var targetControl))
                {
                    Copy(sourceControl, targetControl);

                    synchronizedControls.Add(targetControl);
                }
                else
                {
                    synchronizedControls.Add(sourceControl);
                }
            }

            target.Clear();

            target.AddRange(synchronizedControls);
        }

        #endregion

        #region Private

        /// <summary>
        /// Processes copy for the mainboard fan control collection component.
        /// </summary>
        /// <param name="source">The source object or buffer from which data is copied.</param>
        /// <param name="target">The logical processor targeted by the operation.</param>
        private static void Copy(MainboardFanControlChannel source, MainboardFanControlChannel target)
        {
            // Copy discovery metadata into the retained channel object without replacing its observable identity.
            target.ChipIndex                   = source.ChipIndex;
            target.Vendor                      = source.Vendor;
            target.Chip                        = source.Chip;
            target.VendorName                  = source.VendorName;
            target.ChipName                    = source.ChipName;
            target.ProfileName                 = source.ProfileName;
            target.BoardVendor                 = source.BoardVendor;
            target.BoardName                   = source.BoardName;
            target.RawChipID                   = source.RawChipID;
            target.RequiredRawChipID           = source.RequiredRawChipID;
            target.FanControlWriteKind         = source.FanControlWriteKind;
            target.FanControlTransport         = source.FanControlTransport;
            target.ChannelID                   = source.ChannelID;
            target.SensorID                    = source.SensorID;
            target.LocalizedName               = source.LocalizedName;
            target.ControlFamily               = source.ControlFamily;
            target.WriteSafetyNote             = source.WriteSafetyNote;
            target.ChannelIndex                = source.ChannelIndex;
            target.CurrentDutyRegister         = source.CurrentDutyRegister;
            target.ManualDutyRegister          = source.ManualDutyRegister;
            target.ModeRegister                = source.ModeRegister;
            target.TemperatureSourceRegister   = source.TemperatureSourceRegister;
            target.TargetTemperatureRegister   = source.TargetTemperatureRegister;
            target.StepUpTimeRegister          = source.StepUpTimeRegister;
            target.StepDownTimeRegister        = source.StepDownTimeRegister;
            target.StopOutputRegister          = source.StopOutputRegister;
            target.StartOutputRegister         = source.StartOutputRegister;
            target.StopTimeRegister            = source.StopTimeRegister;
            target.CriticalTemperatureRegister = source.CriticalTemperatureRegister;
            target.CurrentDutyRaw              = source.CurrentDutyRaw;
            target.ManualDutyRaw               = source.ManualDutyRaw;
            target.CurrentDutyPercent          = source.CurrentDutyPercent;
            target.ManualDutyPercent           = source.ManualDutyPercent;
            target.TemperatureSourceRaw        = source.TemperatureSourceRaw;
            target.TemperatureSourceName       = source.TemperatureSourceName;
            target.TargetTemperatureRaw        = source.TargetTemperatureRaw;
            target.TargetTemperatureCelsius    = source.TargetTemperatureCelsius;
            target.StepUpTimeRaw               = source.StepUpTimeRaw;
            target.StepDownTimeRaw             = source.StepDownTimeRaw;
            target.StopOutputRaw               = source.StopOutputRaw;
            target.StartOutputRaw              = source.StartOutputRaw;
            target.StopTimeRaw                 = source.StopTimeRaw;
            target.CriticalTemperatureRaw      = source.CriticalTemperatureRaw;
            target.CriticalTemperatureCelsius  = source.CriticalTemperatureCelsius;
            target.CurrentMode                 = source.CurrentMode;
            target.SupportedModes              = source.SupportedModes;
            target.Registers                   = source.Registers;
            target.CurvePoints                 = source.CurvePoints;
            target.IsWriteRestricted           = source.IsWriteRestricted;
            target.CanSetManualDuty            = source.CanSetManualDuty;
            target.CanSetAutomaticMode         = source.CanSetAutomaticMode;
            target.CanSetCurvePoints           = source.CanSetCurvePoints;
            target.CanSetConfiguration         = source.CanSetConfiguration;
        }

        /// <summary>
        /// Retrieves control ID.
        /// </summary>
        /// <param name="control">The control used by the operation.</param>
        /// <returns>The requested control ID.</returns>
        private static string GetControlID(MainboardFanControlChannel control)
        {
            if (!string.IsNullOrWhiteSpace(control.ChannelID))
            {
                return control.ChannelID;
            }

            return HardwareIDUtilities.CombineSegments(
                control.ChipIndex.ToString(CultureInfo.InvariantCulture),
                control.ChannelIndex.ToString(CultureInfo.InvariantCulture),
                control.Name,
                control.SensorID);
        }

        #endregion
    }
}
