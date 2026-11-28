using System;
using System.IO;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class LogTests
    {
        string _tempDir;
        string _originalPath;

        [TestInitialize]
        public void Setup()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "PictaurusLogTests-" + Guid.NewGuid());
            _originalPath = Log.FilePath;
            Log.FilePath = Path.Combine(_tempDir, "log.txt");
        }

        [TestCleanup]
        public void Cleanup()
        {
            Log.FilePath = _originalPath;
            if (Directory.Exists(_tempDir)) Directory.Delete(_tempDir, true);
        }

        [TestMethod]
        public void Error_WithException_WritesMessageAndExceptionToFile()
        {
            Log.Error("could not load", new InvalidOperationException("boom"));

            string text = File.ReadAllText(Log.FilePath);
            StringAssert.Contains(text, "ERROR");
            StringAssert.Contains(text, "could not load");
            StringAssert.Contains(text, "boom");
        }

        [TestMethod]
        public void Info_CreatesMissingDirectory()
        {
            Log.Info("hello");

            Assert.IsTrue(File.Exists(Log.FilePath));
        }

        [TestMethod]
        public void Write_WhenLogExceedsLimit_RollsToOldFile()
        {
            Directory.CreateDirectory(_tempDir);
            File.WriteAllText(Log.FilePath, new string('x', 1024 * 1024 + 1));

            Log.Info("fresh");

            Assert.IsTrue(File.Exists(Path.Combine(_tempDir, "log.old.txt")));
            StringAssert.Contains(File.ReadAllText(Log.FilePath), "fresh");
            Assert.IsTrue(new FileInfo(Log.FilePath).Length < 1024);
        }
    }
}
