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

    public bool IsValidOn(DateOnly date) => CancelledAt is null && StartDate <= date && date < EndDateExclusive;

    public bool Overlaps(DateOnly start, DateOnly exclusiveEnd) => StartDate < exclusiveEnd && start < EndDateExclusive;

    public void Cancel(DateTimeOffset now)
    {
        if (CancelledAt is not null)
            throw new DomainException("membership.already_cancelled");
        CancelledAt = now.ToUniversalTime();
    }
}
