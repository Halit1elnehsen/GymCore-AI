using GymCore.Application.Abstractions;
using GymCore.Application.Analytics;
using GymCore.Application.Attendance;
using GymCore.Application.Dashboard;
using GymCore.Application.Demo;
using GymCore.Application.Members;
using GymCore.Application.Memberships;
using GymCore.Application.Payments;
using GymCore.Application.Reports;
using GymCore.Infrastructure;
using GymCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using System.Text.Json;

const string demoSetting = "ConnectionStrings__GymCoreDemo";
if (args.Length == 0 || args[0] is not ("prepare" or "status" or "pdf" or "ai") ||
    (args[0] == "pdf" && args.Length != 2) ||
    (args[0] == "prepare" && (args.Length > 2 || args.Length == 2 && args[1] != "--save-user-setting")) ||
    (args[0] is "status" or "ai" && args.Length != 1))
{
    Console.Error.WriteLine("Sentetik DEMO hazırlığı: prepare [--save-user-setting] | status | pdf <yeni-dosya.pdf> | ai. GUI uygulaması değildir.");
    return 2;
}
try
{
    var setting = ReadSetting(demoSetting);
    if (string.IsNullOrWhiteSpace(setting) && args[0] == "prepare")
    {
        var local = ReadSetting("ConnectionStrings__GymCore")
            ?? throw new InvalidOperationException("Yerel bağlantı ayarı eksik.");
        var source = new NpgsqlConnectionStringBuilder(DependencyInjection.ValidateProductionConnectionString(local));
        if (source.Host is not ("localhost" or "127.0.0.1" or "::1"))
            throw new InvalidOperationException("Demo otomatik hazırlığı yalnız yerel sunucuya izin verir.");
        source.Database = PresentationDemoPolicy.DatabaseName;
        setting = source.ConnectionString;
    }
    if (string.IsNullOrWhiteSpace(setting)) throw new InvalidOperationException("Demo bağlantı ayarı eksik.");
    var target = new NpgsqlConnectionStringBuilder(setting);
    if (target.Database != PresentationDemoPolicy.DatabaseName || !string.IsNullOrWhiteSpace(target.SearchPath))
        throw new InvalidOperationException("Demo aracı yalnız gymcore_demo.public hedefini kullanır.");
    if (args[0] == "prepare") await PrepareDatabaseAsync(target);
    else await DependencyInjection.ValidatePreparedDemoAsync(target.ConnectionString, CancellationToken.None);
    await using var provider = new ServiceCollection()
        .AddGymCoreDemoInfrastructure(target.ConnectionString)
        .AddScoped<PresentationDemoSeeder>().AddScoped<MemberService>().AddScoped<PlanService>()
        .AddScoped<MembershipService>().AddScoped<PaymentService>().AddScoped<AttendanceService>()
        .AddScoped<DashboardService>().AddScoped<BusinessAnalysisService>()
        .BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    if (args[0] == "prepare")
    {
        await using var seedScope = provider.CreateAsyncScope();
        var db = seedScope.ServiceProvider.GetRequiredService<GymCoreDbContext>();
        await ValidateExistingSchemaAsync(db);
        await db.Database.MigrateAsync();
        var result = await seedScope.ServiceProvider.GetRequiredService<PresentationDemoSeeder>()
            .SeedAsync(PresentationDemoPolicy.DatabaseName, true, CancellationToken.None);
        Console.WriteLine(JsonSerializer.Serialize(new { Mode = "SENTETİK DEMO", result.Created, result.State }));
        if (args.Contains("--save-user-setting", StringComparer.Ordinal))
        {
            if (!OperatingSystem.IsWindows()) throw new InvalidOperationException("Kullanıcı ayarı bu araçta Windows içindir.");
            Environment.SetEnvironmentVariable(demoSetting, target.ConnectionString, EnvironmentVariableTarget.User);
            Console.WriteLine("Demo bağlantı ayarı Windows kullanıcı kapsamında kaydedildi; değer yazdırılmadı.");
        }
    }
    await using var scope = provider.CreateAsyncScope();
    var context = scope.ServiceProvider.GetRequiredService<GymCoreDbContext>();
    await using var transaction = await context.Database.BeginTransactionAsync();
    await context.Database.ExecuteSqlRawAsync("SET TRANSACTION READ ONLY");
    var clock = scope.ServiceProvider.GetRequiredService<IClock>();
    if (args[0] is "prepare" or "status")
    {
        var data = await scope.ServiceProvider.GetRequiredService<DashboardService>().GetAsync(CancellationToken.None);
        Console.WriteLine(JsonSerializer.Serialize(new { Mode = "SENTETİK DEMO", Database = PresentationDemoPolicy.DatabaseName,
            data.ActiveMemberCount, data.ExpiringCount, data.MonthlyCollections, data.TodayVisits,
            WeeklyVisits = data.WeeklyVisits.Sum(d => d.Count), GuiDemoVerified = false }));
    }
    else if (args[0] == "pdf")
    {
        var bytes = await scope.ServiceProvider.GetRequiredService<GymReportService>()
            .GenerateSummaryPdfAsync(clock.Today.AddDays(-29), clock.Today, CancellationToken.None);
        await using var file = new FileStream(Path.GetFullPath(args[1]), FileMode.CreateNew, FileAccess.Write);
        await file.WriteAsync(bytes);
        Console.WriteLine(JsonSerializer.Serialize(new { Mode = "SENTETİK DEMO", PdfBytes = bytes.Length, UiButtonVerified = false }));
    }
    else
    {
        var apiKey = ReadSetting("GEMINI_API_KEY");
        if (string.IsNullOrWhiteSpace(apiKey)) throw new InvalidOperationException("Gemini yerel ayarı eksik.");
        Environment.SetEnvironmentVariable("GEMINI_API_KEY", apiKey);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(40));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var result = await scope.ServiceProvider.GetRequiredService<BusinessAnalysisService>()
            .AnalyzeAsync(clock.Today.AddDays(-29), clock.Today, timeout.Token);
        Console.WriteLine(JsonSerializer.Serialize(new { Mode = "SENTETİK DEMO", AiResult = "REAL RESPONSE VALIDATED",
            SummaryCharacters = result.Summary.Length, Findings = result.Findings.Count,
            Recommendations = result.Recommendations.Count, ElapsedMs = watch.ElapsedMilliseconds, UiVerified = false }));
    }
    await transaction.CommitAsync();
    return 0;
}
catch (Exception error)
{
    Console.Error.WriteLine(JsonSerializer.Serialize(new { Error = "Demo hazırlığı tamamlanamadı; korunan veritabanlarına yönlendirme yapılmaz.",
        Kind = error.GetType().Name, SqlState = (error as PostgresException)?.SqlState }));
    return 1;
}

