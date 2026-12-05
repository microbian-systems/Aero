using System.Diagnostics;
using System.Globalization;
using AeroDB.Sable;

namespace Aero.TickerQ.SurrealDB.Tests;

internal sealed class DisposableSurrealServer : IAsyncDisposable
{
    private readonly string _name = "aero-tickerq-test-" + Guid.NewGuid().ToString("N");
    private string _endpoint = "";
    private const string User = "scheduler_test";
    private const string Password = "disposable-local-fixture-only";

    internal static async Task<DisposableSurrealServer> StartAsync(CancellationToken ct)
    {
        var server = new DisposableSurrealServer();
        try
        {
            await DockerAsync(ct, "run", "-d", "--rm", "--name", server._name,
                "--label", "aero.test=tickerq", "-p", "127.0.0.1::8000",
                "surrealdb/surrealdb:v3.2.4", "start", "--user", User, "--pass", Password, "memory");
            var binding = (await DockerAsync(ct, "port", server._name, "8000/tcp")).Trim();
            var port = int.Parse(binding[(binding.LastIndexOf(':') + 1)..], CultureInfo.InvariantCulture);
            var healthEndpoint = $"http://127.0.0.1:{port}/health";
            server._endpoint = $"ws://127.0.0.1:{port}/rpc";
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(2) };
            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(ct);
            deadline.CancelAfter(TimeSpan.FromSeconds(30));
            while (true)
            {
                deadline.Token.ThrowIfCancellationRequested();
                try
                {
                    using var response = await http.GetAsync(healthEndpoint, deadline.Token);
                    if (response.IsSuccessStatusCode) return server;
                }
                catch (HttpRequestException) { }
                await Task.Delay(100, deadline.Token);
            }
        }
        catch
        {
            await server.DisposeAsync();
            throw;
        }
    }

    internal async Task<IDocumentStore> OpenAsync(string scope, CancellationToken ct)
    {
        // All scope names are test-owned constants, never caller-provided SQL.
        if (scope.Length == 0 || scope.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_'))
            throw new ArgumentException("Invalid fixture scope.", nameof(scope));
        await using (var bootstrap = Documents.For(options =>
        {
            options.Endpoint = _endpoint;
            options.Namespace = "fixture_bootstrap";
            options.Database = "main";
            options.Username = User;
            options.Password = Password;
        }))
        {
            await bootstrap.InitializeAsync(ct);
            await using var session = await bootstrap.LightweightSessionAsync(ct);
            await session.ExecuteSqlAsync($"DEFINE NAMESPACE IF NOT EXISTS `{scope}`; USE NS `{scope}`; DEFINE DATABASE IF NOT EXISTS jobs;", null, ct);
        }
        var store = Documents.For(options =>
        {
            options.Endpoint = _endpoint;
            options.Namespace = scope;
            options.Database = "jobs";
            options.Username = User;
            options.Password = Password;
            TickerQSurrealSchema.Configure(options);
        });
        try
        {
            await store.InitializeAsync(ct);
            return store;
        }
        catch
        {
            await store.DisposeAsync();
            throw;
        }
    }

    private static async Task<string> DockerAsync(CancellationToken ct, params string[] arguments)
    {
        var info = new ProcessStartInfo("docker")
        {
            UseShellExecute = false, RedirectStandardOutput = true,
            RedirectStandardError = true, CreateNoWindow = true
        };
        foreach (var argument in arguments) info.ArgumentList.Add(argument);
        using var process = Process.Start(info) ?? throw new InvalidOperationException("Cannot start test Docker process.");
        var output = process.StandardOutput.ReadToEndAsync(ct);
        var error = process.StandardError.ReadToEndAsync(ct);
        try { await process.WaitForExitAsync(ct); }
        catch
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            throw;
        }
        var result = await output;
        var diagnostic = await error;
        if (process.ExitCode != 0)
            throw new InvalidOperationException($"Disposable Docker fixture failed: {diagnostic}");
        return result;
    }

    public async ValueTask DisposeAsync()
    {
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await DockerAsync(deadline.Token, "rm", "-f", _name);
    }
}
