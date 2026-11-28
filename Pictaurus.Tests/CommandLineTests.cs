using System;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class CommandLineTests
    {
        [TestMethod]
        public void NoArguments_OpensSettings()
        {
            // Windows' "Configure" (right-click the .scr) runs it with no arguments.
            Assert.AreEqual(ScreenSaverMode.Configure, CommandLine.Parse(new string[0]).Mode);
            Assert.AreEqual(ScreenSaverMode.Configure, CommandLine.Parse(null).Mode);
        }

        [DataTestMethod]
        [DataRow("/s")]
        [DataRow("/S")]
        [DataRow("-s")]
        [DataRow("/s:1234")]
        public void ShowSwitch_RunsScreenSaver(string arg)
        {
            Assert.AreEqual(ScreenSaverMode.ScreenSaver, CommandLine.Parse(new[] { arg }).Mode);
        }

        [TestMethod]
        public void Configure_WithoutHandle()
        {
            CommandLine result = CommandLine.Parse(new[] { "/c" });

            Assert.AreEqual(ScreenSaverMode.Configure, result.Mode);
            Assert.AreEqual(IntPtr.Zero, result.WindowHandle);
        }

        [TestMethod]
        public void Configure_WithColonHandle_KeepsOwnerHandle()
        {
            CommandLine result = CommandLine.Parse(new[] { "/C:4567" });

            Assert.AreEqual(ScreenSaverMode.Configure, result.Mode);
            Assert.AreEqual(new IntPtr(4567), result.WindowHandle);
        }

        [TestMethod]
        public void Preview_WithSeparateHandle()
        {
            CommandLine result = CommandLine.Parse(new[] { "/p", "1234" });

            Assert.AreEqual(ScreenSaverMode.Preview, result.Mode);
            Assert.AreEqual(new IntPtr(1234), result.WindowHandle);
        }

        [TestMethod]
        public void Preview_WithColonHandle()
        {
            CommandLine result = CommandLine.Parse(new[] { "/P:1234" });

            Assert.AreEqual(ScreenSaverMode.Preview, result.Mode);
            Assert.AreEqual(new IntPtr(1234), result.WindowHandle);
        }

        [DataTestMethod]
        [DataRow("/p")]
        [DataRow("/p:")]
        [DataRow("/p:abc")]
        [DataRow("/p:-5")]
        public void Preview_WithoutValidHandle_IsInvalid(string arg)
        {
            Assert.AreEqual(ScreenSaverMode.Invalid, CommandLine.Parse(new[] { arg }).Mode);
        }

        [TestMethod]
        public void Preview_WithNonNumericSecondArgument_IsInvalid()
        {
            Assert.AreEqual(ScreenSaverMode.Invalid, CommandLine.Parse(new[] { "/p", "nope" }).Mode);
        }

        [TestMethod]
        public void Debug_Switch()
        {
            Assert.AreEqual(ScreenSaverMode.Debug, CommandLine.Parse(new[] { "/d" }).Mode);
        }

        [TestMethod]
        public void UnknownSwitch_RunsScreenSaver()
        {
            Assert.AreEqual(ScreenSaverMode.ScreenSaver, CommandLine.Parse(new[] { "/x" }).Mode);
        }
    }
}
