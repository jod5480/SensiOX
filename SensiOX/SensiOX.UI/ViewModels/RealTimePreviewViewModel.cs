using System;

namespace SensiOX.UI.ViewModels
{
    public class RealTimePreviewViewModel : BaseViewModel
    {
        private double _currentVelocityMs = 1.42;
        private int _measuredPollingRateHz = 1000;
        private double _inputLatencyMs = 0.85;
        private double _distanceTraveledCm = 142.5;

        public double CurrentVelocityMs { get => _currentVelocityMs; set => SetField(ref _currentVelocityMs, value); }
        public int MeasuredPollingRateHz { get => _measuredPollingRateHz; set => SetField(ref _measuredPollingRateHz, value); }
        public double InputLatencyMs { get => _inputLatencyMs; set => SetField(ref _inputLatencyMs, value); }
        public double DistanceTraveledCm { get => _distanceTraveledCm; set => SetField(ref _distanceTraveledCm, value); }
    }
}
