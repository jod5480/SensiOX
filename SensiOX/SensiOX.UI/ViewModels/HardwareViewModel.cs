using System.Collections.ObjectModel;
using System.Threading.Tasks;
using SensiOX.Core.Interfaces;
using SensiOX.Core.Models;

namespace SensiOX.UI.ViewModels
{
    public class HardwareViewModel : BaseViewModel
    {
        private readonly IDeviceService _deviceService;
        private MouseDevice? _selectedDevice;

        public ObservableCollection<MouseDevice> ConnectedDevices { get; } = new();

        public MouseDevice? SelectedDevice
        {
            get => _selectedDevice;
            set => SetField(ref _selectedDevice, value);
        }

        public HardwareViewModel(IDeviceService deviceService)
        {
            _deviceService = deviceService;
            _ = RefreshDevicesAsync();
        }

        public async Task RefreshDevicesAsync()
        {
            var devices = await _deviceService.GetConnectedDevicesAsync();
            ConnectedDevices.Clear();
            foreach (var d in devices)
            {
                ConnectedDevices.Add(d);
            }
            if (ConnectedDevices.Count > 0)
                SelectedDevice = ConnectedDevices[0];
        }
    }
}
