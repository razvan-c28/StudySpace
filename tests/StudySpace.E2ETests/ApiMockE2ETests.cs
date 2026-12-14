using StudySpace.E2ETests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace StudySpace.E2ETests;

public class ApiMockE2ETests : StudySpaceTestBase
{
    public ApiMockE2ETests(PlaywrightHostFixture fixture) : base(fixture) { }

    [Fact]
    public async Task ReservationsEndpointReturns500_ShowsErrorBanner()
    {
        // intercept API request and return HTTP 500 to test frontend error handling
        await Page.RouteAsync("**/api/reservations*", route => route.FulfillAsync(new()
        {
            Status = 500,
            ContentType = "application/json",
            Body = "{\"error\":\"Server error\"}"
        }));

        await Ui.OpenAsync();

        await Expect(Ui.ListStatus).ToBeVisibleAsync();
        await Expect(Ui.ListStatus).ToHaveTextAsync("Unable to load sessions. Please try again later.");
    }

    [Fact]
    public async Task SlowReservationsEndpoint_ShowsLoadingMessageFirst()
    {
        // delay mocked server response so we can check the loading indicator
        await Page.RouteAsync("**/api/reservations*", async route =>
        {
            await Task.Delay(800);
            await route.FulfillAsync(new()
            {
                Status = 200,
                ContentType = "application/json",
                Body = "[]"
            });
        });

        await Page.GotoAsync(BaseUrl);

        await Expect(Ui.ListStatus).ToHaveTextAsync("Loading scheduled sessions...");
        await Expect(Ui.ReservationsCount).ToHaveTextAsync("0 sessions");
    }
}
