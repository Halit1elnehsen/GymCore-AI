using GymCore.Domain.Memberships;
using GymCore.Domain.Common;
namespace GymCore.UnitTests;
public sealed class MembershipFreezeTests
{
    static readonly DateOnly Today = new(2026,12,29);
    static readonly DateTimeOffset Now = new(2026,12,29,12,0,0,TimeSpan.Zero);
    static Membership Make() => Membership.Create(1,1,"Aylık",30,1000,Today.AddDays(-5),Now);
    [Fact]
    public void FreezeReservesDaysAndDeniesOnlyFrozenDates()
    {
        var m=Make();var original=m.EndDateExclusive;
        m.Freeze(Today,Today.AddDays(7)," Sağlık ",Today,Now);
        Assert.Equal(original.AddDays(7),m.EndDateExclusive);
        Assert.False(m.IsValidOn(Today));
        Assert.True(m.IsValidOn(Today.AddDays(7)));
        Assert.Equal("Sağlık",m.Freezes.Single().Reason);
    }
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(6)]
    public void EarlyReleaseUsesElapsedDays(int elapsed)
    {
        var m=Make();var end=m.EndDateExclusive;
        m.Freeze(Today,Today.AddDays(7),"Ara",Today,Now);
        m.ReleaseFreeze(Today.AddDays(elapsed));
        Assert.Equal(end.AddDays(elapsed),m.EndDateExclusive);
        Assert.True(m.IsValidOn(Today.AddDays(elapsed)));
        Assert.Equal(elapsed,m.Freezes.Single().ExtensionDays);
        Assert.Equal(Today.AddDays(elapsed),m.Freezes.Single().ReleasedOn);
    }
    [Fact]
    public void FutureFreezeCanBeCancelledWithoutExtension()
    {
        var m=Make();var end=m.EndDateExclusive;
        m.Freeze(Today.AddDays(3),Today.AddDays(6),"Seyahat",Today,Now);
        Assert.True(m.IsValidOn(Today));
        m.ReleaseFreeze(Today);
        Assert.Equal(end,m.EndDateExclusive);
        Assert.Equal(0,m.Freezes.Single().ExtensionDays);
    }
    [Theory]
    [InlineData(-1,2)]
    [InlineData(0,0)]
    [InlineData(3,2)]
    [InlineData(25,26)]
    public void InvalidDatesNeverChangeMembership(int start,int end)
    {
        var m=Make();var original=m.EndDateExclusive;
        Assert.Throws<DomainException>(()=>m.Freeze(Today.AddDays(start),Today.AddDays(end),"Ara",Today,Now));
        Assert.Empty(m.Freezes);Assert.Equal(original,m.EndDateExclusive);
    }
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void ReasonIsRequired(string reason) =>
        Assert.Throws<DomainException>(()=>Make().Freeze(Today,Today.AddDays(1),reason,Today,Now));
    [Fact]
    public void LargeReasonAndDateOverflowAreRejected()
    {
        Assert.Throws<DomainException>(()=>Make().Freeze(Today,Today.AddDays(1),new string('a',301),Today,Now));
        var m=Membership.Create(1,1,"P",2,1,DateOnly.MaxValue.AddDays(-3),Now);
        Assert.Throws<DomainException>(()=>m.Freeze(DateOnly.MaxValue.AddDays(-2),DateOnly.MaxValue,"Ara",DateOnly.MaxValue.AddDays(-2),Now));
    }
    [Fact]
    public void CompletedHistoryRemainsAndAnotherFreezeIsPossible()
    {
        var m=Make();m.Freeze(Today,Today.AddDays(2),"İlk",Today,Now);
        Assert.Throws<DomainException>(()=>m.Freeze(Today,Today.AddDays(1),"İkinci",Today,Now));
        Assert.True(m.IsValidOn(Today.AddDays(2)));
        Assert.Throws<DomainException>(()=>m.ReleaseFreeze(Today.AddDays(2)));
        m.Freeze(Today.AddDays(2),Today.AddDays(4),"İkinci",Today.AddDays(2),Now.AddDays(2));
        Assert.Equal(2,m.Freezes.Count);
    }
    [Fact]
    public void UpcomingExpiredAndCancelledCannotFreeze()
    {
        var upcoming=Membership.Create(1,1,"P",30,1,Today.AddDays(1),Now);
        Assert.Throws<DomainException>(()=>upcoming.Freeze(Today.AddDays(1),Today.AddDays(2),"A",Today,Now));
        var expired=Membership.Create(1,1,"P",1,1,Today.AddDays(-2),Now);
        Assert.Throws<DomainException>(()=>expired.Freeze(Today,Today.AddDays(1),"A",Today,Now));
        var cancelled=Make();cancelled.Cancel(Now);
        Assert.Throws<DomainException>(()=>cancelled.Freeze(Today,Today.AddDays(1),"A",Today,Now));
    }
}