static string? ReadSetting(string name) => Environment.GetEnvironmentVariable(name)
    ?? (OperatingSystem.IsWindows() ? Environment.GetEnvironmentVariable(name, EnvironmentVariableTarget.User) : null);

static async Task PrepareDatabaseAsync(NpgsqlConnectionStringBuilder target)
{
    if (target.Database != PresentationDemoPolicy.DatabaseName || target.Host is not ("localhost" or "127.0.0.1" or "::1"))
        throw new InvalidOperationException("Yerel demo hedefi doğrulanamadı.");
    var admin = new NpgsqlConnectionStringBuilder(target.ConnectionString) { Database = "postgres", Pooling = false };
    await using var connection = new NpgsqlConnection(admin.ConnectionString);
    await connection.OpenAsync();
    await using var exists = new NpgsqlCommand("SELECT EXISTS(SELECT 1 FROM pg_database WHERE datname = @name)", connection);
    exists.Parameters.AddWithValue("name", PresentationDemoPolicy.DatabaseName);
    if (!(bool)(await exists.ExecuteScalarAsync())!)
    {
        try
        {
            await using var create = new NpgsqlCommand("CREATE DATABASE gymcore_demo TEMPLATE template0 ENCODING 'UTF8' LOCALE_PROVIDER icu ICU_LOCALE 'tr-TR'", connection);
            await create.ExecuteNonQueryAsync();
        }
        catch (PostgresException error) when (error.SqlState == PostgresErrorCodes.DuplicateDatabase) { }
    }
    await using var verify = new NpgsqlCommand("SELECT pg_encoding_to_char(encoding), datlocprovider::text, datlocale FROM pg_database WHERE datname = @name", connection);
    verify.Parameters.AddWithValue("name", PresentationDemoPolicy.DatabaseName);
    await using var rows = await verify.ExecuteReaderAsync();
    if (!await rows.ReadAsync() || rows.GetString(0) != "UTF8" || rows.GetString(1) != "i" || rows.GetString(2) != "tr-TR")
        throw new InvalidOperationException("Demo veritabanının kodlama/ICU ayarı beklenenden farklı; değiştirilmedi.");
}

static async Task ValidateExistingSchemaAsync(GymCoreDbContext db)
{
    await db.Database.OpenConnectionAsync();
    await using var command = db.Database.GetDbConnection().CreateCommand();
    command.CommandText = "SELECT tablename FROM pg_tables WHERE schemaname = 'public'";
    var tables = new List<string>();
    await using (var rows = await command.ExecuteReaderAsync())
        while (await rows.ReadAsync()) tables.Add(rows.GetString(0));
    string[] business = ["members", "membership_plans", "memberships", "payments", "check_ins", "membership_freezes"];
    if (tables.Any(name => !business.Contains(name, StringComparer.Ordinal) && name != "__EFMigrationsHistory"))
        throw new InvalidOperationException("Demo şemasında beklenmeyen tablolar var; değiştirilmedi.");
    command.CommandText = "SELECT COALESCE(obj_description(oid, 'pg_namespace'), '') FROM pg_namespace WHERE nspname = 'public'";
    var marker = (string)(await command.ExecuteScalarAsync())!;
    if (marker == PresentationDemoPolicy.SeedVersion) return;
    foreach (var table in business.Where(tables.Contains))
    {
        // Table identifiers are exclusively from the fixed allowlist above.
        command.CommandText = $"SELECT EXISTS(SELECT 1 FROM {table})";
        if ((bool)(await command.ExecuteScalarAsync())!)
            throw new InvalidOperationException("Dolu ve işaretsiz demo şeması korunuyor; değiştirilmedi.");
    }
}
