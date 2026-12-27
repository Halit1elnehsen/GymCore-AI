using GymCore.Application.Attendance;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Application.Dashboard;
using GymCore.Application.Analytics;
using GymCore.Application.Demo;
using GymCore.Infrastructure;
using GymCore.Presentation.Common;

using Microsoft.Extensions.DependencyInjection;
using System.Globalization;

namespace GymCore.Presentation;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var demo = args is ["--demo"];
        if (!demo && args.Any(arg => arg.StartsWith("--demo", StringComparison.OrdinalIgnoreCase)))
            return 2;
        if (!demo && args.Length != 0) return 2;
        var culture = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        System.Windows.Forms.Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        System.Windows.Forms.Application.ThreadException += (_, e) => ShowUnhandledUiError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception ex)
                ShowUnhandledUiError(ex);
        };
        ApplicationConfiguration.Initialize();

        const string demoKey = "ConnectionStrings__GymCoreDemo";
        var connectionString = demo
            ? Environment.GetEnvironmentVariable(demoKey) ?? Environment.GetEnvironmentVariable(demoKey, EnvironmentVariableTarget.User)
            : Environment.GetEnvironmentVariable("ConnectionStrings__GymCore") ?? Environment.GetEnvironmentVariable("ConnectionStrings__GymCore", EnvironmentVariableTarget.User);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            MessageBox.Show(
                demo ? "Demo bağlantısı eksik. Gerçek veriler açılmadı." : UiText.Get("Program.MissingConnection"),
                UiText.Get("Program.ConfigTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 2;
        }

        string validatedConnectionString;
        try
        {
            validatedConnectionString = demo
                ? DependencyInjection.ValidatePreparedDemoAsync(connectionString, CancellationToken.None).GetAwaiter().GetResult()
                : DependencyInjection.ValidateProductionConnectionString(connectionString);
        }
        catch (Exception) when (demo)
        {
            MessageBox.Show("Hazırlanmış yerel demo doğrulanamadı. Gerçek veriler açılmadı.");
            return 2;
        }
        catch (InvalidOperationException)
        {
            MessageBox.Show(
                UiText.Get("Program.InvalidDatabase"),
                UiText.Get("Program.ConfigTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 2;
        }
        catch (ArgumentException)
        {
            MessageBox.Show(
                UiText.Get("Program.InvalidConnection"),
                UiText.Get("Program.ConfigTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 2;
        }

        try
        {
            Environment.SetEnvironmentVariable("GEMINI_API_KEY", Environment.GetEnvironmentVariable("GEMINI_API_KEY") ?? Environment.GetEnvironmentVariable("GEMINI_API_KEY", EnvironmentVariableTarget.User));
            var collection = new ServiceCollection();
            var services = (demo ? collection.AddGymCoreDemoInfrastructure(validatedConnectionString)
                : collection.AddGymCoreInfrastructure(validatedConnectionString))
                .AddScoped<MemberService>()
                .AddScoped<PlanService>()
                .AddScoped<MembershipService>()
                .AddScoped<PaymentService>()
                .AddScoped<AttendanceService>()
                .AddScoped<DashboardService>()
                .AddScoped<BusinessAnalysisService>()
                .AddScoped<DemoSeeder>();
            using var provider = services
                .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            System.Windows.Forms.Application.Run(new MainForm(provider.GetRequiredService<IServiceScopeFactory>(), demo));
            return 0;
        }
        catch (ArgumentException)
        {
            MessageBox.Show(
                UiText.Get("Program.InvalidConnection"),
                UiText.Get("Program.ConfigTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 2;
        }
        catch (Exception)
        {
            MessageBox.Show(UiText.Get("Program.StartupError"),
                UiText.Get("Program.ConfigTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 3;
        }
    }

    private static void ShowUnhandledUiError(Exception exception)
    {
        if (exception is OperationCanceledException)
            return;

        try
        {
            MessageBox.Show(
                UiText.Get("Common.GenericError"),
                UiText.Get("App.Name"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }
        catch
        {
            // Avoid secondary failures during unhandled exception reporting.
        }
    }
}
