namespace GymCore.Application.Abstractions;

public sealed record DemoSeedState(string DatabaseName, long Members, long Plans, long Memberships, long Payments, long Visits)
{
    public bool IsEmpty => Members == 0 && Plans == 0 && Memberships == 0 && Payments == 0 && Visits == 0;
}

public interface IDemoSeedQuery
{
    Task<DemoSeedState> GetStateAsync(CancellationToken ct);
}
