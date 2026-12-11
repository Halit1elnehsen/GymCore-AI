using GymCore.Domain.Common;

namespace GymCore.Domain.Memberships;

public sealed class MembershipPlan
{
    private MembershipPlan() { }

    public long Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public int DurationDays { get; private set; }
    public decimal Price { get; private set; }
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    public static MembershipPlan Create(string name, int durationDays, decimal price, DateTimeOffset now)
    {
        Validate(name, durationDays, price);
        return new MembershipPlan
        {
            Name = name.Trim(),
            DurationDays = durationDays,
            Price = price,
            IsActive = true,
            CreatedAt = now.ToUniversalTime()
        };
    }

    public void Update(string name, int durationDays, decimal price)
    {
        Validate(name, durationDays, price);
        Name = name.Trim();
        DurationDays = durationDays;
        Price = price;
    }

    public void Deactivate() => IsActive = false;

    private static void Validate(string? name, int durationDays, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Trim().Length > 80)
            throw new DomainException("plan.name.invalid");
        if (durationDays is < 1 or > 3650)
            throw new DomainException("plan.duration.invalid");
        if (price < 0 || price > 9_999_999_999.99m || decimal.Round(price, 2) != price)
            throw new DomainException("plan.price.invalid");
    }
}
