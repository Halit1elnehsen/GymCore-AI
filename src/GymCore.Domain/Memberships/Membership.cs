using GymCore.Domain.Common;

namespace GymCore.Domain.Memberships;

public sealed class Membership
{
    private Membership() { }

    public long Id { get; private set; }
    public long MemberId { get; private set; }
    public long PlanId { get; private set; }
    public string PlanNameSnapshot { get; private set; } = string.Empty;
    public DateOnly StartDate { get; private set; }
    public DateOnly EndDateExclusive { get; private set; }
    public decimal AgreedPrice { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    private readonly List<MembershipFreeze> _freezes = [];
    public IReadOnlyCollection<MembershipFreeze> Freezes => _freezes;
    public bool IsFrozenOn(DateOnly date) => _freezes.Any(f => f.IsFrozenOn(date));

    public void Freeze(DateOnly start, DateOnly end, string reason, DateOnly today, DateTimeOffset now)
    {
        EndDateExclusive = PreviewFreezeEnd(start, end, reason, today, now);
        _freezes.Add(MembershipFreeze.Create(start, end, reason, now));
    }

    public DateOnly PreviewFreezeEnd(DateOnly start, DateOnly end, string reason, DateOnly today, DateTimeOffset now)
    {
        if (CancelledAt is not null || today < StartDate || today >= EndDateExclusive)
            throw new DomainException("freeze.membership.invalid");
        if (start < today || start >= EndDateExclusive)
            throw new DomainException("freeze.date.invalid");
        if (_freezes.Any(f => f.ReleasedOn is null && f.EndDateExclusive > today))
            throw new DomainException("freeze.already_pending");
        var entry = MembershipFreeze.Create(start, end, reason, now);
        try { return EndDateExclusive.AddDays(entry.ExtensionDays); }
        catch (ArgumentOutOfRangeException) { throw new DomainException("freeze.date.invalid"); }
    }

    public void ReleaseFreeze(DateOnly today)
    {
        var entry = _freezes.SingleOrDefault(f => f.ReleasedOn is null && f.EndDateExclusive > today)
            ?? throw new DomainException("freeze.not_pending");
        int reserved = entry.ExtensionDays;
        entry.Release(today);
        EndDateExclusive = EndDateExclusive.AddDays(entry.ExtensionDays - reserved);
    }

    public static Membership Create(long memberId, long planId, string planName, int durationDays, decimal agreedPrice, DateOnly start, DateTimeOffset now)
    {
        if (memberId <= 0 || planId <= 0)
            throw new DomainException("membership.reference.invalid");
        if (string.IsNullOrWhiteSpace(planName) || planName.Trim().Length > 80)
            throw new DomainException("membership.plan_name.invalid");
        if (durationDays is < 1 or > 3650)
            throw new DomainException("membership.duration.invalid");
        if (agreedPrice < 0 || agreedPrice > 9_999_999_999.99m || decimal.Round(agreedPrice, 2) != agreedPrice)
            throw new DomainException("membership.price.invalid");

        DateOnly end;
        try
        {
            end = start.AddDays(durationDays);
        }
        catch (ArgumentOutOfRangeException)
        {
            throw new DomainException("membership.end_date.invalid");
        }
        if (end <= start)
            throw new DomainException("membership.end_date.invalid");

        return new Membership
        {
            MemberId = memberId,
            PlanId = planId,
            PlanNameSnapshot = planName.Trim(),
            StartDate = start,
            EndDateExclusive = end,
            AgreedPrice = agreedPrice,
            CreatedAt = now.ToUniversalTime()
        };
    }

    public bool IsValidOn(DateOnly date) => CancelledAt is null && StartDate <= date && date < EndDateExclusive && !IsFrozenOn(date);

    public bool Overlaps(DateOnly start, DateOnly exclusiveEnd) => StartDate < exclusiveEnd && start < EndDateExclusive;

    public void Cancel(DateTimeOffset now)
    {
        if (CancelledAt is not null)
            throw new DomainException("membership.already_cancelled");
        CancelledAt = now.ToUniversalTime();
    }
}
