using Microsoft.Playwright;
using StudySpace.E2ETests.Pages;

namespace StudySpace.E2ETests.Infrastructure;

[Collection("StudySpacePlaywright")]
public abstract class StudySpaceTestBase : IAsyncLifetime
{
    private readonly PlaywrightHostFixture _fixture;
    private readonly bool _tracing = Environment.GetEnvironmentVariable("TRACE") == "1";

    protected IBrowserContext Context { get; private set; } = null!;
    protected IPage Page { get; private set; } = null!;
    protected StudySpacePage Ui { get; private set; } = null!;
    protected string BaseUrl => _fixture.BaseUrl;

    protected StudySpaceTestBase(PlaywrightHostFixture fixture)
    {
        _fixture = fixture;
    }

    public virtual async Task InitializeAsync()
    {
        // reset stored reservations and open an isolated browser context for each test
        _fixture.ClearReservations();

        Context = await _fixture.Browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = new ViewportSize { Width = 1280, Height = 850 }
        });

        Context.SetDefaultTimeout(10_000);
        Assertions.SetDefaultExpectTimeout(5_000);

        if (_tracing)
        {
            await Context.Tracing.StartAsync(new TracingStartOptions
            {
                Screenshots = true,
                Snapshots = true,
                Sources = true
            });
        }

        Page = await Context.NewPageAsync();
        Ui = new StudySpacePage(Page, BaseUrl);
    }

    public virtual async Task DisposeAsync()
    {
        if (_tracing)
        {
            Directory.CreateDirectory("traces");
            await Context.Tracing.StopAsync(new TracingStopOptions
            {
                Path = Path.Combine("traces", $"{GetType().Name}-{DateTime.Now:HHmmss-fff}.zip")
            });
        }

        await Context.CloseAsync();
    }
}
