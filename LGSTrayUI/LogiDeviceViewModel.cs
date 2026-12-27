using CommunityToolkit.Mvvm.ComponentModel;
using LGSTrayCore;
using LGSTrayPrimitives.MessageStructs;
using System;
using static LGSTrayPrimitives.PowerSupplyStatus;

namespace LGSTrayUI
{
    public class LogiDeviceViewModelFactory(LogiDeviceIconFactory iconFactory, UserSettingsWrapper userSettings)
    {
        public LogiDeviceViewModel CreateViewModel(Action<LogiDeviceViewModel>? config = null)
        {
            LogiDeviceViewModel output = new(iconFactory, userSettings);
            config?.Invoke(output);

            return output;
        }
    }

    public partial class LogiDeviceViewModel(LogiDeviceIconFactory iconFactory, UserSettingsWrapper userSettings) : LogiDevice
    {
        [ObservableProperty]
        private bool _isChecked = false;

        private LogiDeviceIcon? taskbarIcon;
        private bool _lowBatteryNotified;

        partial void OnIsCheckedChanged(bool oldValue, bool newValue)
        {
            if (newValue)
            {
                taskbarIcon ??= iconFactory.CreateDeviceIcon(this);
                CheckLowBattery();
            }
            else
            {
                taskbarIcon?.Dispose();
                taskbarIcon = null;
            }
        }

        public void UpdateState(InitMessage initMessage)
        {
            if (string.IsNullOrEmpty(DeviceId) || DeviceId == NOT_FOUND)
            {
                DeviceId = initMessage.deviceId;
            }

            DeviceName = initMessage.deviceName;
            HasBattery = initMessage.hasBattery;
            DeviceType = initMessage.deviceType;
            CheckLowBattery();
        }

        public void UpdateState(UpdateMessage updateMessage)
        {
            BatteryPercentage = updateMessage.batteryPercentage;
            PowerSupplyStatus = updateMessage.powerSupplyStatus;
            BatteryVoltage = updateMessage.batteryMVolt / 1000.0;
            BatteryMileage = updateMessage.Mileage;
            LastUpdate = updateMessage.updateTime;
            CheckLowBattery();
        }

        internal void CheckLowBattery()
        {
            // Let the reading recover before rearming so 15% / 16% does not keep alerting.
            if (BatteryPercentage is >= 20 and <= 100 || PowerSupplyStatus == POWER_SUPPLY_STATUS_FULL)
                _lowBatteryNotified = false;

            if (_lowBatteryNotified || taskbarIcon == null || !userSettings.LowBatteryAlerts || !HasBattery
                || BatteryPercentage is not (>= 0 and <= 15)
                || PowerSupplyStatus is not (POWER_SUPPLY_STATUS_DISCHARGING or POWER_SUPPLY_STATUS_NOT_CHARGING))
                return;

            taskbarIcon.ShowLowBattery(this);
            _lowBatteryNotified = true;
        }
    }
}
