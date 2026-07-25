using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SensiOX.Core.Interfaces;
using SensiOX.Core.Native;

namespace SensiOX.Services.Process
{
    public class ProcessMonitorService : IProcessMonitorService
    {
        public event EventHandler<string>? GameProcessStarted;
        public event EventHandler<string>? GameProcessStopped;

        private readonly ConcurrentDictionary<string, string> _gameMappings = new(StringComparer.OrdinalIgnoreCase);
        private CancellationTokenSource? _cts;
        private string? _activeGameExe;

        public ProcessMonitorService()
        {
            RegisterGameMapping("fivem.exe", "fast_apex");
            RegisterGameMapping("gta5.exe", "fast_apex");
            RegisterGameMapping("valorant.exe", "default_competitive");
            RegisterGameMapping("cs2.exe", "default_competitive");
            RegisterGameMapping("pubg.exe", "fast_apex");
            RegisterGameMapping("fortnite.exe", "fast_apex");
        }

        public void StartMonitoring()
        {
            if (_cts != null) return;

            _cts = new CancellationTokenSource();
            Task.Run(() => MonitorLoopAsync(_cts.Token));
        }

        public void StopMonitoring()
        {
            _cts?.Cancel();
            _cts = null;
        }

        public void RegisterGameMapping(string executableName, string profileId)
        {
            _gameMappings[executableName.Trim()] = profileId;
        }

        public void UnregisterGameMapping(string executableName)
        {
            _gameMappings.TryRemove(executableName.Trim(), out _);
        }

        public string? GetActiveGameExecutable()
        {
            return _activeGameExe;
        }

        private async Task MonitorLoopAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                try
                {
                    string? detectedGame = CheckRunningProcesses();

                    if (detectedGame != _activeGameExe)
                    {
                        string? previousGame = _activeGameExe;
                        _activeGameExe = detectedGame;

                        if (previousGame != null)
                        {
                            GameProcessStopped?.Invoke(this, previousGame);
                        }

                        if (_activeGameExe != null)
                        {
                            GameProcessStarted?.Invoke(this, _activeGameExe);
                        }
                    }
                }
                catch
                {
                }

                await Task.Delay(2500, token);
            }
        }

        private string? CheckRunningProcesses()
        {
            try
            {
                // Instant Check 1: Foreground Window (0ms overhead)
                IntPtr fgHwnd = NativeMethods.GetForegroundWindow();
                if (fgHwnd != IntPtr.Zero)
                {
                    NativeMethods.GetWindowThreadProcessId(fgHwnd, out uint pid);
                    if (pid > 0)
                    {
                        using var proc = System.Diagnostics.Process.GetProcessById((int)pid);
                        string name = proc.ProcessName;
                        string match = MatchGameName(name);
                        if (match != null) return match;
                    }
                }

                // Selective Check 2: Targeted process name checks without enumerating 200+ system processes
                string[] targetNames = new string[] { "fivem", "FiveM", "gta5", "GTA5", "cs2", "valorant", "pubg", "tslgame", "fortnite" };
                foreach (var tName in targetNames)
                {
                    var procs = System.Diagnostics.Process.GetProcessesByName(tName);
                    if (procs.Length > 0)
                    {
                        string match = MatchGameName(procs[0].ProcessName);
                        foreach (var p in procs) p.Dispose();
                        if (match != null) return match;
                    }
                }
            }
            catch
            {
            }

            return null;
        }

        private string? MatchGameName(string name)
        {
            if (name.IndexOf("fivem", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("gtaprocess", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("gta5", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return "FiveM (GTA V)";
            }
            if (name.IndexOf("cs2", StringComparison.OrdinalIgnoreCase) >= 0) return "Counter-Strike 2";
            if (name.IndexOf("valorant", StringComparison.OrdinalIgnoreCase) >= 0) return "Valorant";
            if (name.IndexOf("pubg", StringComparison.OrdinalIgnoreCase) >= 0 ||
                name.IndexOf("tslgame", StringComparison.OrdinalIgnoreCase) >= 0) return "PUBG Battlegrounds";
            if (name.IndexOf("fortnite", StringComparison.OrdinalIgnoreCase) >= 0) return "Fortnite";

            return null;
        }
    }
}
