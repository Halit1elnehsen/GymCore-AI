namespace GymCore.Presentation.Common;

internal static class ApplicationBranding
{
    private const string IconResourceName = "GymCore.Presentation.Resources.GymCore-AI.ico";

    public static void Apply(Form form)
    {
        using var stream = typeof(ApplicationBranding).Assembly.GetManifestResourceStream(IconResourceName)
            ?? throw new InvalidOperationException("GymCore application icon resource is missing.");
        using var source = new Icon(stream);
        var icon = (Icon)source.Clone();
        form.Icon = icon;
        form.ShowIcon = true;
        form.Disposed += (_, _) => icon.Dispose();
    }
}
