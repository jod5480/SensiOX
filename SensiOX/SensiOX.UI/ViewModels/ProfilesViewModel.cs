using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using SensiOX.Core.Interfaces;
using SensiOX.Core.Models;

namespace SensiOX.UI.ViewModels
{
    public class ProfilesViewModel : BaseViewModel
    {
        private readonly IProfileRepository _repository;
        private DpiProfile? _selectedProfile;

        public ObservableCollection<DpiProfile> Profiles { get; } = new();

        public DpiProfile? SelectedProfile
        {
            get => _selectedProfile;
            set
            {
                if (SetField(ref _selectedProfile, value) && value != null)
                {
                    // Load detail settings for selected profile
                }
            }
        }

        public ProfilesViewModel(IProfileRepository repository)
        {
            _repository = repository;
            _ = LoadProfilesAsync();
        }

        public async Task LoadProfilesAsync()
        {
            var list = await _repository.GetAllProfilesAsync();
            Profiles.Clear();
            foreach (var p in list)
            {
                Profiles.Add(p);
            }
            if (Profiles.Count > 0)
                SelectedProfile = Profiles[0];
        }

        public async Task CreateNewProfileAsync(string name, int dpi, int polling)
        {
            var newProf = new DpiProfile
            {
                Name = name,
                Dpi = dpi,
                PollingRateHz = polling
            };
            await _repository.CreateProfileAsync(newProf);
            await LoadProfilesAsync();
            SelectedProfile = newProf;
        }

        public async Task DuplicateSelectedProfileAsync()
        {
            if (SelectedProfile != null)
            {
                var copy = await _repository.DuplicateProfileAsync(SelectedProfile.Id);
                await LoadProfilesAsync();
                SelectedProfile = copy;
            }
        }

        public async Task DeleteSelectedProfileAsync()
        {
            if (SelectedProfile != null && Profiles.Count > 1)
            {
                await _repository.DeleteProfileAsync(SelectedProfile.Id);
                await LoadProfilesAsync();
            }
        }
    }
}
