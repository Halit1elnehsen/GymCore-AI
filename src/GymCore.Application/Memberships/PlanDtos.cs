namespace GymCore.Application.Memberships;

public sealed record PlanInput(string Name, int DurationDays, decimal Price);

public sealed record PlanDto(long Id, string Name, int DurationDays, decimal Price, bool IsActive);
