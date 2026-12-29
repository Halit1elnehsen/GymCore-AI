using GymCore.Domain.Common;
namespace GymCore.Domain.Memberships;

public sealed class MembershipFreeze
{
    private MembershipFreeze() { }
    public long Id { get; private set; }
    public long MembershipId { get; private set; }
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDateExclusive { get; private set; }
    public string Reason { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateOnly? ReleasedOn { get; private set; }
    public int ExtensionDays => Math.Max(0, (ReleasedOn is {} released && released < EndDateExclusive ? released : EndDateExclusive).DayNumber - StartDate.DayNumber);
    public bool IsFrozenOn(DateOnly date) => StartDate <= date && date < EndDateExclusive && (ReleasedOn is null || date < ReleasedOn);

    internal static MembershipFreeze Create(DateOnly start, DateOnly end, string reason, DateTimeOffset now)
    {
        if (end <= start) throw new DomainException("freeze.date.invalid");
        if (string.IsNullOrWhiteSpace(reason) || reason.Trim().Length > 300)
            throw new DomainException("freeze.reason.invalid");
        return new() { StartDate = start, EndDateExclusive = end, Reason = reason.Trim(), CreatedAt = now.ToUniversalTime() };
    }
    internal void Release(DateOnly today)
    {
        if (ReleasedOn is not null || today >= EndDateExclusive)
            throw new DomainException("freeze.not_pending");
        ReleasedOn = today;
    }
}
