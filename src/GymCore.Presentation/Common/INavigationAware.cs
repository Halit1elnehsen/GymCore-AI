namespace GymCore.Presentation.Common;

internal interface INavigationAware
{
    Task OnNavigatedToAsync(CancellationToken ct);
}
