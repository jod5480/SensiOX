using System;
using System.IO;
using System.Threading.Tasks;
using SensiOX.Core.Interfaces;

namespace SensiOX.Profiles.Services
{
    public class ProfileImportExportService
    {
        private readonly IProfileRepository _repository;

        public ProfileImportExportService(IProfileRepository repository)
        {
            _repository = repository;
        }

        public async Task<bool> ExportToFileAsync(string filePath)
        {
            try
            {
                string json = await _repository.ExportProfilesToJsonAsync();
                await Task.Run(() => File.WriteAllText(filePath, json));
                return true;
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> ImportFromFileAsync(string filePath)
        {
            try
            {
                if (!File.Exists(filePath)) return false;
                string json = await Task.Run(() => File.ReadAllText(filePath));
                return await _repository.ImportProfilesFromJsonAsync(json);
            }
            catch
            {
                return false;
            }
        }
    }
}
