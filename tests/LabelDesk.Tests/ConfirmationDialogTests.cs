using FluentAssertions;
using LabelDesk.Services;

namespace LabelDesk.Tests;

public class ConfirmationDialogTests
{
    private class FakeConfirmationDialogService : IConfirmationDialogService
    {
        public bool Response { get; set; } = true;
        public int CallCount { get; private set; }
        public string LastTitle { get; private set; } = string.Empty;
        public string LastMessage { get; private set; } = string.Empty;
        public bool LastIsDanger { get; private set; }

        public string LastDangerNotice { get; private set; } = string.Empty;

        public bool Confirm(string title, string message, string confirmButtonText = "", string cancelButtonText = "", bool isDanger = false, string dangerNotice = "")
        {
            CallCount++;
            LastTitle = title;
            LastMessage = message;
            LastIsDanger = isDanger;
            LastDangerNotice = dangerNotice;
            return Response;
        }
    }

    [Fact]
    public void ConfirmationDialogService_returns_configured_response_and_captures_parameters()
    {
        var fake = new FakeConfirmationDialogService { Response = false };
        var confirmed = fake.Confirm("Delete Title", "Are you sure?", isDanger: true, dangerNotice: "Warning details");

        confirmed.Should().BeFalse();
        fake.CallCount.Should().Be(1);
        fake.LastTitle.Should().Be("Delete Title");
        fake.LastMessage.Should().Be("Are you sure?");
        fake.LastIsDanger.Should().BeTrue();
        fake.LastDangerNotice.Should().Be("Warning details");
    }
}

