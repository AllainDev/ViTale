using FluentAssertions;
using Domain.Entities;

namespace Domain.Tests.Entities;

public class AnalyticsEventTests
{
    static readonly DateTime Now = new(2026, 11, 15, 1, 0, 0, DateTimeKind.Utc);

    [Fact] public void PageView_KeepsVisitorAndNewProps()
    {
        var e = AnalyticsEvent.TryCreate("page_view", "s1", null, "vi", "VN",
            new Dictionary<string, string?> { ["path"] = "/discover", ["os"] = "ios", ["browser"] = "zalo", ["screen"] = "390x844", ["evil"] = "x" },
            Now, visitorId: "v-123")!;
        e.VisitorId.Should().Be("v-123");
        e.ReadProps().Should().BeEquivalentTo(new Dictionary<string, string> { ["path"] = "/discover", ["os"] = "ios", ["browser"] = "zalo", ["screen"] = "390x844" });
    }

    [Theory, InlineData("chat_ask"), InlineData("chat_limit")]
    public void ClientCannotSendServerEvents(string name) =>
        AnalyticsEvent.TryCreate(name, "s1", null, null, null, null, Now).Should().BeNull();

    [Fact] public void CreateServer_SetsTierAndCode_AndRejectsClientNames()
    {
        var t = Guid.CreateVersion7();
        var e = AnalyticsEvent.CreateServer("chat_limit", t, new Dictionary<string, string?> { ["tier"] = "guest", ["code"] = "GUEST_LIMIT_REACHED" }, Now);
        e.TravelerId.Should().Be(t);
        e.SessionId.Should().Be("server");
        e.ReadProps()["code"].Should().Be("GUEST_LIMIT_REACHED");
        FluentActions.Invoking(() => AnalyticsEvent.CreateServer("page_view", t, new Dictionary<string, string?>(), Now)).Should().Throw<ArgumentException>();
    }

    [Fact] public void VisitorId_IsClippedTo64() =>
        AnalyticsEvent.TryCreate("page_view", "s", null, null, null, null, Now, new string('a', 100))!.VisitorId!.Length.Should().Be(64);
}
