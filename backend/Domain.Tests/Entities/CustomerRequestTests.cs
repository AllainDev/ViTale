using FluentAssertions;
using Domain.Entities;
using Domain.Enums;

namespace Domain.Tests.Entities;

/// <summary>V13: phiếu yêu cầu — kiểm dữ liệu theo loại + luồng trạng thái D7.</summary>
public class CustomerRequestTests
{
    private static readonly DateOnly Today = new(2026, 10, 3);

    private static CustomerRequest Make(RequestType type, int? quantity = 2, string? place = "Hotel X, Hoan Kiem, Hanoi",
        DateOnly? desired = null, string channel = "email", string? phone = null, Guid? productId = null, string? accountEmail = "acc@example.com") =>
        CustomerRequest.Create("VT-ABC123", type, "Anna", "Anna@Example.com", phone, channel, "en", "I'd like two dolls please.",
            productId ?? Guid.NewGuid(), quantity, place, desired, accountEmail, null, Today);

    public static TheoryData<RequestType, RequestStatus[]> ValidPaths => new()
    {
        { RequestType.Order, [RequestStatus.Contacted, RequestStatus.Confirmed, RequestStatus.Paid, RequestStatus.Delivered] },
        { RequestType.Order, [RequestStatus.Cancelled] },
        { RequestType.Order, [RequestStatus.Contacted, RequestStatus.Cancelled] },
        { RequestType.Order, [RequestStatus.Contacted, RequestStatus.Confirmed, RequestStatus.Cancelled] },
        { RequestType.Order, [RequestStatus.Contacted, RequestStatus.Confirmed, RequestStatus.Paid, RequestStatus.Cancelled] },
        { RequestType.ProductQuestion, [RequestStatus.InProgress, RequestStatus.Answered, RequestStatus.Closed] },
        { RequestType.ProductQuestion, [RequestStatus.InProgress, RequestStatus.Answered, RequestStatus.InProgress, RequestStatus.Answered] },
        { RequestType.Other, [RequestStatus.InProgress, RequestStatus.Answered, RequestStatus.Closed] },
        { RequestType.AccountSupport, [RequestStatus.InProgress, RequestStatus.Resolved, RequestStatus.Closed] },
        { RequestType.AccountSupport, [RequestStatus.InProgress, RequestStatus.Resolved, RequestStatus.InProgress, RequestStatus.Resolved] },
    };

    [Theory]
    [MemberData(nameof(ValidPaths))]
    public void ValidTransitions_Succeed(RequestType type, RequestStatus[] path)
    {
        var r = Make(type);
        foreach (var to in path)
        {
            var from = r.Status;
            var ev = r.ChangeStatus(to, Guid.NewGuid(), null, DateTime.UtcNow);
            r.Status.Should().Be(to);
            ev.Kind.Should().Be("status");
            ev.FromStatus.Should().Be(from.ToString());
            ev.ToStatus.Should().Be(to.ToString());
        }
    }

    [Theory]
    [InlineData(RequestType.Order, RequestStatus.Paid)]
    [InlineData(RequestType.Order, RequestStatus.InProgress)]
    [InlineData(RequestType.Order, RequestStatus.Delivered)]
    [InlineData(RequestType.ProductQuestion, RequestStatus.Contacted)]
    [InlineData(RequestType.ProductQuestion, RequestStatus.Closed)]
    [InlineData(RequestType.AccountSupport, RequestStatus.Resolved)]
    [InlineData(RequestType.AccountSupport, RequestStatus.Answered)]
    [InlineData(RequestType.Other, RequestStatus.Cancelled)]
    public void InvalidTransitions_FromNew_Throw(RequestType type, RequestStatus to)
    {
        var r = Make(type);
        var act = () => r.ChangeStatus(to, Guid.NewGuid(), null, DateTime.UtcNow);
        act.Should().Throw<InvalidOperationException>();
        r.Status.Should().Be(RequestStatus.New);
    }

    [Fact]
    public void FinalStatus_SetsClosedAt_AndHasNoNext()
    {
        var r = Make(RequestType.Order);
        r.ClosedAt.Should().BeNull();
        var now = DateTime.UtcNow;

        r.ChangeStatus(RequestStatus.Cancelled, Guid.NewGuid(), "khách huỷ", now);

        r.ClosedAt.Should().Be(now);
        CustomerRequest.IsFinal(r.Status).Should().BeTrue();
        r.AllowedNext().Should().BeEmpty();
        var act = () => r.ChangeStatus(RequestStatus.Contacted, Guid.NewGuid(), null, now);
        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Queue_AccountSupport_IsAdmin_OthersManager()
    {
        Make(RequestType.AccountSupport).Queue.Should().Be(StaffRole.Admin);
        Make(RequestType.Order).Queue.Should().Be(StaffRole.Manager);
        Make(RequestType.ProductQuestion).Queue.Should().Be(StaffRole.Manager);
        Make(RequestType.Other).Queue.Should().Be(StaffRole.Manager);
    }

    [Fact]
    public void Order_MissingQuantity_Throws_WithParamName()
    {
        var act = () => Make(RequestType.Order, quantity: null);
        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("quantity");
    }

    [Fact]
    public void Order_DesiredDateYesterday_Throws()
    {
        var act = () => Make(RequestType.Order, desired: Today.AddDays(-1));
        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("desiredDate");
        Make(RequestType.Order, desired: Today).DesiredDate.Should().Be(Today);
    }

    [Fact]
    public void WhatsApp_WithoutPhone_Throws()
    {
        var act = () => Make(RequestType.Other, channel: "whatsapp", phone: null);
        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("phone");
        Make(RequestType.Other, channel: "whatsapp", phone: "+44 7700 900123").ContactChannel.Should().Be("whatsapp");
    }

    [Fact]
    public void Create_NormalizesEmail_IgnoresOrderFieldsForQuestion()
    {
        var r = Make(RequestType.ProductQuestion);
        r.Email.Should().Be("anna@example.com");
        r.Status.Should().Be(RequestStatus.New);
        r.Quantity.Should().BeNull();
        r.DeliveryPlace.Should().BeNull();
        r.AccountEmail.Should().BeNull();
        r.ProductId.Should().NotBeNull("hỏi sản phẩm được giữ sản phẩm");
    }

    [Fact]
    public void AccountSupport_RequiresAccountEmail()
    {
        var act = () => Make(RequestType.AccountSupport, accountEmail: null);
        act.Should().Throw<ArgumentException>().Which.ParamName.Should().Be("accountEmail");
    }

    [Fact]
    public void AddNote_EmptyBody_Throws()
    {
        var r = Make(RequestType.Other);
        var act = () => r.AddNote("  ", Guid.NewGuid(), DateTime.UtcNow);
        act.Should().Throw<ArgumentException>();
        r.AddNote("đã gọi khách", Guid.NewGuid(), DateTime.UtcNow).Kind.Should().Be("note");
    }
}
