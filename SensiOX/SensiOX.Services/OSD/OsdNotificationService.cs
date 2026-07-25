using System;
using System.Threading.Tasks;
using SensiOX.Core.Interfaces;

namespace SensiOX.Services.OSD
{
    public class OsdNotificationService : IOsdService
    {
        public event EventHandler<OsdNotificationEventArgs>? NotificationRequested;

        public void ShowNotification(string profileName, int dpi, int pollingRate)
        {
            NotificationRequested?.Invoke(this, new OsdNotificationEventArgs
            {
                ProfileName = profileName,
                Dpi = dpi,
                PollingRateHz = pollingRate,
                DisplayDurationSeconds = 2.0
            });
        }
    }

    public class OsdNotificationEventArgs : EventArgs
    {
        public string ProfileName { get; set; } = string.Empty;
        public int Dpi { get; set; }
        public int PollingRateHz { get; set; }
        public double DisplayDurationSeconds { get; set; } = 2.0;
    }
}
