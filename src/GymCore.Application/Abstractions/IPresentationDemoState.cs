namespace GymCore.Application.Abstractions;

public sealed record PresentationDemoState(DemoSeedState Tables, string? SeedVersion);

public interface IPresentationDemoState
{
    Task<PresentationDemoState> AcquireAsync(CancellationToken ct);
    Task MarkInitializedAsync(CancellationToken ct);
}
