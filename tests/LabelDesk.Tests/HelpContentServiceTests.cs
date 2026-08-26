using FluentAssertions;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class HelpContentServiceTests
{
    [Theory]
    [InlineData("en")]
    [InlineData("pl")]
    public void HelpContentService_loads_topics_and_releases_from_json(string language)
    {
        var service = new HelpContentService();

        var topics = service.GetGuideTopics(language);
        var releases = service.GetWhatsNewReleases(language);

        topics.Should().NotBeEmpty();
        topics.Should().OnlyContain(t => !string.IsNullOrWhiteSpace(t.Id) && !string.IsNullOrWhiteSpace(t.Title));
        releases.Should().NotBeEmpty();
        releases.Should().OnlyContain(r => !string.IsNullOrWhiteSpace(r.Version) && !string.IsNullOrWhiteSpace(r.Title));
    }

    [Fact]
    public void HelpContentService_falls_back_to_english_for_unknown_language()
    {
        var service = new HelpContentService();

        var en = service.GetGuideTopics("en");
        var other = service.GetGuideTopics("de");

        other.Should().NotBeEmpty();
        other.Should().BeEquivalentTo(en);
    }
}
