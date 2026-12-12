namespace GymCore.Application.Memberships;

public sealed record MembershipDto(
    long Id,
    long MemberId,
    long PlanId,
    string MemberName,
    string PlanName,
    DateOnly StartDate,
    DateOnly EndDateExclusive,
    decimal AgreedPrice,
    decimal Balance,
    string Status)
{
    public DateOnly LastValidDay => EndDateExclusive.AddDays(-1);
}
