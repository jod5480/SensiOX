using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Web.Script.Serialization;
using System.Threading.Tasks;
using SensiOX.Core.Interfaces;
using SensiOX.Core.Models;

namespace SensiOX.Profiles.Data
{
    public class ProfileRepository : IProfileRepository
    {
        private readonly string _dbPath;
        private readonly string _jsonFallbackPath;
        private readonly List<DpiProfile> _inMemoryProfiles = new();
        private readonly Dictionary<string, SensitivityProfile> _inMemorySensitivity = new();

        public ProfileRepository()
        {
            string appData = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SensiOX");
            Directory.CreateDirectory(appData);
            _dbPath = Path.Combine(appData, "SensiOX.db");
            _jsonFallbackPath = Path.Combine(appData, "profiles_backup.json");

            if (!LoadFromDisk())
            {
                InitializeDefaults();
                SaveToDisk();
            }
        }

        private void InitializeDefaults()
        {
            var defaultProf = new DpiProfile
            {
                Id = "default_competitive",
                Name = "CS2 / Valorant Pro",
                Dpi = 800,
                PollingRateHz = 1000,
                WindowsPointerSpeed = 10,
                MouseAcceleration = false,
                AngleSnapping = false,
                LiftOffDistanceMm = 1.0,
                RgbHexColor = "#00FF66",
                IsFavorite = true
            };

            var highDpiProf = new DpiProfile
            {
                Id = "fast_apex",
                Name = "FiveM / Apex High Speed",
                Dpi = 1600,
                PollingRateHz = 1000,
                WindowsPointerSpeed = 10,
                MouseAcceleration = false,
                AngleSnapping = false,
                LiftOffDistanceMm = 1.2,
                RgbHexColor = "#FF9900",
                IsFavorite = false
            };

            var desktopProf = new DpiProfile
            {
                Id = "desktop_work",
                Name = "Desktop & Productivity",
                Dpi = 1200,
                PollingRateHz = 500,
                WindowsPointerSpeed = 10,
                MouseAcceleration = true,
                AngleSnapping = false,
                LiftOffDistanceMm = 2.0,
                RgbHexColor = "#00AAFF",
                IsFavorite = false
            };

            _inMemoryProfiles.Add(defaultProf);
            _inMemoryProfiles.Add(highDpiProf);
            _inMemoryProfiles.Add(desktopProf);

            _inMemorySensitivity["cs2.exe"] = new SensitivityProfile
            {
                ProfileId = defaultProf.Id,
                GameName = "Counter-Strike 2",
                ProcessExecutable = "cs2.exe",
                HipfireSensitivity = 1.2
            };

            _inMemorySensitivity["valorant.exe"] = new SensitivityProfile
            {
                ProfileId = defaultProf.Id,
                GameName = "Valorant",
                ProcessExecutable = "valorant.exe",
                HipfireSensitivity = 0.35
            };

            _inMemorySensitivity["fivem.exe"] = new SensitivityProfile
            {
                ProfileId = highDpiProf.Id,
                GameName = "FiveM (GTA V)",
                ProcessExecutable = "fivem.exe",
                HipfireSensitivity = 1.0
            };
        }

        private bool LoadFromDisk()
        {
            try
            {
                string? targetPath = null;
                if (File.Exists(_jsonFallbackPath)) targetPath = _jsonFallbackPath;
                else if (File.Exists("profiles.json")) targetPath = "profiles.json";

                if (targetPath != null)
                {
                    string json = File.ReadAllText(targetPath);
                    var serializer = new JavaScriptSerializer();
                    var profiles = serializer.Deserialize<List<DpiProfile>>(json);
                    if (profiles != null && profiles.Count > 0)
                    {
                        _inMemoryProfiles.Clear();
                        _inMemoryProfiles.AddRange(profiles);
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        private void SaveToDisk()
        {
            try
            {
                var serializer = new JavaScriptSerializer();
                string json = serializer.Serialize(_inMemoryProfiles);
                File.WriteAllText(_jsonFallbackPath, json);
                File.WriteAllText("profiles.json", json);
            }
            catch
            {
            }
        }

        public Task<List<DpiProfile>> GetAllProfilesAsync()
        {
            return Task.FromResult(_inMemoryProfiles.ToList());
        }

        public Task<DpiProfile?> GetProfileByIdAsync(string id)
        {
            var profile = _inMemoryProfiles.FirstOrDefault(p => p.Id == id);
            return Task.FromResult<DpiProfile?>(profile);
        }

        public Task<DpiProfile> CreateProfileAsync(DpiProfile profile)
        {
            if (string.IsNullOrEmpty(profile.Id))
                profile.Id = Guid.NewGuid().ToString();

            profile.CreatedAt = DateTime.UtcNow;
            profile.UpdatedAt = DateTime.UtcNow;
            _inMemoryProfiles.Add(profile);
            SaveToDisk();

            return Task.FromResult(profile);
        }

        public Task<bool> UpdateProfileAsync(DpiProfile profile)
        {
            int idx = _inMemoryProfiles.FindIndex(p => p.Id == profile.Id);
            if (idx >= 0)
            {
                profile.UpdatedAt = DateTime.UtcNow;
                _inMemoryProfiles[idx] = profile;
                SaveToDisk();
                return Task.FromResult(true);
            }
            return Task.FromResult(false);
        }

        public Task<bool> DeleteProfileAsync(string id)
        {
            int removed = _inMemoryProfiles.RemoveAll(p => p.Id == id);
            if (removed > 0)
            {
                SaveToDisk();
            }
            return Task.FromResult(removed > 0);
        }

        public Task<DpiProfile> DuplicateProfileAsync(string id)
        {
            var source = _inMemoryProfiles.FirstOrDefault(p => p.Id == id);
            if (source == null)
                throw new ArgumentException("Profile not found to duplicate.");

            var copy = source.Clone();
            _inMemoryProfiles.Add(copy);
            SaveToDisk();
            return Task.FromResult(copy);
        }

        public Task<string> ExportProfilesToJsonAsync()
        {
            var serializer = new JavaScriptSerializer();
            string json = serializer.Serialize(_inMemoryProfiles);
            return Task.FromResult(json);
        }

        public Task<bool> ImportProfilesFromJsonAsync(string jsonContent)
        {
            try
            {
                var serializer = new JavaScriptSerializer();
                var imported = serializer.Deserialize<List<DpiProfile>>(jsonContent);
                if (imported != null && imported.Count > 0)
                {
                    _inMemoryProfiles.Clear();
                    _inMemoryProfiles.AddRange(imported);
                    SaveToDisk();
                    return Task.FromResult(true);
                }
            }
            catch
            {
            }
            return Task.FromResult(false);
        }

        public Task<SensitivityProfile?> GetSensitivityProfileByGameAsync(string gameExecutable)
        {
            if (_inMemorySensitivity.TryGetValue(gameExecutable.ToLowerInvariant(), out var sens))
            {
                return Task.FromResult<SensitivityProfile?>(sens);
            }
            return Task.FromResult<SensitivityProfile?>(null);
        }

        public Task SaveSensitivityProfileAsync(SensitivityProfile sensitivityProfile)
        {
            if (!string.IsNullOrEmpty(sensitivityProfile.ProcessExecutable))
            {
                _inMemorySensitivity[sensitivityProfile.ProcessExecutable.ToLowerInvariant()] = sensitivityProfile;
            }
            return Task.CompletedTask;
        }
    }
}
