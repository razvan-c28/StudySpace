using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Playwright;
using StudySpace.Core.Interfaces;

namespace StudySpace.E2ETests.Infrastructure;

// starts StudySpace.Web and one shared browser once for all E2E tests
public class PlaywrightHostFixture : IAsyncLifetime
{
    private WebApplication _app = null!;
    public string BaseUrl { get; private set; } = null!;
    public IPlaywright Playwright { get; private set; } = null!;
    public IBrowser Browser { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        // grab a free loopback port so tests never conflict with other local apps
        int port = FindFreePort();
        BaseUrl = $"http://127.0.0.1:{port}";

        var webRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
        _app = StudySpaceAppHost.BuildApp(["--urls", BaseUrl, "--environment", "Testing"], webRoot);
        await _app.StartAsync();

        // allows switching browser engines with BROWSER=chromium or BROWSER=firefox
        var browserName = (Environment.GetEnvironmentVariable("BROWSER") ?? "chromium").ToLowerInvariant();
        var exitCode = Microsoft.Playwright.Program.Main(["install", browserName]);
        if (exitCode != 0)
            throw new InvalidOperationException($"Playwright browser install failed for '{browserName}' (exit code {exitCode}).");

        Playwright = await Microsoft.Playwright.Playwright.CreateAsync();

        var options = new BrowserTypeLaunchOptions
        {
            Headless = Environment.GetEnvironmentVariable("HEADED") != "1",
            SlowMo = float.TryParse(Environment.GetEnvironmentVariable("SLOWMO"), out var slowMo) ? slowMo : 0
        };

        IBrowserType engine = browserName switch
        {
            "firefox" => Playwright.Firefox,
            "webkit" => Playwright.Webkit,
            _ => Playwright.Chromium
        };

        Browser = await engine.LaunchAsync(options);
    }

    public void ClearReservations()
    {
        var repo = _app.Services.GetRequiredService<IReservationRepository>();
        repo.Clear();
    }

    public async Task DisposeAsync()
    {
        if (Browser is not null) await Browser.CloseAsync();
        Playwright?.Dispose();
        if (_app is not null) await _app.DisposeAsync();
    }

    // bind to port 0 briefly so the OS returns a free port number
    private static int FindFreePort()
    {
        using var socket = new TcpListener(IPAddress.Loopback, 0);
        socket.Start();
        return ((IPEndPoint)socket.LocalEndpoint).Port;
    }
}

[CollectionDefinition("StudySpacePlaywright")]
public class StudySpacePlaywrightCollection : ICollectionFixture<PlaywrightHostFixture>
{
}
