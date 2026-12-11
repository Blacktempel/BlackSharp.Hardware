// SPDX-License-Identifier: MPL-2.0

using BlackSharp.Driver.Interop.Enums;
using BlackSharp.Driver.Interop.Structures;
using BlackSharp.Driver.Mainboard;
using BlackSharp.Driver.Models;
using BlackSharp.Hardware.Abstractions.Enums;
using BlackSharp.Hardware.Abstractions.Interfaces;
using BlackSharp.Hardware.SuperIO.Access;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D;
using BlackSharp.Hardware.SuperIO.BoardProfiles.Msi.Nct6687D.Exact;
using BlackSharp.Hardware.SuperIO.FanControl;
using BlackSharp.Hardware.SuperIO.FanControl.Models;
using BlackSharp.Hardware.SuperIO.FanControl.Provider;
using BlackSharp.Hardware.SuperIO.Identity;
using BlackSharp.Hardware.SuperIO.Models;
using BlackSharp.Hardware.SuperIO.Profiles;
using BlackSharp.Hardware.SuperIO.Provider;
using BlackSharp.Hardware.SuperIO.Reader;

namespace BlackSharp.Hardware.SuperIO.Tests.FanControl
{
    /// <summary>
    /// Verifies the behavior of super I/O fan control.
    /// </summary>
    [TestClass]
    public sealed class SuperIOFanControlTests
    {
        #region Fields

        /// <summary>
        /// Stores the known ITE87 models entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_ite879xModels =
        {
            MainboardChipModel.IteIT8790E,
            MainboardChipModel.IteIT8791E,
            MainboardChipModel.IteIT8792E,
            MainboardChipModel.IteIT8795E,
            MainboardChipModel.IteIT8799F,
        };

        /// <summary>
        /// Stores the known W83667HG models entries used by this component.
        /// </summary>
        private static readonly MainboardChipModel[] s_w83667HgModels =
        {
            MainboardChipModel.WinbondW83667HGA,
            MainboardChipModel.WinbondW83667HGB,
            MainboardChipModel.WinbondW83667HGI,
            MainboardChipModel.WinbondW83667HGIA,
            MainboardChipModel.WinbondW83667HGIB,
        };

        #endregion

        #region Public

        /// <summary>
        /// Verifies that ITE87 fan controls are writable like the other extended ITE PWM families.
        /// </summary>
        [TestMethod]
        public void Ite879xFanControlsAreWritableLikeTheOtherExtendedItePwmFamilies()
        {
            // Act and assert
            foreach (var model in s_ite879xModels)
            {
                var access = new TestMainboardChipAccess(CreateIteChip(model));

                access.SetRuntimeRegister(0x15, 0x20);
                access.SetRuntimeRegister(0xAF, 0x40);

                var controls = new IteFanControlProvider().GetFanControls(access, access.Chips[0]);

                Assert.AreEqual(6, controls.Count, model.ToString());

                Assert.IsTrue(controls.All(control => control.CanSetManualDuty)   , model.ToString());
                Assert.IsTrue(controls.All(control => control.CanSetAutomaticMode), model.ToString());

                Assert.IsFalse(controls.Any(control => control.IsWriteRestricted), model.ToString());

                Assert.IsTrue(controls.All(control => control.SupportedModes.Contains(MainboardFanControlMode.ManualDuty))          , model.ToString());
                Assert.IsTrue(controls.All(control => control.SupportedModes.Contains(MainboardFanControlMode.AutomaticTemperature)), model.ToString());
                Assert.IsTrue(controls.All(control => control.Registers.Any(register => register.CanWrite))                         , model.ToString());
            }
        }

        /// <summary>
        /// Verifies that ITE87 manual and automatic writes use the validated ITE PWM register sequence.
        /// </summary>
        [TestMethod]
        public void Ite879xManualAndAutomaticWritesUseTheValidatedItePwmRegisterSequence()
        {
            // Arrange
            var chip   = CreateIteChip(MainboardChipModel.IteIT8792E);
            var access = new TestMainboardChipAccess(chip);

            var backend = new SuperIOFanControlBackend(access, new ISuperIOSensorProvider[] { new IteFanControlProvider() }, new SuperIOFanControlOptions { EnableFanControlWrites = true, Mainboard = new MainboardIdentity("GIGABYTE", "Z170X-Gaming"), BoardProfiles = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance }, });

            access.SetRuntimeRegister(0x15, 0x20);

            var controls = backend.GetFanControls(chip);

            // Act
            var control = controls.Single(item => item.ChannelID == "ITE.PWM1");

            // Assert
            Assert.IsTrue(control.CanSetManualDuty);
            Assert.IsTrue(control.CanSetAutomaticMode);
            Assert.IsTrue(backend.TrySetManualFanDutyPercent(control, 50));

            Assert.AreEqual(0xC0, access.GetRuntimeRegister(0x15));

            Assert.IsTrue(backend.TrySetAutomaticFanControl(control));

            Assert.AreEqual(0x40, access.GetRuntimeRegister(0x15));
        }

        /// <summary>
        /// Verifies that W83667HG fan controls use the modern Winbond write path.
        /// </summary>
        [TestMethod]
        public void W83667HgFanControlsUseTheModernWinbondWritePath()
        {
            // Act and assert
            foreach (var model in s_w83667HgModels)
            {
                var chip     = CreateWinbondChip(model);
                var access   = new TestMainboardChipAccess(chip);
                var provider = new WinbondFanControlProvider();

                access.SetRuntimeRegister(0x102, 0x75);

                var controls = provider.GetFanControls(access, chip);

                Assert.AreEqual(5, controls.Count, model.ToString());

                Assert.IsTrue(controls.All(control => control.CanSetManualDuty)   , model.ToString());
                Assert.IsTrue(controls.All(control => control.CanSetAutomaticMode), model.ToString());

                Assert.IsFalse(controls.Any(control => control.IsWriteRestricted), model.ToString());

                Assert.IsTrue(provider.TrySetManualFanDuty(access, chip, "WINBOND.PWM1", 0x80), model.ToString());

                Assert.AreEqual(0x05, access.GetRuntimeRegister(0x102), model.ToString());
                Assert.AreEqual(0x80, access.GetRuntimeRegister(0x109), model.ToString());

                Assert.IsTrue(provider.TrySetAutomaticFanControl(access, chip, "WINBOND.PWM1"), model.ToString());

                Assert.AreEqual(0x15, access.GetRuntimeRegister(0x102), model.ToString());
            }
        }

        /// <summary>
        /// Verifies that a rejected driver register write is not reported as a successful fan-control change.
        /// </summary>
        [TestMethod]
        public void FanControlWritesReportDriverFailure()
        {
            // Arrange
            var iteChip   = CreateIteChip(MainboardChipModel.IteIT8792E);
            var iteAccess = new TestMainboardChipAccess(iteChip) { RejectedRuntimeWriteRegister = 0x15 };

            var winbondChip   = CreateWinbondChip(MainboardChipModel.WinbondW83667HGA);
            var winbondAccess = new TestMainboardChipAccess(winbondChip) { RejectedRuntimeWriteRegister = 0x102 };

            // Act
            bool iteSucceeded     = new IteFanControlProvider    ().TrySetManualFanDuty(iteAccess    , iteChip    , "ITE.PWM1"    , 0x80);
            bool winbondSucceeded = new WinbondFanControlProvider().TrySetManualFanDuty(winbondAccess, winbondChip, "WINBOND.PWM1", 0x80);

            // Assert
            Assert.IsFalse(iteSucceeded);
            Assert.IsFalse(winbondSucceeded);

            Assert.AreEqual(0, iteAccess.RuntimeRegisterWrites.Count);
            Assert.AreEqual(0, winbondAccess.RuntimeRegisterWrites.Count);
        }

        /// <summary>
        /// Verifies that IT8720F manual duty clears automatic mode and that both restore paths use the original temperature map.
        /// </summary>
        [TestMethod]
        public void Ite8720FManualAndAutomaticWritesUseThePrimaryItePwmRegisterSequence()
        {
            // Arrange
            var chip   = CreateIteChip(MainboardChipModel.IteIT8720F);
            var access = new TestMainboardChipAccess(chip);

            var backend = new SuperIOFanControlBackend(access, new ISuperIOSensorProvider[] { new IteFanControlProvider() }, new SuperIOFanControlOptions { EnableFanControlWrites = true, Mainboard = new MainboardIdentity("GIGABYTE", "GA-990XA-UD3"), BoardProfiles = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance }, });

            access.SetRuntimeRegister(0x13, 0x73);
            access.SetRuntimeRegister(0x14, 0xD7);
            access.SetRuntimeRegister(0x15, 0x81);
            access.SetRuntimeRegister(0x16, 0x80);
            access.SetRuntimeRegister(0x17, 0x7F);

            var controls = backend.GetFanControls(chip);

            var control  = controls.Single(item => item.ChannelID == "ITE.PWM1");
            var second   = controls.Single(item => item.ChannelID == "ITE.PWM2");
            var bypass   = controls.Single(item => item.ChannelID == "ITE.PWM3");

            // Act
            var manualSet    = backend.TrySetManualFanDutyPercent(control, 50);
            var rawManual    = access.GetRuntimeRegister(0x15);

            var rediscovered = backend.GetFanControls(chip).Single(item => item.ChannelID == "ITE.PWM1");

            var automaticSet = backend.TrySetAutomaticFanControl(rediscovered);
            var rawAutomatic = access.GetRuntimeRegister(0x15);

            var modeSet      = backend.TrySetFanControlMode(rediscovered, MainboardFanControlMode.ManualDuty);
            var rawMode      = access.GetRuntimeRegister(0x15);
            var restored     = backend.TryRestoreFanControl(rediscovered);

