using System;


namespace SensiOX.Core.Models
{
    /// <summary>
    /// Represents hardware and OS-level DPI and pointer configuration profile.
    /// </summary>
    public class DpiProfile
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string Name { get; set; } = "Default Profile";
        public int Dpi { get; set; } = 800;
        public int PollingRateHz { get; set; } = 1000;
        
        /// <summary>
        /// Windows Pointer Speed (1 to 20, default 10 = 6/11 notch).
        /// </summary>
        public int WindowsPointerSpeed { get; set; } = 10;
        
        public bool MouseAcceleration { get; set; } = false;
        public bool AngleSnapping { get; set; } = false;
        public double LiftOffDistanceMm { get; set; } = 1.0;
        public string RgbHexColor { get; set; } = "#00FF66";
        public int ScrollSpeedLines { get; set; } = 3;
        public int DoubleClickSpeedMs { get; set; } = 500;
        public bool IsFavorite { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

        public DpiProfile Clone()
        {
            return new DpiProfile
            {
                Id = Guid.NewGuid().ToString(),
                Name = $"{Name} (Copy)",
                Dpi = Dpi,
                PollingRateHz = PollingRateHz,
                WindowsPointerSpeed = WindowsPointerSpeed,
                MouseAcceleration = MouseAcceleration,
                AngleSnapping = AngleSnapping,
                LiftOffDistanceMm = LiftOffDistanceMm,
                RgbHexColor = RgbHexColor,
                ScrollSpeedLines = ScrollSpeedLines,
                DoubleClickSpeedMs = DoubleClickSpeedMs,
                IsFavorite = false,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };
        }
    }
}
