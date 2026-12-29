using GymCore.Domain.Attendance;
using GymCore.Domain.Common;
using GymCore.Domain.Members;
using GymCore.Domain.Memberships;
using GymCore.Domain.Payments;

namespace GymCore.UnitTests;

public sealed class DomainRulesTests
{
    private static readonly DateTimeOffset UtcNow = new(2026, 12, 11, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void MemberRejectsBlankName() =>
        Assert.Throws<DomainException>(() => Member.Create("  ", null, null, UtcNow));

    [Fact]
    public void MemberTrimsNameAndNormalizesBlankContactFields()
    {
        var member = Member.Create("  Ada Yılmaz  ", " ", null, UtcNow);

        Assert.Equal("Ada Yılmaz", member.FullName);
        Assert.Null(member.Phone);
        Assert.Null(member.Email);
    }

    [Fact]
    public void ReactivatingMemberPreservesIdentityAndContactDetails()
    {
        var member=Member.Create("Sentetik Üye",null,"ornek@example.test",UtcNow);
        member.Deactivate();
        Assert.False(member.IsActive);
        member.Activate();
        Assert.True(member.IsActive);
        Assert.Equal("Sentetik Üye",member.FullName);
        Assert.Equal("ornek@example.test",member.Email);
        Assert.Equal(UtcNow,member.CreatedAt);
    }

    [Fact]
    public void PlanRejectsZeroDays() =>
        Assert.Throws<DomainException>(() => MembershipPlan.Create("Aylık", 0, 100m, UtcNow));

    [Fact]
    public void PlanRejectsFractionsBeyondTwo() =>
        Assert.Throws<DomainException>(() => MembershipPlan.Create("Aylık", 30, 100.001m, UtcNow));

    [Fact]
    public void ValidThirtyDayMembershipUsesExclusiveEnd()
    {
        var membership = Membership.Create(1, 1, "Aylık", 30, 1000m, new DateOnly(2026, 12, 11), UtcNow);

        Assert.Equal(new DateOnly(2027, 1, 10), membership.EndDateExclusive);
        Assert.True(membership.IsValidOn(new DateOnly(2027, 1, 9)));
        Assert.False(membership.IsValidOn(new DateOnly(2027, 1, 10)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void PaymentRejectsNonpositive(decimal amount) =>
        Assert.Throws<DomainException>(() => Payment.Create(1, amount, PaymentMethod.Cash, UtcNow));

    [Fact]
    public void PaymentRejectsUnsupportedMethod() =>
        Assert.Throws<DomainException>(() => Payment.Create(1, 10m, (PaymentMethod)999, UtcNow));

    [Fact]
    public void VisitRejectsEarlierExit()
    {
        var visit = CheckIn.Create(1, UtcNow);

        Assert.Throws<DomainException>(() => visit.Close(UtcNow.AddSeconds(-1)));
    }
}
