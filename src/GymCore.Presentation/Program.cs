using DevExpress.XtraEditors;
using GymCore.Application.Attendance;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Application.Dashboard;
using GymCore.Application.Analytics;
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
    private static void Main()
    {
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
            return;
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
                return;
            }

            var services = new ServiceCollection()
                .AddGymCoreInfrastructure(connection.ConnectionString)
                .AddScoped<MemberService>()
                .AddScoped<PlanService>()
                .AddScoped<MembershipService>()
                .AddScoped<PaymentService>()
                .AddScoped<AttendanceService>()
                .AddScoped<DashboardService>()
                .AddScoped<BusinessAnalysisService>();
            using var provider = services
                .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            System.Windows.Forms.Application.Run(new MainForm(provider.GetRequiredService<IServiceScopeFactory>()));
        }
        catch (ArgumentException)
        {
            XtraMessageBox.Show(
                UiText.Get("Program.InvalidConnection"),
                UiText.Get("Program.ConfigTitle"),
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
