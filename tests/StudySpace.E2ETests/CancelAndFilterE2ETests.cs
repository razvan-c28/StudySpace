using Microsoft.Playwright;
using StudySpace.E2ETests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace StudySpace.E2ETests;

public class CancelAndFilterE2ETests : StudySpaceTestBase
{
    public CancelAndFilterE2ETests(PlaywrightHostFixture fixture) : base(fixture) { }

    [Fact]
    public async Task CancelSession_DismissDialog_KeepsReservationActive()
    {
        await Ui.OpenAsync();
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(5));
        await Ui.BookSessionAsync(1, "Mihai Pop", "mihai@uni.ro", date, 10, 12, 1);
        await Expect(Ui.ReservationCards).ToHaveCountAsync(1);

        // inspect confirm dialog and click Cancel (Dismiss)
        string? dialogType = null;
        string? dialogText = null;
        Page.Dialog += async (_, dialog) =>
        {
            dialogType = dialog.Type;
            dialogText = dialog.Message;
            await dialog.DismissAsync();
        };

        await Ui.ReservationCards.First.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();

        Assert.Equal(DialogType.Confirm, dialogType);
        Assert.Contains("Cancel study session", dialogText);
        await Expect(Ui.ReservationCards.First).ToContainTextAsync("Active");
    }

    [Fact]
    public async Task CancelSession_AcceptDialog_UpdatesOverviewAndStatusFilter()
    {
        await Ui.OpenAsync();
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(5));

        await Ui.BookSessionAsync(1, "Mihai Pop", "mihai@uni.ro", date, 10, 12, 1);
        await Ui.BookSessionAsync(3, "Ioana Stan", "ioana@uni.ro", date, 14, 17, 4);
        await Expect(Ui.ReservationCards).ToHaveCountAsync(2);

        // accept browser confirm dialog so the session gets cancelled
        Page.Dialog += async (_, dialog) => await dialog.AcceptAsync();

        var mihaiCard = Ui.ReservationCards.Filter(new() { HasText = "Mihai Pop" });
        await mihaiCard.GetByRole(AriaRole.Button, new() { Name = "Cancel" }).ClickAsync();

        await Expect(Ui.ListStatus).ToContainTextAsync("cancelled");
        await Expect(mihaiCard).ToContainTextAsync("Cancelled");
        await Expect(Ui.StatActive).ToHaveTextAsync("1");
        await Expect(Ui.StatCancelled).ToHaveTextAsync("1");

        await Ui.FilterStatusSelect.SelectOptionAsync("Active");
        await Expect(Ui.ReservationCards).ToHaveCountAsync(1);
        await Expect(Ui.ReservationCards.First).ToContainTextAsync("Ioana Stan");

        await Ui.FilterStatusSelect.SelectOptionAsync("Cancelled");
        await Expect(Ui.ReservationCards).ToHaveCountAsync(1);
        await Expect(Ui.ReservationCards.First).ToContainTextAsync("Mihai Pop");
    }
}
