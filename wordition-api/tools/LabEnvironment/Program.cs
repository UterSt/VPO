using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;
using Npgsql;

// This launcher consumes the configured setting without displaying it.
// It never migrates or populates the database named in that setting.
var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
var cleanupOnly = args.Contains("--cleanup");
var sessionPath = Path.GetFullPath(args.FirstOrDefault(a => !a.StartsWith("--")) ?? Path.Combine(root, "TestResults/lab45-session"));
Directory.CreateDirectory(sessionPath);
var database = "wordition_lab45_" + Guid.NewGuid().ToString("N");
var setting = Environment.GetEnvironmentVariable("WORDITION_TEST_POSTGRES");
if (string.IsNullOrWhiteSpace(setting))
    throw new InvalidOperationException("Set WORDITION_TEST_POSTGRES in the terminal starting this launcher. User Secrets are never read by this launcher.");
var adminBuilder = new NpgsqlConnectionStringBuilder(setting) { Database = "postgres", Pooling = false };
await using var admin = new NpgsqlConnection(adminBuilder.ConnectionString);
try { await admin.OpenAsync(); }
catch (Exception error) { throw new InvalidOperationException($"PostgreSQL is unavailable ({error.GetType().Name}); credentials are not displayed."); }
if (cleanupOnly)
{
    var owned = new List<string>();
    await using (var query = new NpgsqlCommand("SELECT datname FROM pg_database WHERE left(datname, 16) = 'wordition_lab45_'", admin))
    await using (var reader = await query.ExecuteReaderAsync())
        while (await reader.ReadAsync()) owned.Add(reader.GetString(0));
    foreach (var name in owned)
    {
        if (name.Length != 48 || !Guid.TryParseExact(name[16..], "N", out _))
            throw new InvalidOperationException("Unexpected lab database name; cleanup refused.");
        await using var drop = new NpgsqlCommand($"DROP DATABASE \"{name}\" WITH (FORCE)", admin);
        await drop.ExecuteNonQueryAsync();
        Console.WriteLine("Removed owned lab database: " + name);
    }
    return;
}
using var cancel = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cancel.Cancel(); };
using var fixture = new HttpListener();
fixture.Prefixes.Add("http://127.0.0.1:5100/");
fixture.Start();
// Bind the fixture first so a port collision cannot leave a newly created DB.
await using (var command = new NpgsqlCommand($"CREATE DATABASE \"{database}\"", admin))
    await command.ExecuteNonQueryAsync();
File.Delete(Path.Combine(sessionPath, "stop"));
var fixtureTask = Task.Run(async () =>
{
    while (!cancel.IsCancellationRequested)
    {
        HttpListenerContext context;
        try { context = await fixture.GetContextAsync().WaitAsync(cancel.Token); }
        catch (OperationCanceledException) { break; }
        var word = context.Request.QueryString["q"] ?? "";
        context.Response.StatusCode = word == "provider-failure" ? 500 : 200;
        context.Response.ContentType = "application/json; charset=utf-8";
        var body = word == "provider-failure" ? "{}" : JsonSerializer.Serialize(new
        {
            responseData = new { translatedText = word == "hello" ? "привет" : "перевод" }, responseStatus = 200
        });
        await context.Response.OutputStream.WriteAsync(Encoding.UTF8.GetBytes(body));
        context.Response.Close();
    }
});
using var log = new StreamWriter(Path.Combine(sessionPath, "api.log"), append: false) { AutoFlush = true };
var logLock = new object();
var start = new ProcessStartInfo("dotnet")
{
    WorkingDirectory = Path.Combine(root, "src/Wordition.API"),
    UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
};
start.ArgumentList.Add(Path.Combine(root, "src/Wordition.API/bin/Debug/net10.0/Wordition.API.dll"));
start.Environment["ConnectionStrings__DefaultConnection"] = new NpgsqlConnectionStringBuilder(adminBuilder.ConnectionString) { Database = database, Pooling = true, MaxPoolSize = 100 }.ConnectionString;
start.Environment["Jwt__Key"] = "isolated-lab-only-key-" + Guid.NewGuid().ToString("N");
start.Environment["Jwt__Issuer"] = "wordition-labs";
start.Environment["Jwt__Audience"] = "wordition-labs";
// Production avoids ASP.NET's automatic Development User Secrets loading.
start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
start.Environment["ASPNETCORE_URLS"] = "http://127.0.0.1:5099";
start.Environment["Translator__BaseAddress"] = "http://127.0.0.1:5100";
start.Environment["Logging__LogLevel__Microsoft.EntityFrameworkCore.Database.Command"] = "Warning";
using var api = new Process { StartInfo = start };
api.OutputDataReceived += (_, e) => { if (e.Data is not null) lock (logLock) log.WriteLine(e.Data); };
api.ErrorDataReceived += (_, e) => { if (e.Data is not null) lock (logLock) log.WriteLine(e.Data); };
try
{
    api.Start(); api.BeginOutputReadLine(); api.BeginErrorReadLine();
    using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
    var ready = false;
    for (var attempt = 0; attempt < 60 && !api.HasExited; attempt++)
    {
        try { ready = (await http.GetAsync("http://127.0.0.1:5099/api/v1/decks")).StatusCode == HttpStatusCode.Unauthorized; }
        catch (HttpRequestException) { }
        catch (TaskCanceledException) { }
        if (ready) break;
        await Task.Delay(500, cancel.Token);
    }
    if (!ready) throw new InvalidOperationException("API did not become ready; inspect the isolated API log.");
    await File.WriteAllTextAsync(Path.Combine(sessionPath, "session.json"), JsonSerializer.Serialize(new
    {
        baseUrl = "http://127.0.0.1:5099", fixtureUrl = "http://127.0.0.1:5100", database,
        apiPid = api.Id, launcherPid = Environment.ProcessId, started = DateTimeOffset.UtcNow,
        translator = "local deterministic HTTP fixture; not live MyMemory"
    }, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine("READY: isolated API http://127.0.0.1:5099; stop by creating TestResults/lab45-session/stop.");
    while (!cancel.IsCancellationRequested && !api.HasExited && !File.Exists(Path.Combine(sessionPath, "stop")))
        await Task.Delay(250, cancel.Token);
}
finally
{
    cancel.Cancel(); fixture.Stop();
    if (!api.HasExited) { api.Kill(entireProcessTree: true); await api.WaitForExitAsync(); }
    try { await fixtureTask; } catch (HttpListenerException) { } catch (ObjectDisposedException) { }
    if (!database.StartsWith("wordition_lab45_") || database.Length != 48)
        throw new InvalidOperationException("Refusing to clean an unexpected database name.");
    await using var cleanup = new NpgsqlCommand($"DROP DATABASE \"{database}\" WITH (FORCE)", admin);
    await cleanup.ExecuteNonQueryAsync();
    await File.WriteAllTextAsync(Path.Combine(sessionPath, "cleanup.json"), JsonSerializer.Serialize(new { database, removed = true, stopped = DateTimeOffset.UtcNow }));
}
