using StudySpace.E2ETests.Infrastructure;
using static Microsoft.Playwright.Assertions;

namespace StudySpace.E2ETests;

public class ReservationFlowE2ETests : StudySpaceTestBase
{
    public ReservationFlowE2ETests(PlaywrightHostFixture fixture) : base(fixture) { }

    [Fact]
    public async Task PickingRoomFromCatalog_SelectsDropdownAndEstimatesFee()
    {
        await Ui.OpenAsync();

        await Ui.PickRoomFromCatalogAsync("B201");
        await Expect(Ui.SpaceSelect).ToHaveValueAsync("3");

        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(3));
        await Ui.DateInput.FillAsync(date.ToString("yyyy-MM-dd"));
        await Ui.StartHourSelect.SelectOptionAsync("10");
        await Ui.EndHourSelect.SelectOptionAsync("13");
        await Ui.AttendeesInput.FillAsync("4");
        await Ui.KitCheckbox.CheckAsync();
        await Ui.VoucherInput.FillAsync("EXAM25");
        await Ui.EstimateButton.ClickAsync();

        await Expect(Ui.EstimateBox).ToBeVisibleAsync();
        await Expect(Ui.EstimateDuration).ToHaveTextAsync("3 hours");
        await Expect(Ui.EstimateDiscount).ToContainTextAsync("EXAM25 (25%)");
        await Expect(Ui.EstimateTotal).ToHaveTextAsync("112.5 RON");
    }

    [Fact]
    public async Task BookSession_ValidSubmission_UpdatesListStatsAndAvailability()
    {
        await Ui.OpenAsync();
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(3));

        await Ui.BookSessionAsync(
            roomId: 3,
            name: "Razvan Cojocaru",
            email: "razvan@uni.ro",
            date: date,
            startHour: 10,
            endHour: 12,
            attendees: 4,
            isStudent: true,
            includeKit: true);

        await Expect(Ui.FormSuccess).ToBeVisibleAsync();
        await Expect(Ui.FormSuccess).ToContainTextAsync("Total: 84 RON");
        await Expect(Ui.ReservationsCount).ToHaveTextAsync("1 session");
        await Expect(Ui.ReservationCards).ToHaveCountAsync(1);
        await Expect(Ui.ReservationCards.First).ToContainTextAsync("Razvan Cojocaru");
        await Expect(Ui.StatActive).ToHaveTextAsync("1");
        await Expect(Ui.StatHours).ToHaveTextAsync("2 h");
        await Expect(Ui.StatRevenue).ToHaveTextAsync("84 RON");
        await Expect(Ui.SpaceAvailabilityPill(3)).ToHaveTextAsync("Reserved");
        await Expect(Ui.SpaceAvailabilityPill(1)).ToHaveTextAsync("Free");
    }

    [Fact]
    public async Task BookSession_OverlappingSlot_ShowsConflictError()
    {
        await Ui.OpenAsync();
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(4));

        await Ui.BookSessionAsync(2, "First Student", "s1@uni.ro", date, 10, 13, 2);
        await Expect(Ui.ReservationCards).ToHaveCountAsync(1);

        await Ui.BookSessionAsync(2, "Second Student", "s2@uni.ro", date, 12, 14, 1);

        await Expect(Ui.FormError).ToBeVisibleAsync();
        await Expect(Ui.FormError).ToContainTextAsync("already reserved");
        await Expect(Ui.ReservationCards).ToHaveCountAsync(1);
    }

    [Theory]
    [InlineData(1, 5, "", "Attendees must be between 1 and 2")]
    [InlineData(3, 2, "FAKECODE", "Invalid voucher code.")]
    public async Task BookSession_InvalidInput_ShowsValidationAlert(int roomId, int attendees, string voucher, string expectedError)
    {
        await Ui.OpenAsync();
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(3));

        await Ui.BookSessionAsync(roomId, "Test Student", "test@uni.ro", date, 10, 12, attendees, false, false, voucher);

        await Expect(Ui.FormError).ToBeVisibleAsync();
        await Expect(Ui.FormError).ToContainTextAsync(expectedError);
        await Expect(Ui.ReservationCards).ToHaveCountAsync(0);
    }
}
