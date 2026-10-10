using System;
using System.Linq;
using System.Reflection;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using WebApi.Controllers;
using Xunit;

namespace Application.Tests.Controllers;

/// <summary>
/// V-32.9h: regression test cho AccessoryQuickController route prefix.
/// Bug V-32.9f ban đầu dùng <c>[Route("api/chat/accessory")]</c> (thiếu /v1/),
/// khiến frontend gọi <c>/api/v1/chat/accessory/...</c> → 404. Fix: thêm /v1/
/// để khớp convention toàn project.
/// </summary>
public class AccessoryQuickControllerRouteTests
{
    [Fact]
    public void V_32_9h_ClassRoute_HasV1Prefix()
    {
        var attr = typeof(AccessoryQuickController)
            .GetCustomAttribute<RouteAttribute>(inherit: false);

        attr.Should().NotBe("route attribute missing");
        attr!.Template.Should().Be("api/v1/chat/accessory",
            "frontend API_BASE_URL là http://localhost:5000/api/v1 và gọi " +
            "`${API_BASE}/chat/accessory/${key}`; controller phải khớp để browser " +
            "tap accessory không 404");
    }

    [Fact]
    public void V_32_9h_HttpGet_HasRelativeKeyRoute()
    {
        // Method-level route "{key}" — combined với class route → api/v1/chat/accessory/{key}
        var method = typeof(AccessoryQuickController)
            .GetMethod(nameof(AccessoryQuickController.StreamAccessoryAnswerAsync));

        method.Should().NotBeNull();
        var httpGet = method!.GetCustomAttribute<HttpGetAttribute>(inherit: false);
        httpGet.Should().NotBeNull("endpoint phải là GET để SSE stream hoạt động");
        // Template có thể null (= "{key}"); check via attribute.Template or null → "{key}"
        var template = httpGet!.Template;
        (template == null || template.Contains("{key}")).Should().BeTrue(
            "method route phải chứa {key} để match URL /api/v1/chat/accessory/nonBaTam");
    }

    [Fact]
    public void V_32_9h_TopicByKey_ContainsBothAccessories()
    {
        // Đảm bảo TopicByKey map có 2 entries cho 2 accessory zones ở V-32.9e
        // (dùng reflection vì TopicByKey là private static).
        var field = typeof(AccessoryQuickController)
            .GetField("TopicByKey", BindingFlags.NonPublic | BindingFlags.Static);

        field.Should().NotBeNull("TopicByKey phải tồn tại cho V-32.9f accessory mapping");
        var dict = (System.Collections.Generic.IReadOnlyDictionary<string, string>?)field!.GetValue(null);

        dict.Should().NotBeNull();
        dict!.Keys.Should().Contain(new[] { "nonBaTam", "aoTuThan" },
            "2 accessory zones ở V-32.9d phải map sang KB topics");
    }
}
