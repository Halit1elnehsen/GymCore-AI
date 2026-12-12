using DevExpress.XtraEditors;
using GymCore.Application.Attendance;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace GymCore.Presentation;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__GymCore");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            XtraMessageBox.Show(
                "ConnectionStrings__GymCore ortam değişkeni ayarlı değil.",
                "GymCore AI yapılandırması",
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
                    "Uygulama yalnızca gymcore veritabanına bağlanabilir.",
                    "GymCore AI yapılandırması",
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
                .AddScoped<AttendanceService>();
            using var provider = services
                .BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
            System.Windows.Forms.Application.Run(new MainForm(provider.GetRequiredService<IServiceScopeFactory>()));
        }
        catch (ArgumentException)
        {
            XtraMessageBox.Show(
                "Veritabanı bağlantı ayarı geçersiz. Bağlantı değerlerini kontrol edin.",
                "GymCore AI yapılandırması",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