            // Assert
            Assert.AreEqual(3, controls.Count);

            Assert.IsTrue(control.CanSetManualDuty && control.CanSetAutomaticMode && !control.IsWriteRestricted);

            Assert.AreEqual(MainboardFanControlMode.AutomaticTemperature, control.CurrentMode);
            Assert.AreEqual(MainboardFanControlMode.AutomaticTemperature, second.CurrentMode);

            Assert.IsNull(control.CurrentDutyPercent);
            Assert.IsNull(control.Registers.Single().ValuePercent);

            Assert.IsFalse(bypass.CanSetManualDuty || bypass.CanSetAutomaticMode);

            Assert.AreEqual(100.0, bypass.CurrentDutyPercent);

            Assert.IsTrue(rediscovered.CanSetAutomaticMode);

            Assert.AreEqual(MainboardFanControlMode.ManualDuty, rediscovered.CurrentMode);
            Assert.AreEqual((byte)0x40, rediscovered.CurrentDutyRaw);

            Assert.IsTrue(manualSet && automaticSet && modeSet && restored);

            Assert.AreEqual(0x40, rawManual);
            Assert.AreEqual(0x81, rawAutomatic);
            Assert.AreEqual(0x7F, rawMode);
            Assert.AreEqual(0x81, access.GetRuntimeRegister(0x15));
            Assert.AreEqual(0x73, access.GetRuntimeRegister(0x13));
            Assert.AreEqual(0xD7, access.GetRuntimeRegister(0x14));
            Assert.AreEqual(0x80, access.GetRuntimeRegister(0x16));
            Assert.AreEqual(0x7F, access.GetRuntimeRegister(0x17));

