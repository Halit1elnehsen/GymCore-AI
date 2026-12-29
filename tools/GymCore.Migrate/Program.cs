using System.Diagnostics;
using System.Security.Principal;
using GymCore.Infrastructure;
using GymCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

try
{
    if (!OperatingSystem.IsWindows() || args.Length != 1 || args[0] is not ("gymcore" or "gymcore_demo"))
        throw new InvalidOperationException("Explicit local target required.");
    var database = args[0];
    var key = database == "gymcore" ? "ConnectionStrings__GymCore" : "ConnectionStrings__GymCoreDemo";
    var setting = Environment.GetEnvironmentVariable(key, EnvironmentVariableTarget.User)
        ?? Environment.GetEnvironmentVariable(key) ?? throw new InvalidOperationException();
    var target = new NpgsqlConnectionStringBuilder(setting);
    if (target.Database != database || target.Host is not ("localhost" or "127.0.0.1" or "::1") ||
        !string.IsNullOrWhiteSpace(target.SearchPath) || !string.IsNullOrWhiteSpace(target.Options))
        throw new InvalidOperationException("Unexpected target.");
    await using var connection = new NpgsqlConnection(target.ConnectionString);
    await connection.OpenAsync();
    await using (var identify = new NpgsqlCommand("SELECT current_database() = @name AND current_schema() = 'public'", connection))
    {
        identify.Parameters.AddWithValue("name",database);
        if (await identify.ExecuteScalarAsync() is not true) throw new InvalidOperationException();
    }
    if (database == "gymcore_demo")
        await DependencyInjection.ValidatePreparedDemoAsync(target.ConnectionString,default);

    var services = new ServiceCollection();
    if (database == "gymcore_demo") services.AddGymCoreDemoInfrastructure(target.ConnectionString);
    else services.AddGymCoreInfrastructure(DependencyInjection.ValidateProductionConnectionString(target.ConnectionString));
    await using var provider = services.BuildServiceProvider();
    await using var scope = provider.CreateAsyncScope();
    var db = scope.ServiceProvider.GetRequiredService<GymCoreDbContext>();
    var pending = (await db.Database.GetPendingMigrationsAsync()).ToArray();
    if (pending.Length == 0) { Console.WriteLine(database + ": schema current; no changes."); return 0; }
    if (pending.Length != 1 || !pending[0].EndsWith("_AddMembershipFreezes",StringComparison.Ordinal))
        throw new InvalidOperationException("Only the reviewed additive migration is allowed.");
    var original = await Fingerprint(connection);
    var backupDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GymCore","Backups",DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+"-"+Guid.NewGuid().ToString("N"));
    Directory.CreateDirectory(backupDir);
    var sid = WindowsIdentity.GetCurrent().User!.Value;
    await Execute("icacls.exe", [backupDir,"/inheritance:r","/grant:r","*"+sid+":(OI)(CI)F","/grant:r","*S-1-5-18:(OI)(CI)F"],null);
    var pgBin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),"PostgreSQL","18","bin");
    var backup = Path.Combine(backupDir,database+".dump");
    await Execute(Path.Combine(pgBin,"pg_dump.exe"),
        ["--host",target.Host,"--port",target.Port.ToString(),"--username",target.Username ?? throw new InvalidOperationException(),
         "--dbname",database,"--format=custom","--file",backup,"--no-password"],target.Password);
    if (!File.Exists(backup) || new FileInfo(backup).Length == 0) throw new IOException();
    await Execute(Path.Combine(pgBin,"pg_restore.exe"),["--list",backup],null);
    db.Database.SetCommandTimeout(60);
    await db.Database.MigrateAsync();
    var after = await Fingerprint(connection);
    if (!original.SequenceEqual(after)) throw new InvalidOperationException("Business data changed.");
    Console.WriteLine(database + ": backup verified; additive migration applied; existing business rows unchanged.");
    return 0;
}
catch(Exception ex)
{
    Console.Error.WriteLine("Migration stopped. No credentials are logged. Error type: " + ex.GetType().Name);
    return 1;
}

static async Task Execute(string exe,IEnumerable<string> args,string? password)
{
    var start = new ProcessStartInfo(exe) { UseShellExecute=false, CreateNoWindow=true, RedirectStandardOutput=true,RedirectStandardError=true };
    foreach(var arg in args)start.ArgumentList.Add(arg);
    if(password is not null)start.Environment["PGPASSWORD"]=password;
    using var process=Process.Start(start) ?? throw new IOException();
    var output=process.StandardOutput.ReadToEndAsync();
    var error=process.StandardError.ReadToEndAsync();
    await process.WaitForExitAsync();
    await Task.WhenAll(output,error);
    if(process.ExitCode!=0)throw new IOException("Backup/permissions validation failed.");
}

static async Task<string[]> Fingerprint(NpgsqlConnection connection)
{
    var result = new List<string>();
    await using var transaction = await connection.BeginTransactionAsync();
    await using(var read = new NpgsqlCommand("SET TRANSACTION READ ONLY",connection,transaction)) await read.ExecuteNonQueryAsync();
    foreach(var table in new[]{"members","membership_plans","memberships","payments","check_ins"})
    {
        await using var command=new NpgsqlCommand($"SELECT md5(COALESCE(string_agg(row_to_json(t)::text, E'\n' ORDER BY id),'')) FROM public.{table} t",connection,transaction);
        result.Add((string)(await command.ExecuteScalarAsync())!);
    }
    await transaction.CommitAsync();
    return result.ToArray();
}
