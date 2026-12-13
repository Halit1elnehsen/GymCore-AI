using DevExpress.XtraEditors;
using GymCore.Application.Attendance;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Application.Dashboard;
using GymCore.Application.Analytics;
using GymCore.Application.Demo;
using GymCore.Infrastructure;
using GymCore.Presentation.Common;
using GymCore.Presentation.Theme;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System.Globalization;

namespace GymCore.Presentation;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        var seedRequested = args.Contains("--seed-demo", StringComparer.Ordinal);
        var seedConfirmed = args.Contains("--confirm-demo-only-data", StringComparer.Ordinal);
        if (seedConfirmed && !seedRequested || seedRequested && !seedConfirmed)
        {
            XtraMessageBox.Show("Örnek veri için --seed-demo ve --confirm-demo-only-data birlikte gereklidir.", "GymCore AI yapılandırması", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 2;
        }
        var culture = CultureInfo.GetCultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        ApplicationConfiguration.Initialize();
        ThemeManager.Initialize();

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__GymCore");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            XtraMessageBox.Show(
                UiText.Get("Program.MissingConnection"),
                UiText.Get("Program.ConfigTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 2;
        }

        try
        {
            var connection = new NpgsqlConnectionStringBuilder(connectionString);
            if (!string.Equals(connection.Database, "gymcore", StringComparison.Ordinal))
            {
                XtraMessageBox.Show(
                    UiText.Get("Program.InvalidDatabase"),
                    UiText.Get("Program.ConfigTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return 2;
            }

            var services = new ServiceCollection()
                .AddGymCoreInfrastructure(connection.ConnectionString)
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
            if (seedRequested)
            {
                using var scope = provider.CreateScope();
                var result = scope.ServiceProvider.GetRequiredService<DemoSeeder>()
                    .SeedAsync(connection.Database ?? string.Empty, seedConfirmed, CancellationToken.None).GetAwaiter().GetResult();
                XtraMessageBox.Show($"Örnek senaryo eklendi: {result.Members} üye, {result.Plans} paket, {result.Memberships} üyelik, {result.Payments} ödeme, {result.Visits} ziyaret.", "GymCore AI", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return 0;
            }
            System.Windows.Forms.Application.Run(new MainForm(provider.GetRequiredService<IServiceScopeFactory>()));
            return 0;
        }
        catch (ArgumentException)
        {
            XtraMessageBox.Show(
                UiText.Get("Program.InvalidConnection"),
                UiText.Get("Program.ConfigTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return 2;
        }
        catch (InvalidOperationException exception)
        {
            XtraMessageBox.Show(exception.Message, "GymCore AI — örnek veri", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 3;
        }
    }
}
