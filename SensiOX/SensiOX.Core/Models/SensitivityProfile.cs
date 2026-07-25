using System;

namespace SensiOX.Core.Models
{
    /// <summary>
    /// Represents game-specific in-game sensitivity and multiplier settings.
    /// </summary>
    public class SensitivityProfile
    {
        public string Id { get; set; } = Guid.NewGuid().ToString();
        public string ProfileId { get; set; } = string.Empty;
        public string GameName { get; set; } = "Universal Game";
        public string ProcessExecutable { get; set; } = "game.exe";

        public double HipfireSensitivity { get; set; } = 1.0;
        public double AdsSensitivity { get; set; } = 1.0;
        public double SniperSensitivity { get; set; } = 1.0;

        public double HorizontalMultiplier { get; set; } = 1.0;
        public double VerticalMultiplier { get; set; } = 1.0;

        public string AccelerationCurve { get; set; } = "Linear"; // Linear, Exponential, Custom
        public bool PrecisionMode { get; set; } = false;
        public double SmoothingFactor { get; set; } = 0.0;
        public double MicroAdjustmentStep { get; set; } = 0.05;

        /// <summary>
        /// Calculated effective edpi (DPI * Hipfire Sensitivity).
        /// </summary>
        public double CalculateEdpi(int baseDpi) => baseDpi * HipfireSensitivity;
    }
}
