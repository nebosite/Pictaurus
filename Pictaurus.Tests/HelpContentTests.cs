using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Pictaurus.Tests
{
    [TestClass]
    public class HelpContentTests
    {
        [TestMethod]
        public void FeedbackEmail_HasDefaultSubject()
        {
            Assert.AreEqual("mailto:pictaurus@thejcrew.net?subject=Pictaurus%20feedback", HelpContent.FeedbackEmailUrl);
        }

        [TestMethod]
        public void HelpLinks_OfferGitHubIssuesAndEmail()
        {
            var links = HelpContent.HelpLinks;

            Assert.AreEqual(2, links.Length);
            Assert.AreEqual(HelpContent.IssuesUrl, links[0].Url);
            Assert.AreEqual(HelpContent.FeedbackEmailUrl, links[1].Url);
        }

        [TestMethod]
        public void HelpLinks_EachAppearInTheLinkText()
        {
            // The dialog underlines each link's text inside the sentence, so it must be there.
            foreach (DialogLink link in HelpContent.HelpLinks)
            {
                StringAssert.Contains(HelpContent.HelpLinkText, link.Text);
            }
        }
    }
}
