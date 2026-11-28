using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    /// <summary>Keeps every test's logging out of the user's real %LocalAppData%\Pictaurus\log.txt.</summary>
    [TestClass]
    public static class TestAssemblySetup
    {
        static string _logDirectory;

        [AssemblyInitialize]
        public static void Initialize(TestContext context)
        {
            _logDirectory = Path.Combine(Path.GetTempPath(), "PictaurusTestsLog-" + Guid.NewGuid());
            Log.FilePath = Path.Combine(_logDirectory, "log.txt");
        }

        [AssemblyCleanup]
        public static void Cleanup()
        {
            if (Directory.Exists(_logDirectory)) Directory.Delete(_logDirectory, true);
        }
    }
}
