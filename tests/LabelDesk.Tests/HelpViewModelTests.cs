using FluentAssertions;
using LabelDesk.Services;
using LabelDesk.ViewModels;

namespace LabelDesk.Tests;

public class HelpViewModelTests
{
    private class FakeLocalization : ILocalizationService
    {
        public string CurrentLanguage { get; set; } = "pl";
        public event EventHandler? LanguageChanged;
        public void SetLanguage(string language)
        {
            CurrentLanguage = language;
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
        public string Get(string key) => key;
        public string Get(string key, params object[] args) => args.Length > 0 ? $"{key} ({string.Join(", ", args)})" : key;
        public string GetFieldLabel(string key, string? fallbackDisplayName = null) => fallbackDisplayName ?? key;
        public string LocalizeMessage(string? messageOrKey) => messageOrKey ?? string.Empty;
    }

    private class FakeLog : IAppLog
    {
        public void Info(string message) { }
        public void Warn(string message) { }
        public void Error(string message, Exception? ex = null) { }
    }

    [Fact]
    public void HelpViewModel_initializes_with_topics_and_releases()
    {
        var loc = new FakeLocalization();
        var log = new FakeLog();
        var content = new HelpContentService();

        var vm = new HelpViewModel(loc, log, content);

        vm.FilteredTopics.Should().NotBeEmpty();
        vm.FilteredTopics.Count.Should().BeGreaterThanOrEqualTo(8);
        vm.SelectedTopic.Should().NotBeNull();
        vm.WhatsNewReleases.Should().NotBeEmpty();
        vm.SelectedWhatsNewRelease.Should().NotBeNull();
        vm.IsGuideSelected.Should().BeTrue();
        vm.IsDocumentSection.Should().BeFalse();
    }

    [Fact]
    public void HelpViewModel_section_switching_updates_flags_properly()
    {
        var loc = new FakeLocalization();
        var log = new FakeLog();
        var content = new HelpContentService();
        var vm = new HelpViewModel(loc, log, content);

        vm.SelectWhatsNewCommand.Execute(null);
        vm.IsWhatsNewSelected.Should().BeTrue();
        vm.IsGuideSelected.Should().BeFalse();
        vm.IsDocumentSection.Should().BeFalse();

        vm.SelectChangelogCommand.Execute(null);
        vm.IsChangelogSelected.Should().BeTrue();
        vm.IsDocumentSection.Should().BeTrue();

        vm.SelectSecurityCommand.Execute(null);
        vm.IsSecuritySelected.Should().BeTrue();
        vm.IsDocumentSection.Should().BeTrue();

        vm.SelectLicenseCommand.Execute(null);
        vm.IsLicenseSelected.Should().BeTrue();
        vm.IsDocumentSection.Should().BeTrue();

        vm.SelectGuideCommand.Execute(null);
        vm.IsGuideSelected.Should().BeTrue();
        vm.IsDocumentSection.Should().BeFalse();
    }

    [Fact]
    public void HelpViewModel_search_filtering_filters_topics_by_text()
    {
        var loc = new FakeLocalization();
        var log = new FakeLog();
        var content = new HelpContentService();
        var vm = new HelpViewModel(loc, log, content);

        var totalCount = vm.FilteredTopics.Count;

        vm.SearchFilter = "HUD";
        vm.FilteredTopics.Should().NotBeEmpty();
        vm.FilteredTopics.Count.Should().BeLessThan(totalCount);
        vm.FilteredTopics.Should().Contain(t => t.Title.Contains("HUD"));

        vm.ClearSearchCommand.Execute(null);
        vm.SearchFilter.Should().BeEmpty();
        vm.FilteredTopics.Count.Should().Be(totalCount);
    }

    [Fact]
    public void HelpViewModel_language_change_refreshes_content()
    {
        var loc = new FakeLocalization();
        var log = new FakeLog();
        var content = new HelpContentService();
        var vm = new HelpViewModel(loc, log, content);

        var plTitle = vm.SelectedTopic!.Title;

        loc.SetLanguage("en");
        var enTitle = vm.SelectedTopic!.Title;

        enTitle.Should().NotBe(plTitle);
        vm.SelectedTopic.Title.Should().Contain("Quick Print");
    }
}
