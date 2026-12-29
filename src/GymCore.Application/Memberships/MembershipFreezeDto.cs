namespace GymCore.Application.Memberships;
public sealed record MembershipFreezeDto(DateOnly StartDate, DateOnly EndDateExclusive, string Reason, DateOnly? ReleasedOn, int ExtensionDays);
