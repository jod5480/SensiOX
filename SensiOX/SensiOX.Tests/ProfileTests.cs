using System.Threading.Tasks;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using SensiOX.Core.Models;
using SensiOX.Profiles.Data;

namespace SensiOX.Tests
{
    [TestClass]
    public class ProfileTests
    {
        [TestMethod]
        public async Task ProfileRepository_InitializesDefaultsSuccessfully()
        {
            var repo = new ProfileRepository();
            var profiles = await repo.GetAllProfilesAsync();

            Assert.IsNotNull(profiles);
            Assert.IsTrue(profiles.Count > 0);
            Assert.IsTrue(profiles.Exists(p => p.Name.Contains("CS2")));
        }

        [TestMethod]
        public async Task ProfileRepository_CanCreateAndDuplicateProfile()
        {
            var repo = new ProfileRepository();
            var newProf = new DpiProfile
            {
                Name = "Apex Legends Ultra",
                Dpi = 1600,
                PollingRateHz = 2000
            };

            var created = await repo.CreateProfileAsync(newProf);
            Assert.IsNotNull(created.Id);

            var duplicate = await repo.DuplicateProfileAsync(created.Id);
            Assert.IsNotNull(duplicate);
            Assert.AreNotEqual(created.Id, duplicate.Id);
            Assert.IsTrue(duplicate.Name.Contains("Copy"));
        }

        [TestMethod]
        public void SensitivityProfile_EdpiCalculation_IsCorrect()
        {
            var profile = new SensitivityProfile
            {
                HipfireSensitivity = 1.25
            };

            double edpi = profile.CalculateEdpi(800);
            Assert.AreEqual(1000.0, edpi);
        }
    }
}