            CollectionAssert.AreEqual(new ushort[] { 0x15, 0x15, 0x15, 0x15 }, access.RuntimeRegisterWrites.Select(write => write.Key).ToArray());
        }

        /// <summary>
        /// Verifies that IT8720F restores raw manual duty and rejects switching to an unknown automatic configuration.
        /// </summary>
        [TestMethod]
        public void Ite8720FManualDutyRestoreDoesNotInventAnAutomaticSetting()
        {
            // Arrange
            var chip    = CreateIteChip(MainboardChipModel.IteIT8720F);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new IteFanControlProvider());

            access.SetRuntimeRegister(0x13, 0x71);
            access.SetRuntimeRegister(0x14, 0xD0);
            access.SetRuntimeRegister(0x15, 0x25);
            access.SetRuntimeRegister(0x16, 0x80);

            var controls = backend.GetFanControls(chip);
            var control  = controls.Single(item => item.ChannelID == "ITE.PWM1");
            var bypass   = controls.Single(item => item.ChannelID == "ITE.PWM2");

            // Act
            var automaticSet = backend.TrySetAutomaticFanControl(control);
            var manualSet    = backend.TrySetManualFanDutyPercent(control, 60);
            var bypassSet    = backend.TrySetManualFanDutyPercent(bypass, 80);
            var restored     = backend.TryRestoreFanControl(control);

            // Assert
            Assert.IsFalse(control.CanSetAutomaticMode);
            Assert.IsFalse(automaticSet);
            Assert.IsFalse(bypassSet);

            Assert.AreEqual(MainboardFanControlMode.Off, bypass.CurrentMode);
            Assert.AreEqual(0.0, bypass.CurrentDutyPercent);

            Assert.IsTrue(manualSet && restored);

            Assert.AreEqual(0x25, access.GetRuntimeRegister(0x15));
            Assert.AreEqual(0x80, access.GetRuntimeRegister(0x16));
        }

        /// <summary>
        /// Verifies that a live automatic state enables restoration only for a writable channel.
        /// </summary>
        /// <param name="allowWrites">Whether the backend allows fan-control writes.</param>
        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void Ite8720FRefreshPreservesWritePolicyWhenAutomaticModeAppears(bool allowWrites)
        {
            // Arrange
            var chip    = CreateIteChip(MainboardChipModel.IteIT8720F);
            var access  = new TestMainboardChipAccess(chip);

            var backend = new SuperIOFanControlBackend(
                access,
                new ISuperIOSensorProvider[] { new IteFanControlProvider() },
                new SuperIOFanControlOptions
                {
                    EnableFanControlWrites    = allowWrites,
                    BoardProfiles             = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance },
                    MainboardIdentityProvider = NullMainboardIdentityProvider.Instance,
                });

            access.SetRuntimeRegister(0x13, 0x73);
            access.SetRuntimeRegister(0x14, 0xD7);
            access.SetRuntimeRegister(0x15, 0x25);

            var controls         = backend.GetFanControls(chip);
            var control          = controls.Single(item => item.ChannelID == "ITE.PWM1");
            var hadAutomaticMode = control.CanSetAutomaticMode;

            access.SetRuntimeRegister(0x15, 0x82);

            // Act
            var refreshed = backend.TryRefreshFanControlStates(chip, controls);

            // Assert
            Assert.IsFalse(hadAutomaticMode);
            Assert.IsTrue(refreshed);

            Assert.AreEqual(MainboardFanControlMode.AutomaticTemperature, control.CurrentMode);
            Assert.AreEqual(allowWrites, control.CanSetAutomaticMode);
            Assert.AreEqual(allowWrites, control.SupportedModes.Contains(MainboardFanControlMode.AutomaticTemperature));

            Assert.IsEmpty(access.RuntimeRegisterWrites);
        }

        /// <summary>
        /// Verifies that IT8720F writes require a readable initial PWM byte.
        /// </summary>
        [TestMethod]
        public void Ite8720FRequiresReadableInitialPWMState()
        {
            // Arrange
            var chip    = CreateIteChip(MainboardChipModel.IteIT8720F);
            var access  = new TestMainboardChipAccess(chip) { RejectedRuntimeReadRegister = 0x15 };
            var backend = CreateFanControlBackend(access, new IteFanControlProvider());

            access.SetRuntimeRegister(0x13, 0x73);
            access.SetRuntimeRegister(0x14, 0xD7);
            access.SetRuntimeRegister(0x15, 0x82);

            var controls = backend.GetFanControls(chip);
            var control  = controls.Single(item => item.ChannelID == "ITE.PWM1");

            access.RejectedRuntimeReadRegister = null;

            // Act
            var setWithoutSnapshot = backend.TrySetManualFanDutyPercent(control, 60);
            var refreshed          = backend.TryRefreshFanControlStates(chip, controls);
            var rediscovered       = backend.GetFanControls(chip).Single(item => item.ChannelID == "ITE.PWM1");
            var setWithSnapshot    = backend.TrySetManualFanDutyPercent(rediscovered, 60);
            var restored           = backend.TryRestoreFanControl(rediscovered);

            // Assert
            Assert.IsTrue(control.IsWriteRestricted);
            Assert.IsFalse(setWithoutSnapshot);
            Assert.IsFalse(refreshed);
            Assert.IsFalse(rediscovered.IsWriteRestricted);
            Assert.IsTrue(setWithSnapshot);
            Assert.IsTrue(restored);

            Assert.AreEqual(0x82, access.GetRuntimeRegister(0x15));

            Assert.HasCount(2, access.RuntimeRegisterWrites);
        }

        /// <summary>
        /// Verifies that ITE fan controls remain read only when writes are disabled by options.
        /// </summary>
        [TestMethod]
        public void IteFanControlsRemainReadOnlyWhenWritesAreDisabledByOptions()
        {
            // Arrange
            var chip   = CreateIteChip(MainboardChipModel.IteIT8799F);
            var access = new TestMainboardChipAccess(chip);

            var backend = new SuperIOFanControlBackend(access, new ISuperIOSensorProvider[] { new IteFanControlProvider() }, new SuperIOFanControlOptions { Mainboard = new MainboardIdentity("GIGABYTE", "Z170X-Gaming"), BoardProfiles = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance }, });

            // Act
            var control = backend.GetFanControls(chip).Single(item => item.ChannelID == "ITE.PWM1");

            // Assert
            Assert.IsFalse(control.CanSetManualDuty);
            Assert.IsFalse(control.CanSetAutomaticMode);

            Assert.IsTrue(control.IsWriteRestricted);

            Assert.IsFalse(backend.TrySetManualFanDutyPercent(control, 50));
        }

        /// <summary>
        /// Verifies that NCT6687DR manual duty writes mode bit and duty inside the configuration phase.
        /// </summary>
        [TestMethod]
        public void Nct6687DRManualDutyWritesModeBitAndDutyInsideTheConfigurationPhase()
        {
            // Arrange
            var chip     = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access   = new TestMainboardChipAccess(chip);
            var clock    = new ManualNuvotonFanControlClock();
            var provider = new NuvotonNct6687DFanControlProvider(clock);

            access.SetRuntimeRegister(0xA00, 0xA0);
            access.SetRuntimeRegister(0xA01, 0x12);
            ConfigureNct6687DREngineStatusTransitions(access);

            // Act
            var result = provider.TrySetManualFanDuty(access, chip, "NCT6687DR.PWM1", 0x80);

            // Assert
            Assert.IsTrue(result);

            CollectionAssert.AreEqual(
                new ushort[] { 0xA01, 0xA00, 0xA28, 0xA01 },
                access.RuntimeRegisterWrites.Select(write => write.Key).ToArray());

            Assert.AreEqual(0xD2, access.GetRuntimeRegister(0xA01));
            Assert.AreEqual(0xA1, access.GetRuntimeRegister(0xA00));
            Assert.AreEqual(0x80, access.GetRuntimeRegister(0xA28));
            Assert.AreEqual(TimeSpan.FromMilliseconds(20), clock.Elapsed);
        }

        /// <summary>
        /// Verifies that NCT6687DR uses a successful status read to confirm the fan configuration.
        /// </summary>
        /// <param name="status">The engine status after the failed status read.</param>
        /// <param name="accepted">Whether the engine status confirms the configuration.</param>
        [DataRow(0x20, true)]
        [DataRow(0x00, false)]
        [DataRow(0x30, false)]
        [TestMethod]
        public void Nct6687DRCompletionRequiresACheckedStatus(int status, bool accepted)
        {
            // Arrange
            var chip     = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access   = new TestMainboardChipAccess(chip);
            var clock    = new ManualNuvotonFanControlClock();
            var provider = new NuvotonNct6687DFanControlProvider(clock);

            access.SetRuntimeRegister(0xCF8, 0x08);

            access.RuntimeRegisterWritten = (register, value) =>
            {
                if (register == 0xA01 && (value & 0x40) != 0)
                {
                    access.NextRejectedRuntimeReadRegister = 0xCF8;
                    access.RejectedRuntimeWriteRegister    = 0xA01;
                    access.SetRuntimeRegister(0xCF8, (byte)status);
                }
            };

            // Act
            var result = provider.TrySetManualFanDuty(access, chip, "NCT6687DR.PWM1", 0x80);

            // Assert
            Assert.AreEqual(accepted, result);

            Assert.IsNull(access.NextRejectedRuntimeReadRegister);

            Assert.IsTrue(access.RuntimeRegisterWrites.Any(write => write.Key == 0xA01 && (write.Value & 0x40) != 0));

            // A failed read adds one poll delay. A missing completion status consumes the full timeout.
            Assert.AreEqual(TimeSpan.FromMilliseconds(status == 0 ? 1010 : 11), clock.Elapsed);
        }

        /// <summary>
        /// Verifies that NCT6687DR sends no configuration request when the engine status is unavailable.
        /// </summary>
        [TestMethod]
        public void Nct6687DRStartRequiresReadableIdleStatus()
        {
            // Arrange
            var chip     = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access   = new TestMainboardChipAccess(chip) { RejectedRuntimeReadRegister = 0xCF8 };
            var clock    = new ManualNuvotonFanControlClock();
            var provider = new NuvotonNct6687DFanControlProvider(clock);

            // Act
            var result = provider.TrySetManualFanDuty(access, chip, "NCT6687DR.PWM1", 0x80);

            // Assert
            Assert.IsFalse(result);

            Assert.IsEmpty(access.RuntimeRegisterWrites);

            Assert.AreEqual(TimeSpan.FromSeconds(1), clock.Elapsed);
        }

        /// <summary>
        /// Verifies that an engine that stays idle after the configuration request prevents the duty write.
        /// </summary>
        [TestMethod]
        public void Nct6687DRStartTimesOutWhenEngineDoesNotEnterConfiguration()
        {
            // Arrange
            var chip     = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access   = new TestMainboardChipAccess(chip);
            var clock    = new ManualNuvotonFanControlClock();
            var provider = new NuvotonNct6687DFanControlProvider(clock);

            // Act
            var result = provider.TrySetManualFanDuty(access, chip, "NCT6687DR.PWM1", 0x80);

            // Assert
            Assert.IsFalse(result);

            CollectionAssert.AreEqual(new ushort[] { 0xA01 }, access.RuntimeRegisterWrites.Select(write => write.Key).ToArray());
            Assert.AreEqual((byte)0x80, access.GetRuntimeRegister(0xA01));
            Assert.AreEqual(TimeSpan.FromMilliseconds(1010), clock.Elapsed);
        }

        /// <summary>
        /// Verifies that NCT6687DR manual mode writes existing manual duty inside the configuration phase.
        /// </summary>
        [TestMethod]
        public void Nct6687DRManualModeWritesExistingManualDutyInsideTheConfigurationPhase()
        {
            // Arrange
            var chip     = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access   = new TestMainboardChipAccess(chip);
            var provider = new NuvotonNct6687DFanControlProvider(new ManualNuvotonFanControlClock());

            access.SetRuntimeRegister(0xA00, 0xA0);
            access.SetRuntimeRegister(0xA01, 0x12);
            access.SetRuntimeRegister(0xA28, 0x66);
            ConfigureNct6687DREngineStatusTransitions(access);

            // Act
            var result = provider.TrySetFanControlMode(access, chip, "NCT6687DR.PWM1", MainboardFanControlMode.ManualDuty);

            // Assert
            Assert.IsTrue(result);

            CollectionAssert.AreEqual(
                new ushort[] { 0xA01, 0xA00, 0xA28, 0xA01 },
                access.RuntimeRegisterWrites.Select(write => write.Key).ToArray());
            Assert.AreEqual(0xD2, access.GetRuntimeRegister(0xA01));
            Assert.AreEqual(0xA1, access.GetRuntimeRegister(0xA00));
            Assert.AreEqual(0x66, access.GetRuntimeRegister(0xA28));
        }

        /// <summary>
        /// Verifies that NCT6687DR controls expose manual duty separately from current output duty.
        /// </summary>
        [TestMethod]
        public void Nct6687DRControlsExposeManualDutySeparatelyFromCurrentOutputDuty()
        {
            // Arrange
            var chip     = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access   = new TestMainboardChipAccess(chip);
            var provider = new NuvotonNct6687DFanControlProvider();

            access.SetRuntimeRegister(0x160, 0x00);
            access.SetRuntimeRegister(0xA28, 0x99);

            // Act
            var control = provider.GetFanControls(access, CreateNct6687DRMainboard(), chip)
                .Single(item => item.ChannelID == "NCT6687DR.PWM1");

            // Assert
            Assert.AreEqual((byte)0x00, control.CurrentDutyRaw.GetValueOrDefault());
            Assert.AreEqual((byte)0x99, control.ManualDutyRaw.GetValueOrDefault() );
            Assert.AreEqual(0.0       , control.CurrentDutyPercent                );
            Assert.AreEqual(60.0, control.ManualDutyPercent.Value, 0.001);
            Assert.AreEqual((byte)0x00, control.Registers.Single(item => item.Name == "Current duty").RawValue.GetValueOrDefault());
            Assert.AreEqual((byte)0x99, control.Registers.Single(item => item.Name == "Manual duty").RawValue.GetValueOrDefault() );
        }

        /// <summary>
        /// Verifies that NCT6687DR live state refresh updates cached controls in place.
        /// </summary>
        [TestMethod]
        public void Nct6687DRLiveStateRefreshUpdatesCachedControlsInPlace()
        {
            // Arrange
            var chip   = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access = new TestMainboardChipAccess(chip);
            var backend = new SuperIOFanControlBackend(
                access,
                new ISuperIOSensorProvider[] { new NuvotonNct6687DFanControlProvider() },
                new SuperIOFanControlOptions
                {
                    EnableFanControlWrites = true,
                    Mainboard              = CreateNct6687DRMainboard(),
                    BoardProfiles          = new ISuperIOBoardProfile[] { new MsiNct6687DBoardProfile() },
                });

            var controls = backend.GetFanControls(chip);
            var control  = controls.Single(item => item.ChannelID == "NCT6687DR.PWM1");

            access.SetRuntimeRegister(0x160, 0x80);
            access.SetRuntimeRegister(0xA28, 0x70);
            access.SetRuntimeRegister(0xA00, 0x01);
            access.SetRuntimeRegister(0xCF8, 0x28);

            // Act
            var refreshed = backend.TryRefreshFanControlStates(chip, controls);

            // Assert
            Assert.IsTrue(refreshed);

            Assert.AreSame(control, controls.Single(item => item.ChannelID == "NCT6687DR.PWM1"));

            Assert.AreEqual((byte)0x80                        , control.CurrentDutyRaw.GetValueOrDefault()                                                        );
            Assert.AreEqual((byte)0x70                        , control.ManualDutyRaw.GetValueOrDefault()                                                         );
            Assert.AreEqual(MainboardFanControlMode.ManualDuty, control.CurrentMode                                                                               );
            Assert.AreEqual((byte)0x80                        , control.Registers.Single(item => item.Name == "Current duty").RawValue.GetValueOrDefault()        );
            Assert.AreEqual((byte)0x70                        , control.Registers.Single(item => item.Name == "Manual duty").RawValue.GetValueOrDefault()         );
            Assert.AreEqual((byte)0x01                        , control.Registers.Single(item => item.Name == "Manual mode bit").RawValue.GetValueOrDefault()     );
            Assert.AreEqual((byte)0x28                        , control.Registers.Single(item => item.Name == "EC fan engine status").RawValue.GetValueOrDefault());
        }

        /// <summary>
        /// Verifies that Fintek live-state refresh updates cached controls in place.
        /// </summary>
        [TestMethod]
        public void FintekLiveStateRefreshUpdatesCachedControlsInPlace()
        {
            // Arrange
            var chip    = CreateFintekChip(MainboardChipModel.FintekF81865F);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new FintekFanControlProvider());

            access.SetRuntimeRegister(0xA3, 0x20);

            var controls  = backend.GetFanControls(chip);
            var control   = controls.Single(item => item.ChannelID == "FINTEK.PWM1");
            var registers = control.Registers;

            access.SetRuntimeRegister(0xA3, 0x80);

            // Act
            var refreshed = backend.TryRefreshFanControlStates(chip, controls);

            // Assert
            Assert.IsTrue(refreshed);

            Assert.AreSame(control, controls.Single(item => item.ChannelID == "FINTEK.PWM1"));
            Assert.AreSame(registers, control.Registers);

            Assert.AreEqual((byte)0x80                        , control.CurrentDutyRaw.GetValueOrDefault()     );
            Assert.AreEqual(MainboardFanControlMode.ManualDuty, control.CurrentMode                            );
            Assert.AreEqual((byte)0x80                        , registers.Single().RawValue.GetValueOrDefault());
        }

        /// <summary>
        /// Verifies that the three F71882FG-map chip IDs enter manual duty mode and restore every original register.
        /// </summary>
        [TestMethod]
        public void FintekF71882FamilyRestoresModeTargetAndBankAfterManualDuty()
        {
            // Arrange
            foreach (var model in new[]
            {
                MainboardChipModel.FintekF71889ED,
                MainboardChipModel.FintekF71879AF71889A,
                MainboardChipModel.FintekF71878ADF71868AD,
            })
            {
                var chip    = CreateFintekChip(model);
                var access  = new TestMainboardChipAccess(chip);
                var backend = CreateFanControlBackend(access, new FintekFanControlProvider());

                access.SetRuntimeRegister(0x9F, 0x84);
                access.SetRuntimeRegister(0x96, 0xA0);
                access.SetRuntimeRegister(0xA2, 0x12);
                access.SetRuntimeRegister(0xA3, 0x34);
                access.SetRuntimeRegister(0xA4, 0x09);
                access.SetRuntimeRegister(0xA5, 0x1A);

                var controls = backend.GetFanControls(chip);
                var control  = controls.Single(item => item.ChannelID == "FINTEK.PWM1");

                // Act
                var set      = backend.TrySetManualFanDutyPercent(control, 50);
                var mode     = access.GetRuntimeRegister(0x96);
                var bank     = access.GetRuntimeRegister(0x9F);
                var duty     = access.GetRuntimeRegister(0xA3);
                var restored = backend.TryRestoreFanControl(control);

                // Assert
                Assert.AreEqual(MainboardFanControlMode.AutomaticSpeed, control.CurrentMode, model.ToString());
                Assert.AreEqual(model == MainboardChipModel.FintekF71878ADF71868AD ? 4 : 3, controls.Count, model.ToString());
                Assert.AreEqual(50D, control.CurrentDutyPercent.GetValueOrDefault(), model.ToString());

                Assert.IsNull(control.CurrentDutyRaw, model.ToString());

                Assert.IsTrue(control.CanSetAutomaticMode, model.ToString());
                Assert.IsTrue(set, model.ToString());

                Assert.AreEqual((byte)0xA3, mode, model.ToString());
                Assert.AreEqual((byte)0x04, bank, model.ToString());
                Assert.AreEqual((byte)0x80, duty, model.ToString());

                Assert.IsTrue(restored, model.ToString());

                Assert.AreEqual((byte)0xA0, access.GetRuntimeRegister(0x96), model.ToString());
                Assert.AreEqual((byte)0x12, access.GetRuntimeRegister(0xA2), model.ToString());
                Assert.AreEqual((byte)0x34, access.GetRuntimeRegister(0xA3), model.ToString());
                Assert.AreEqual((byte)0x84, access.GetRuntimeRegister(0x9F), model.ToString());

                CollectionAssert.AreEqual(
                    new ushort[] { 0x9F, 0x96, 0xA3, 0x96, 0xA2, 0xA3, 0x9F },
                    access.RuntimeRegisterWrites.Select(write => write.Key).ToArray(),
                    model.ToString());
            }
        }

        /// <summary>
        /// Verifies that restoring one fan preserves another active override and the shared bank selection.
        /// </summary>
        [TestMethod]
        public void FintekF71882FamilyRestoresBankOnlyAfterLastFan()
        {
            // Arrange
            var chip    = CreateFintekChip(MainboardChipModel.FintekF71889ED);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new FintekFanControlProvider());

            access.SetRuntimeRegister(0x9F, 0x80);
            access.SetRuntimeRegister(0x96, 0x00);
            access.SetRuntimeRegister(0xA3, 0x11);
            access.SetRuntimeRegister(0xB3, 0x22);

            var controls = backend.GetFanControls(chip);
            var first    = controls.Single(item => item.ChannelID == "FINTEK.PWM1");
            var second   = controls.Single(item => item.ChannelID == "FINTEK.PWM2");

            // Act
            var firstSet       = backend.TrySetManualFanDutyPercent(first, 40);
            var secondSet      = backend.TrySetManualFanDutyPercent(second, 60);
            var bothMode       = access.GetRuntimeRegister(0x96);
            var firstRestored  = backend.TryRestoreFanControl(first);
            var firstMode      = access.GetRuntimeRegister(0x96);
            var firstBank      = access.GetRuntimeRegister(0x9F);
            var secondRestored = backend.TryRestoreFanControl(second);

            // Assert
            Assert.IsTrue(firstSet);
            Assert.IsTrue(secondSet);

            Assert.AreEqual((byte)0x0F, bothMode);

            Assert.IsTrue(firstRestored);

            Assert.AreEqual((byte)0x0C, firstMode);
            Assert.AreEqual((byte)0x00, firstBank);

            Assert.IsTrue(secondRestored);

            Assert.AreEqual((byte)0x00, access.GetRuntimeRegister(0x96));
            Assert.AreEqual((byte)0x11, access.GetRuntimeRegister(0xA3));
            Assert.AreEqual((byte)0x22, access.GetRuntimeRegister(0xB3));
            Assert.AreEqual((byte)0x80, access.GetRuntimeRegister(0x9F));
        }

        /// <summary>
        /// Verifies that the fourth F71878AD fan can restore its original duty and mode independently of the other channels.
        /// </summary>
        [TestMethod]
        public void FintekF71878ADFourthFanControlRemainsAvailable()
        {
            // Arrange
            var chip    = CreateFintekChip(MainboardChipModel.FintekF71878ADF71868AD);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new FintekFanControlProvider());

            access.SetRuntimeRegister(0x9F, 0x80);
            access.SetRuntimeRegister(0x96, 0x00);
            access.SetRuntimeRegister(0xD2, 0x12);
            access.SetRuntimeRegister(0xD3, 0x34);

            var controls = backend.GetFanControls(chip);
            var fourth   = controls.Single(item => item.ChannelID == "FINTEK.PWM4");

            // Act
            var set      = backend.TrySetManualFanDutyPercent(fourth, 50);
            var mode     = access.GetRuntimeRegister(0x96);
            var duty     = access.GetRuntimeRegister(0xD3);
            var restored = backend.TryRestoreFanControl(fourth);

            // Assert
            Assert.AreEqual(4, controls.Count);

            Assert.IsTrue(set);

            Assert.AreEqual((byte)0xC0, mode);
            Assert.AreEqual((byte)0x80, duty);

            Assert.IsTrue(restored);

            Assert.AreEqual((byte)0x00, access.GetRuntimeRegister(0x96));
            Assert.AreEqual((byte)0x12, access.GetRuntimeRegister(0xD2));
            Assert.AreEqual((byte)0x34, access.GetRuntimeRegister(0xD3));
            Assert.AreEqual((byte)0x80, access.GetRuntimeRegister(0x9F));
        }

        /// <summary>
        /// Verifies that a failed PWM write rolls the mode, target and bank back immediately.
        /// </summary>
        [TestMethod]
        public void FintekF71882FamilyRollsBackFailedManualDutyWrite()
        {
            // Arrange
            var chip    = CreateFintekChip(MainboardChipModel.FintekF71889ED);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new FintekFanControlProvider());

            access.SetRuntimeRegister(0x9F, 0x80);
            access.SetRuntimeRegister(0x96, 0x00);
            access.SetRuntimeRegister(0xA2, 0x12);
            access.SetRuntimeRegister(0xA3, 0x34);

            var control = backend.GetFanControls(chip).Single(item => item.ChannelID == "FINTEK.PWM1");

            access.RuntimeRegisterWritten = (register, value) =>
            {
                if (register == 0xA3 && value != 0x34)
                {
                    throw new IOException("Simulated PWM write failure.");
                }
            };

            // Act
            var set      = backend.TrySetManualFanDutyPercent(control, 50);
            var restored = backend.TryRestoreFanControl(control);

            // Assert
            Assert.IsFalse(set);

            Assert.IsTrue(restored);

            Assert.AreEqual((byte)0x00, access.GetRuntimeRegister(0x96));
            Assert.AreEqual((byte)0x12, access.GetRuntimeRegister(0xA2));
            Assert.AreEqual((byte)0x34, access.GetRuntimeRegister(0xA3));
            Assert.AreEqual((byte)0x80, access.GetRuntimeRegister(0x9F));
        }

        /// <summary>
        /// Verifies that returning to automatic mode restores the saved BIOS settings only once.
        /// </summary>
        [TestMethod]
        public void FintekF71882FamilyAutomaticModeRestoresOriginalSettings()
        {
            // Arrange
            var chip    = CreateFintekChip(MainboardChipModel.FintekF71889ED);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new FintekFanControlProvider());

            access.SetRuntimeRegister(0x9F, 0x80);
            access.SetRuntimeRegister(0x96, 0x01);
            access.SetRuntimeRegister(0xA2, 0x12);
            access.SetRuntimeRegister(0xA3, 0x34);

            var control = backend.GetFanControls(chip).Single(item => item.ChannelID == "FINTEK.PWM1");

            // Act
            var set       = backend.TrySetManualFanDutyPercent(control, 50);
            var automatic = backend.TrySetAutomaticFanControl(control);
            var writes    = access.RuntimeRegisterWrites.Count;
            var restored  = backend.TryRestoreFanControl(control);

            // Assert
            Assert.AreEqual(MainboardFanControlMode.AutomaticTemperature, control.CurrentMode);

            Assert.IsTrue(set);
            Assert.IsTrue(automatic);
            Assert.IsTrue(restored);

            Assert.AreEqual(writes, access.RuntimeRegisterWrites.Count);
            Assert.AreEqual((byte)0x01, access.GetRuntimeRegister(0x96));
            Assert.AreEqual((byte)0x12, access.GetRuntimeRegister(0xA2));
            Assert.AreEqual((byte)0x34, access.GetRuntimeRegister(0xA3));
            Assert.AreEqual((byte)0x80, access.GetRuntimeRegister(0x9F));
        }

        /// <summary>
        /// Verifies that an RPM target is not reused as a duty when only manual mode is requested.
        /// </summary>
        [TestMethod]
        public void FintekF71882FamilyRequiresExplicitDutyWhenLeavingRpmMode()
        {
            // Arrange
            var chip     = CreateFintekChip(MainboardChipModel.FintekF71889ED);
            var access   = new TestMainboardChipAccess(chip);
            var backend  = CreateFanControlBackend(access, new FintekFanControlProvider());

            access.SetRuntimeRegister(0x9F, 0x80);
            access.SetRuntimeRegister(0x96, 0x00);
            access.SetRuntimeRegister(0xA3, 0x34);

            var control = backend.GetFanControls(chip).Single(item => item.ChannelID == "FINTEK.PWM1");

            // Act
            var modeOnly = backend.TrySetFanControlMode(control, MainboardFanControlMode.ManualDuty);
            var dutySet  = backend.TrySetManualFanDutyPercent(control, 50);

            // Assert
            Assert.IsFalse(modeOnly);

            Assert.IsTrue(dutySet);

            Assert.AreEqual((byte)0x03, access.GetRuntimeRegister(0x96));
            Assert.AreEqual((byte)0x80, access.GetRuntimeRegister(0xA3));
        }

        /// <summary>
        /// Verifies that an original manual-RPM mode can be restored even though the public mode enum has no equivalent.
        /// </summary>
        [TestMethod]
        public void FintekF71882FamilyRestoresUnrepresentedManualRpmMode()
        {
            // Arrange
            var chip    = CreateFintekChip(MainboardChipModel.FintekF71889ED);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new FintekFanControlProvider());

            access.SetRuntimeRegister(0x9F, 0x80);
            access.SetRuntimeRegister(0x96, 0x02);
            access.SetRuntimeRegister(0xA2, 0x12);
            access.SetRuntimeRegister(0xA3, 0x34);

            var control = backend.GetFanControls(chip).Single(item => item.ChannelID == "FINTEK.PWM1");

            // Act
            var set      = backend.TrySetManualFanDutyPercent(control, 50);
            var restored = backend.TryRestoreFanControl(control);

            // Assert
            Assert.AreEqual(MainboardFanControlMode.Unknown, control.CurrentMode);

            Assert.IsTrue(set);
            Assert.IsTrue(restored);

            Assert.AreEqual((byte)0x02, access.GetRuntimeRegister(0x96));
            Assert.AreEqual((byte)0x12, access.GetRuntimeRegister(0xA2));
            Assert.AreEqual((byte)0x34, access.GetRuntimeRegister(0xA3));
            Assert.AreEqual((byte)0x80, access.GetRuntimeRegister(0x9F));
        }

        /// <summary>
        /// Verifies that ITE live-state refresh updates cached controls in place.
        /// </summary>
        [TestMethod]
        public void IteLiveStateRefreshUpdatesCachedControlsInPlace()
        {
            // Arrange
            var chip    = CreateIteChip(MainboardChipModel.IteIT8792E);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new IteFanControlProvider());

            access.SetRuntimeRegister(0x15, 0x20);

            var controls  = backend.GetFanControls(chip);
            var control   = controls.Single(item => item.ChannelID == "ITE.PWM1");
            var registers = control.Registers;

            access.SetRuntimeRegister(0x15, 0xC0);

            // Act
            var refreshed = backend.TryRefreshFanControlStates(chip, controls);

            // Assert
            Assert.IsTrue(refreshed);

            Assert.AreSame(control, controls.Single(item => item.ChannelID == "ITE.PWM1"));
            Assert.AreSame(registers, control.Registers);

            Assert.AreEqual((byte)0x40                        , control.CurrentDutyRaw.GetValueOrDefault()     );
            Assert.AreEqual(MainboardFanControlMode.ManualDuty, control.CurrentMode                            );
            Assert.AreEqual((byte)0xC0                        , registers.Single().RawValue.GetValueOrDefault());
        }

        /// <summary>
        /// Verifies that Winbond live-state refresh updates cached controls in place.
        /// </summary>
        [TestMethod]
        public void WinbondLiveStateRefreshUpdatesCachedControlsInPlace()
        {
            // Arrange
            var chip    = CreateWinbondChip(MainboardChipModel.WinbondW83627EHF);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new WinbondFanControlProvider());

            access.SetRuntimeRegister(0x001, 0x20);
            access.SetRuntimeRegister(0x102, 0x00);

            var controls  = backend.GetFanControls(chip);
            var control   = controls.Single(item => item.ChannelID == "WINBOND.PWM1");
            var registers = control.Registers;

            access.SetRuntimeRegister(0x001, 0x80);
            access.SetRuntimeRegister(0x102, 0x10);

            // Act
            var refreshed = backend.TryRefreshFanControlStates(chip, controls);

            // Assert
            Assert.IsTrue(refreshed);

            Assert.AreSame(control, controls.Single(item => item.ChannelID == "WINBOND.PWM1"));
            Assert.AreSame(registers, control.Registers);

            Assert.AreEqual((byte)0x80                                  , control.CurrentDutyRaw.GetValueOrDefault()                                );
            Assert.AreEqual(MainboardFanControlMode.AutomaticTemperature, control.CurrentMode                                                       );
            Assert.AreEqual((byte)0x10                                  , registers.Single(item => item.Name == "Mode").RawValue.GetValueOrDefault());
        }

        /// <summary>
        /// Verifies that NCT67xx live-state refresh reuses nested models and reads each register only once.
        /// </summary>
        [TestMethod]
        public void Nct6795DLiveStateRefreshReusesModelsAndUniqueRegisterReads()
        {
            // Arrange
            var chip    = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6795D);
            var access  = new TestMainboardChipAccess(chip);
            var backend = CreateFanControlBackend(access, new NuvotonNct6795DFanControlProvider());

            var controls             = backend.GetFanControls(chip);
            var enumerationReadCount = access.RuntimeRegisterReads.Count;
            var control              = controls.Single(item => item.ChannelID == "NCT6795D.PWM1");
            var registers            = control.Registers;
            var curvePoints          = control.CurvePoints;

            access.RuntimeRegisterReads.Clear();
            access.SetRuntimeRegister(0x001, 0x80);
            access.SetRuntimeRegister(0x109, 0x70);
            access.SetRuntimeRegister(0x102, 0x40);
            access.SetRuntimeRegister(0x100, 0x01);
            access.SetRuntimeRegister(0x101, 0x37);
            access.SetRuntimeRegister(0x110, 0x20);
            access.SetRuntimeRegister(0x115, 0x40);

            // Act
            var refreshed = backend.TryRefreshFanControlStates(chip, controls);

            // Assert
            Assert.IsTrue(refreshed);

            Assert.AreSame(control, controls.Single(item => item.ChannelID == "NCT6795D.PWM1"));
            Assert.AreSame(registers, control.Registers);
            Assert.AreSame(curvePoints, control.CurvePoints);

            Assert.AreEqual((byte)0x80                        , control.CurrentDutyRaw.GetValueOrDefault()       );
            Assert.AreEqual((byte)0x70                        , control.ManualDutyRaw.GetValueOrDefault()        );
            Assert.AreEqual(MainboardFanControlMode.SmartFanIV, control.CurrentMode                              );
            Assert.AreEqual("CPUTIN"                          , control.TemperatureSourceName                    );
            Assert.AreEqual((byte)0x37                        , control.TargetTemperatureRaw.GetValueOrDefault() );
            Assert.AreEqual((byte)0x20                        , curvePoints[0].TemperatureRaw.GetValueOrDefault());
            Assert.AreEqual((byte)0x40                        , curvePoints[0].OutputRaw.GetValueOrDefault()     );

            Assert.IsTrue(access.RuntimeRegisterReads.Count < enumerationReadCount);

            Assert.AreEqual(access.RuntimeRegisterReads.Distinct().Count(), access.RuntimeRegisterReads.Count);
        }

        /// <summary>
        /// Verifies that NCT6687DR automatic mode clears only the channel mode bit inside the configuration phase.
        /// </summary>
        [TestMethod]
        public void Nct6687DRAutomaticMode_ClearsOnlyChannelModeBit()
        {
            // Arrange
            var chip     = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access   = new TestMainboardChipAccess(chip);
            var provider = new NuvotonNct6687DFanControlProvider(new ManualNuvotonFanControlClock());

            access.SetRuntimeRegister(0x80F, 0xFF);
            access.SetRuntimeRegister(0xA01, 0x03);
            ConfigureNct6687DREngineStatusTransitions(access);

            // Act
            var result = provider.TrySetAutomaticFanControl(access, chip, "NCT6687DR.PWM11");

            // Assert
            Assert.IsTrue(result);

            CollectionAssert.AreEqual(
                new ushort[] { 0xA01, 0x80F, 0xA01 },
                access.RuntimeRegisterWrites.Select(write => write.Key).ToArray());
            Assert.AreEqual(0xC3, access.GetRuntimeRegister(0xA01));
            Assert.AreEqual(0x7F, access.GetRuntimeRegister(0x80F));
        }

        /// <summary>
        /// Verifies that classic NCT668x controllers clear the selected manual bit when automatic mode is restored.
        /// </summary>
        [TestMethod]
        public void ClassicNct668xAutomaticMode_RestoresOriginalModeBit()
        {
            // Check manual and automatic timing for each chip that uses the classic configuration registers.
            foreach (var model in new[]
            {
                MainboardChipModel.NuvotonNCT6683DT,
                MainboardChipModel.NuvotonNCT6686D,
                MainboardChipModel.NuvotonNCT6687D,
            })
            {
                // Arrange
                var chip     = CreateNuvotonChip(model);
                var access   = new TestMainboardChipAccess(chip);
                var clock    = new ManualNuvotonFanControlClock();
                var provider = new NuvotonNct6687DFanControlProvider(clock);

                access.SetRuntimeRegister(0x160, 0x80);
                access.SetRuntimeRegister(0xA00, 0xA4);

                var control = provider.GetFanControls(access, chip)
                    .Single(item => item.ChannelID == "NCT6687D.PWM1");

                // Act
                var manual = provider.TrySetManualFanDuty(access, chip, control.ChannelID, 0x70);

                // Assert
                Assert.IsTrue(control.CanSetManualDuty, model.ToString());
                Assert.IsTrue(control.CanSetAutomaticMode, model.ToString());
                Assert.IsTrue(manual, model.ToString());
                Assert.AreEqual(0xA5, access.GetRuntimeRegister(0xA00), model.ToString());
                Assert.AreEqual(TimeSpan.FromMilliseconds(100), clock.Elapsed, model.ToString());

                // Act
                var automatic = provider.TrySetAutomaticFanControl(access, chip, control.ChannelID);

                // Assert
                Assert.IsTrue(automatic, model.ToString());
                Assert.AreEqual(0xA4, access.GetRuntimeRegister(0xA00), model.ToString());
                Assert.AreEqual(TimeSpan.FromMilliseconds(200), clock.Elapsed, model.ToString());
            }
        }

        /// <summary>
        /// Verifies that NCT6687DR direct PWM controls keep provider names when only legacy MSI fallback profile
        /// matches.
        /// </summary>
        [TestMethod]
        public void DirectPWM_LegacyMsiFallbackKeepsProviderNames()
        {
            // Arrange
            var chip   = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access = new TestMainboardChipAccess(chip);

            var backend = new SuperIOFanControlBackend(access, new ISuperIOSensorProvider[] { new NuvotonNct6687DFanControlProvider() }, new SuperIOFanControlOptions { EnableFanControlWrites = true, Mainboard = CreateNct6687DRMainboard(), BoardProfiles = new ISuperIOBoardProfile[] { new MsiNct6687DBoardProfile() }, });

            // Act
            var controls = backend.GetFanControls(chip);

            // Assert
            Assert.AreEqual("Chipset Fan"   , controls.Single(item => item.ChannelID == "NCT6687DR.PWM3").Name);
            Assert.AreEqual("EZ-Connect Fan", controls.Single(item => item.ChannelID == "NCT6687DR.PWM4").Name);
            Assert.AreEqual(1               , controls.Count(item => item.Name == "System Fan #1")            );
            Assert.AreEqual(1               , controls.Count(item => item.Name == "System Fan #2")            );
            Assert.AreEqual("NCT6687D.FAN11", controls.Single(item => item.Name == "System Fan #1").SensorID  );
            Assert.AreEqual("NCT6687D.FAN12", controls.Single(item => item.Name == "System Fan #2").SensorID  );
        }

        /// <summary>
        /// Verifies that MSIB650 NCT6687DR chip uses classic NCT6687D fan control layout.
        /// </summary>
        [TestMethod]
        public void MsiB650Nct6687DRChipUsesClassicNct6687DFanControlLayout()
        {
            // Arrange
            var chip   = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access = new TestMainboardChipAccess(chip);

            var backend = new SuperIOFanControlBackend(access, new ISuperIOSensorProvider[] { new NuvotonNct6687DFanControlProvider() }, new SuperIOFanControlOptions { EnableFanControlWrites = true, Mainboard = new MainboardIdentity("Micro-Star International Co., Ltd.", "MAG B650 TOMAHAWK WIFI (MS-7D75)"), BoardProfiles = new ISuperIOBoardProfile[] { new MsiMagB650TomahawkWifi() }, });

            access.SetRuntimeRegister(0x160, 0x55);
            access.SetRuntimeRegister(0x162, 0x99);
            access.SetRuntimeRegister(0x165, 0x66);
            access.SetRuntimeRegister(0xA00, 0x20);
            access.SetRuntimeRegister(0xA2A, 0xFF);
            access.SetRuntimeRegister(0xA2D, 0x66);

            var controls   = backend.GetFanControls(chip);
            var systemFan1 = controls.Single(item => item.Name == "System Fan #1");

            // Act
            var systemFan4 = controls.Single(item => item.Name == "System Fan #4");

            // Assert
            Assert.IsFalse(controls.Any(item => item.ChannelID.StartsWith("NCT6687DR.", StringComparison.OrdinalIgnoreCase)));

            Assert.AreEqual("NCT6687D.PWM3"                   , systemFan1.ChannelID                         );
            Assert.AreEqual("NCT6687D.FAN3"                   , systemFan1.SensorID                          );
            Assert.AreEqual((ushort)0x162                     , systemFan1.CurrentDutyRegister               );
            Assert.AreEqual((ushort)0xA2A                     , systemFan1.ManualDutyRegister                );
            Assert.AreEqual((byte)0x99                        , systemFan1.CurrentDutyRaw.GetValueOrDefault());
            Assert.AreEqual((byte)0xFF                        , systemFan1.ManualDutyRaw.GetValueOrDefault() );
            Assert.AreEqual(MainboardFanControlMode.SmartFanIV, systemFan1.CurrentMode                       );

            Assert.IsTrue(systemFan1.CanSetManualDuty);
            Assert.IsTrue(systemFan1.CanSetAutomaticMode);

            Assert.AreEqual("NCT6687D.PWM6"                   , systemFan4.ChannelID                                );
            Assert.AreEqual("NCT6687D.FAN6"                   , systemFan4.SensorID                                 );
            Assert.AreEqual((ushort)0x165                     , systemFan4.CurrentDutyRegister                      );
            Assert.AreEqual((ushort)0xA2D                     , systemFan4.ManualDutyRegister                       );
            Assert.AreEqual((byte)0x66                        , systemFan4.CurrentDutyRaw.GetValueOrDefault()       );
            Assert.AreEqual((byte)0x66                        , systemFan4.ManualDutyRaw.GetValueOrDefault()        );
            Assert.AreEqual(MainboardFanControlMode.ManualDuty, systemFan4.CurrentMode                              );
            Assert.AreEqual(1                                 , controls.Count(item => item.Name == "System Fan #1"));
            Assert.AreEqual(1                                 , controls.Count(item => item.Name == "System Fan #4"));
        }

        /// <summary>
        /// Verifies that MSIB650 classic NCT6687D manual duty write sets mode bit request and command register.
        /// </summary>
        [TestMethod]
        public void MsiB650Nct6687DManualDuty_WritesConfiguration()
        {
            // Arrange
            var chip   = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access = new TestMainboardChipAccess(chip);

            var backend = CreateMsiB650FanControlBackend(access);

            access.SetRuntimeRegister(0x162, 0x99);
            access.SetRuntimeRegister(0xA00, 0x00);

            // Act
            var control = backend.GetFanControls(chip)
                .Single(item => item.Name == "System Fan #1");

            // Assert
            Assert.IsTrue(backend.TrySetManualFanDutyPercent(control, 60));

            CollectionAssert.AreEqual(
                new ushort[] { 0xA00, 0xA01, 0xA2A, 0xA01 },
                access.RuntimeRegisterWrites.Select(write => write.Key).ToArray());
            Assert.AreEqual(0x04, access.GetRuntimeRegister(0xA00));
            Assert.AreEqual(0x99, access.GetRuntimeRegister(0xA2A));
            Assert.AreEqual(0x40, access.GetRuntimeRegister(0xA01));
        }

        /// <summary>
        /// Verifies that MSIB650 classic NCT6687D automatic mode clears mode bit and commits configuration.
        /// </summary>
        [TestMethod]
        public void MsiB650Nct6687DAutomaticMode_ClearsAndCommits()
        {
            // Arrange
            var chip   = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access = new TestMainboardChipAccess(chip);

            var backend = CreateMsiB650FanControlBackend(access);

            access.SetRuntimeRegister(0x165, 0x66);
            access.SetRuntimeRegister(0xA00, 0x20);

            // Act
            var control = backend.GetFanControls(chip)
                .Single(item => item.Name == "System Fan #4");

            // Assert
            Assert.IsTrue(backend.TrySetAutomaticFanControl(control));

            CollectionAssert.AreEqual(
                new ushort[] { 0xA00, 0xA01, 0xA01 },
                access.RuntimeRegisterWrites.Select(write => write.Key).ToArray());
            Assert.AreEqual(0x00, access.GetRuntimeRegister(0xA00));
            Assert.AreEqual(0x40, access.GetRuntimeRegister(0xA01));
        }

        /// <summary>
        /// Verifies that the backend restores the first mode captured before refresh updates the live channel.
        /// </summary>
        [TestMethod]
        public void Dispose_RestoresInitialModeAfterLiveStateRefresh()
        {
            // Arrange
            var chip   = CreateNuvotonChip(MainboardChipModel.NuvotonNCT6687DR);
            var access = new TestMainboardChipAccess(chip);

            var backend = CreateMsiB650FanControlBackend(access);

            access.SetRuntimeRegister(0x162, 0x66);
            access.SetRuntimeRegister(0xA2A, 0x66);
            access.SetRuntimeRegister(0xA00, 0xA0);

            var control = backend.GetFanControls(chip)
                .Single(item => item.Name == "System Fan #1");

            Assert.AreEqual(MainboardFanControlMode.SmartFanIV, control.CurrentMode);

            // Act
            Assert.IsTrue(backend.TrySetManualFanDutyPercent(control, 60));
            Assert.IsTrue(backend.TryRefreshFanControlStates(chip, new[] { control }));

            // Assert
            Assert.AreEqual(MainboardFanControlMode.ManualDuty, control.CurrentMode);
            Assert.AreEqual(0xA4, access.GetRuntimeRegister(0xA00));

            backend.Dispose();
            backend.Dispose();

            Assert.AreEqual(0xA0, access.GetRuntimeRegister(0xA00));
        }

        /// <summary>
        /// Verifies public backend validation, write gates and empty-hardware behavior for every control operation.
        /// </summary>
        [TestMethod]
        public void BackendOperationsValidateInputsAndHandleMissingChips()
        {
            // Arrange
            var access = new TestMainboardChipAccess();

            // Act and assert
            Assert.ThrowsExactly<ArgumentNullException>(() => new SuperIOFanControlBackend(null));
            Assert.ThrowsExactly<ArgumentNullException>(() =>
                new SuperIOFanControlBackend(access, (IEnumerable<ISuperIOSensorProvider>)null, null));

            var mainboard = new MainboardIdentity("Test", "Test Board");

            var readerBackend = new SuperIOFanControlBackend(
                access,
                new SuperIOReaderOptions
                {
                    Mainboard     = mainboard,
                    BoardProfiles = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance },
                });

            var optionBackend = new SuperIOFanControlBackend(
                access,
                new SuperIOFanControlOptions
                {
                    Mainboard     = mainboard,
                    BoardProfiles = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance },
                });

            Assert.AreEqual(0, readerBackend.GetFanControls().Count);
            Assert.AreEqual(0, optionBackend.GetFanControls().Count);

            Assert.IsTrue(SuperIOFanControlBackend.CreateDefaultProviders().Count >= 5);

            Assert.IsFalse(optionBackend.TryRefreshFanControlStates(null, null));
            Assert.IsFalse(optionBackend.TryRefreshFanControlStates(CreateIteChip(MainboardChipModel.IteIT8720F), Array.Empty<MainboardFanControlChannel>()));

            var channel = new MainboardFanControlChannel
            {
                ChipIndex           = 42,
                ChannelID           = "TEST.PWM1",
                Name                = "Test fan",
                CurrentMode         = MainboardFanControlMode.ManualDuty,
                CurrentDutyRaw      = 127,
                CanSetManualDuty    = true,
                CanSetAutomaticMode = true,
                CanSetCurvePoints   = true,
                CanSetConfiguration = true,
                SupportedModes = new[]
                {
                    MainboardFanControlMode.SmartFanIV,
                    MainboardFanControlMode.SmartFanIII,
                },
                CurvePoints = new[]
                {
                    new MainboardFanControlCurvePoint
                    {
                        PointIndex     = 0,
                        TemperatureRaw = 40,
                        OutputRaw      = 100,
                    },
                },
            };

            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetManualFanDutyPercent(null, 50));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlMode(null, MainboardFanControlMode.ManualDuty));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetAutomaticFanControl(null));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlCurvePoint(null, 0, 40, 50));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlCurve(null, Array.Empty<MainboardFanControlCurvePoint>()));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlConfiguration(null, new MainboardFanControlConfiguration()));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TryRestoreFanControl(null));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlTargetTemperature(null, 50));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlOutputLimitsPercent(null, 10, 20));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlCurvePercent(0, "test", null, Array.Empty<int>()));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlCurvePercent(0, "test", Array.Empty<int>(), null));
            Assert.ThrowsExactly<ArgumentException>(() => optionBackend.TrySetFanControlCurvePercent(0, "test", new[] { 1 }, Array.Empty<int>()));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlCurve(0, "test", null));
            Assert.ThrowsExactly<ArgumentNullException>(() => optionBackend.TrySetFanControlConfiguration(0, "test", null));

            Assert.IsFalse(optionBackend.TrySetManualFanDutyPercent(channel, -50));
            Assert.IsFalse(optionBackend.TrySetManualFanDutyPercent(channel, 150));
            Assert.IsFalse(optionBackend.TrySetFanControlMode(channel, MainboardFanControlMode.ManualDuty));
            Assert.IsFalse(optionBackend.TrySetAutomaticFanControl(channel));
            Assert.IsFalse(optionBackend.TrySetFanControlCurvePoint(channel, 0, -10, 150));
            Assert.IsFalse(optionBackend.TrySetFanControlCurve(channel, channel.CurvePoints));
            Assert.IsFalse(optionBackend.TrySetFanControlCurvePercent(42, channel.ChannelID, new[] { -10, 300 }, new[] { -10, 300 }));
            Assert.IsFalse(optionBackend.TrySetFanControlConfiguration(channel, new MainboardFanControlConfiguration()));
            Assert.IsFalse(optionBackend.TryRestoreFanControl(channel));
            Assert.IsFalse(optionBackend.TrySetFanControlTargetTemperature(channel, 300));
            Assert.IsFalse(optionBackend.TrySetFanControlOutputLimitsPercent(channel, -10, 150));
            Assert.IsFalse(optionBackend.TrySetFanControlOutputLimitsPercent(42, channel.ChannelID, null, null));

            var controller = (IFanControlController)optionBackend;

            Assert.IsFalse(controller.TrySetManualFanDutyPercent(null, 50));
            Assert.IsFalse(controller.TrySetFanControlMode(null, FanControlMode.Automatic));
            Assert.IsFalse(controller.TrySetAutomaticFanControl(null));

            foreach (FanControlMode mode in Enum.GetValues(typeof(FanControlMode)))
            {
                Assert.IsFalse(controller.TrySetFanControlMode(channel, mode));
            }

            Assert.IsFalse(controller.TrySetManualFanDutyPercent(channel, 50));
            Assert.IsFalse(controller.TrySetAutomaticFanControl(channel));

            var enabledBackend = new SuperIOFanControlBackend(
                access,
                Array.Empty<ISuperIOSensorProvider>(),
                new SuperIOFanControlOptions
                {
                    EnableFanControlWrites              = true,
                    EnableFanCurveWrites                = true,
                    EnableFanControlConfigurationWrites = true,
                    Mainboard                           = new MainboardIdentity("Test", "Test"),
                    BoardProfiles                       = Array.Empty<ISuperIOBoardProfile>(),
                });

            Assert.IsFalse(enabledBackend.TrySetManualFanDuty(42, channel.ChannelID, 127));
            Assert.IsFalse(enabledBackend.TrySetFanControlMode(42, channel.ChannelID, MainboardFanControlMode.ManualDuty));
            Assert.IsFalse(enabledBackend.TrySetAutomaticFanControl(42, channel.ChannelID));
            Assert.IsFalse(enabledBackend.TrySetFanControlCurvePoint(42, channel.ChannelID, 0, 40, 127));
            Assert.IsFalse(enabledBackend.TrySetFanControlCurve(42, channel.ChannelID, channel.CurvePoints));
            Assert.IsFalse(enabledBackend.TrySetFanControlConfiguration(42, channel.ChannelID, new MainboardFanControlConfiguration()));
        }

        /// <summary>
        /// Verifies every Fintek sensor layout, including packed temperatures and tachometer boundary values.
        /// </summary>
        [TestMethod]
        public void FintekSensorProviderReadsStandardAndF71858Layouts()
        {
            // Arrange
            var provider = new FintekSensorProvider();

            // Act and assert
            foreach (var model in new[]
            {
                MainboardChipModel.FintekF71808E,
                MainboardChipModel.FintekF71882F71883,
                MainboardChipModel.FintekF71858,
            })
            {
                var chip   = CreateFintekChip(model);
                var access = new TestMainboardChipAccess(chip);

                for (ushort register = 0x20; register <= 0x28; ++register)
                {
                    access.SetRuntimeRegister(register, (byte)(register - 0x1F));
                }

                access.SetRuntimeRegister(0x69, model == MainboardChipModel.FintekF71858 ? (byte)2 : (byte)0);
                access.SetRuntimeRegister(0x70, 30);
                access.SetRuntimeRegister(0x71, 0xE0);
                access.SetRuntimeRegister(0x72, 31);
                access.SetRuntimeRegister(0x73, 0x20);
                access.SetRuntimeRegister(0x74, 0xBB);
                access.SetRuntimeRegister(0x75, 0);
                access.SetRuntimeRegister(0x76, 32);

                access.SetRuntimeRegister(0xA0, 0);
                access.SetRuntimeRegister(0xA1, 1);
                access.SetRuntimeRegister(0xB0, 0x0F);
                access.SetRuntimeRegister(0xB1, 0xFF);
                access.SetRuntimeRegister(0xC0, 0x01);
                access.SetRuntimeRegister(0xC1, 0x00);
                access.SetRuntimeRegister(0xD0, 0x00);
                access.SetRuntimeRegister(0xD1, 0x80);

                Assert.IsTrue(provider.Supports(chip));

                var readings = provider.ReadSensors(access, chip);

                Assert.IsTrue(readings.Count > 0);
                Assert.IsTrue(readings.Any(reading => reading.SensorType == MainboardSensorType.Voltage));
                Assert.IsTrue(readings.Any(reading => reading.SensorType == MainboardSensorType.Temperature));
                Assert.IsTrue(readings.Any(reading => reading.SensorType == MainboardSensorType.Fan));
            }

            Assert.IsFalse(provider.Supports(CreateIteChip(MainboardChipModel.IteIT8720F)));
        }

        #endregion

        #region Private

        /// <summary>
        /// Verifies that create ITE chip.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>A new ITE chip instance.</returns>
        private static MainboardChipDevice CreateIteChip(MainboardChipModel model)
        {
            var info = new MainboardChipInfo
            {
                Vendor = MainboardChipVendor.Ite,
            };

            var identity = new MainboardChipIdentity(MainboardChipVendor.Ite, model, "ITE", model.ToString());

            return new MainboardChipDevice(0, info, identity);
        }

        /// <summary>
        /// Verifies that create Fintek chip.
        /// </summary>
        private static MainboardChipDevice CreateFintekChip(MainboardChipModel model)
        {
            var info = new MainboardChipInfo
            {
                Vendor = MainboardChipVendor.Fintek,
            };

            var identity = new MainboardChipIdentity(MainboardChipVendor.Fintek, model, "Fintek", model.ToString());

            return new MainboardChipDevice(0, info, identity);
        }

        /// <summary>
        /// Verifies that create Winbond chip.
        /// </summary>
        private static MainboardChipDevice CreateWinbondChip(MainboardChipModel model)
        {
            var info = new MainboardChipInfo
            {
                Vendor = MainboardChipVendor.NuvotonWinbond,
            };

            var identity = new MainboardChipIdentity(MainboardChipVendor.NuvotonWinbond, model, "Winbond", model.ToString());

            return new MainboardChipDevice(0, info, identity);
        }

        /// <summary>
        /// Verifies that create Nuvoton chip.
        /// </summary>
        /// <param name="model">The model used by the operation.</param>
        /// <returns>A new Nuvoton chip instance.</returns>
        private static MainboardChipDevice CreateNuvotonChip(MainboardChipModel model)
        {
            var info = new MainboardChipInfo
            {
                Vendor = MainboardChipVendor.NuvotonWinbond,
            };

            var identity = new MainboardChipIdentity(MainboardChipVendor.NuvotonWinbond, model, "Nuvoton", model.ToString());

            return new MainboardChipDevice(0, info, identity);
        }

        /// <summary>
        /// Verifies that create NCT6687DR mainboard.
        /// </summary>
        /// <returns>A new NCT6687DR mainboard instance.</returns>
        private static MainboardIdentity CreateNct6687DRMainboard()
        {
            return new MainboardIdentity("MSI", "MAG X870 TOMAHAWK WIFI (MS-7E51)");
        }

        /// <summary>
        /// Verifies that create MSIB650FAN control backend.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        /// <returns>A new MSIB650FAN control backend instance.</returns>
        private static SuperIOFanControlBackend CreateMsiB650FanControlBackend(TestMainboardChipAccess access)
        {
            return new SuperIOFanControlBackend(
                access,
                new ISuperIOSensorProvider[] { new NuvotonNct6687DFanControlProvider(new ManualNuvotonFanControlClock()) },
                new SuperIOFanControlOptions
                {
                    EnableFanControlWrites = true,
                    Mainboard              = new MainboardIdentity("Micro-Star International Co., Ltd.", "MAG B650 TOMAHAWK WIFI (MS-7D75)"),
                    BoardProfiles          = new ISuperIOBoardProfile[] { new MsiMagB650TomahawkWifi() },
                });
        }

        /// <summary>
        /// Creates an unrestricted backend for live-state refresh tests.
        /// </summary>
        private static SuperIOFanControlBackend CreateFanControlBackend(
            TestMainboardChipAccess access,
            ISuperIOSensorProvider provider)
        {
            return new SuperIOFanControlBackend(
                access,
                new[] { provider },
                new SuperIOFanControlOptions
                {
                    EnableFanControlWrites              = true,
                    EnableFanCurveWrites                = true,
                    EnableFanControlConfigurationWrites = true,
                    Mainboard                           = new MainboardIdentity("Test", "Test"),
                    BoardProfiles                       = new ISuperIOBoardProfile[] { GenericSuperIOBoardProfile.Instance },
                });
        }

        /// <summary>
        /// Verifies that configure NCT6687DR engine status transitions.
        /// </summary>
        /// <param name="access">The access used by the operation.</param>
        private static void ConfigureNct6687DREngineStatusTransitions(TestMainboardChipAccess access)
        {
            access.RuntimeRegisterWritten = (register, value) =>
            {
                if (register != 0xA01)
                {
                    return;
                }

                if ((value & 0x40) != 0)
                {
                    access.SetRuntimeRegister(0xCF8, 0x28);
                }
                else if ((value & 0x80) != 0)
                {
                    access.SetRuntimeRegister(0xCF8, 0x08);
                }
            };
        }

        #endregion

        #region Nested Types

        /// <summary>
        /// Provides the test mainboard chip access implementation used by the hardware monitoring system.
        /// </summary>
        sealed class TestMainboardChipAccess : IMainboardChipAccess
        {
            #region Constructor

            /// <summary>
            /// Initializes a new instance of the <see cref="TestMainboardChipAccess"/> class.
            /// </summary>
            /// <param name="chips">The chips used by the operation.</param>
            public TestMainboardChipAccess(params MainboardChipDevice[] chips)
            {
                Chips = chips;
            }

            #endregion

            #region Fields

            /// <summary>
            /// Stores the known runtime registers entries used by this component.
            /// </summary>
            readonly Dictionary<ushort, byte> _runtimeRegisters = new Dictionary<ushort, byte>();

            #endregion

            #region Properties

            /// <summary>
            /// Gets the chips associated with this instance.
            /// </summary>
            public IReadOnlyList<MainboardChipDevice> Chips { get; }

            /// <summary>
            /// Gets or sets the runtime register written.
            /// </summary>
            public Action<ushort, byte> RuntimeRegisterWritten { get; set; }

            /// <summary>
            /// Gets or sets the register whose reads the test driver rejects.
            /// </summary>
            public ushort? RejectedRuntimeReadRegister { get; set; }

            /// <summary>
            /// Gets or sets the register whose next read the test driver rejects.
            /// </summary>
            public ushort? NextRejectedRuntimeReadRegister { get; set; }

            /// <summary>
            /// Gets or sets the register whose writes the test driver rejects.
            /// </summary>
            public ushort? RejectedRuntimeWriteRegister { get; set; }

            /// <summary>
            /// Gets the runtime register writes associated with this instance.
            /// </summary>
            public List<KeyValuePair<ushort, byte>> RuntimeRegisterWrites { get; } = new List<KeyValuePair<ushort, byte>>();

            /// <summary>
            /// Gets the runtime registers read by the test backend.
            /// </summary>
            public List<ushort> RuntimeRegisterReads { get; } = new List<ushort>();

            #endregion

            #region Public

            /// <inheritdoc/>
            public bool TryGetMainboardChips(out IReadOnlyList<MainboardChipDevice> chips, out DriverIoctlFailure? failure)
            {
                failure = null;
                chips   = Chips;

                return true;
            }

            /// <inheritdoc/>
            public bool TryReadRegister(
                uint chipIndex,
                MainboardChipRegisterSpace space,
                byte registerIndex,
                byte bank,
                MainboardChipRegisterAccessFlags flags,
                out byte value,
                out DriverIoctlFailure? failure)
            {
                failure = null;

                if (space != MainboardChipRegisterSpace.Runtime)
                {
                    value = 0;
                    return true;
                }

                var register = (ushort)((bank << 8) | registerIndex);

                RuntimeRegisterReads.Add(register);

                bool rejectNext = NextRejectedRuntimeReadRegister == register;

                if (rejectNext)
                {
                    NextRejectedRuntimeReadRegister = null;
                }

                if (RejectedRuntimeReadRegister == register || rejectNext)
                {
                    value = 0;
                    return false;
                }

                value = _runtimeRegisters.TryGetValue(register, out var registerValue) ? registerValue : (byte)0;

                return true;
            }

            /// <inheritdoc/>
            public bool TryWriteRegister(
                uint chipIndex,
                MainboardChipRegisterSpace space,
                byte registerIndex,
                byte value,
                byte bank,
                MainboardChipRegisterAccessFlags flags,
                out DriverIoctlFailure? failure)
            {
                failure = null;

                if (space == MainboardChipRegisterSpace.Runtime)
                {
                    var register = (ushort)((bank << 8) | registerIndex);

                    if (RejectedRuntimeWriteRegister == register)
                    {
                        failure = new BlackSharp.Driver.Models.DriverIoctlFailure(0, 5, 0, 0, 0);
                        return false;
                    }

                    _runtimeRegisters[register] = value;

                    RuntimeRegisterWrites.Add(new KeyValuePair<ushort, byte>(register, value));

                    RuntimeRegisterWritten?.Invoke(register, value);
                }

                return true;
            }

            /// <summary>
            /// Verifies that set runtime register.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <param name="value">The value to use for set runtime register.</param>
            public void SetRuntimeRegister(ushort register, byte value)
            {
                _runtimeRegisters[register] = value;
            }

            /// <summary>
            /// Verifies that get runtime register.
            /// </summary>
            /// <param name="register">The hardware register addressed by the operation.</param>
            /// <returns>The requested runtime register.</returns>
            public byte GetRuntimeRegister(ushort register)
            {
                return _runtimeRegisters.TryGetValue(register, out var value) ? value : (byte)0;
            }

            #endregion
        }

        #endregion
    }
}
