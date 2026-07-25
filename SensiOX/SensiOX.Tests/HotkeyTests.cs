using Microsoft.VisualStudio.TestTools.UnitTesting;
using SensiOX.Services.Hotkeys;
using SensiOX.Services.Process;

namespace SensiOX.Tests
{
    [TestClass]
    public class HotkeyTests
    {
        [TestMethod]
        public void HotkeyService_CanBindAndRetrieveProfiles()
        {
            var service = new HotkeyService();
            service.BindProfileToHotkey(101, "cs2_profile");

            string? retrieved = service.GetBoundProfileId(101);
            Assert.AreEqual("cs2_profile", retrieved);
        }
    }

    [TestClass]
    public class ProcessMonitorTests
    {
        [TestMethod]
        public void ProcessMonitor_CanRegisterAndUnregisterMappings()
        {
            var service = new ProcessMonitorService();
            service.RegisterGameMapping("overwatch.exe", "fast_apex");

            service.UnregisterGameMapping("overwatch.exe");
            Assert.IsNull(service.GetActiveGameExecutable());
        }
    }
}
