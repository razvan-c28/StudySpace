using Microsoft.Playwright;

namespace StudySpace.E2ETests.Pages;

// Page Object Model for the StudySpace web page so locators stay in one reusable class
public class StudySpacePage
{
    private readonly IPage _page;
    private readonly string _baseUrl;

    public StudySpacePage(IPage page, string baseUrl)
    {
        _page = page;
        _baseUrl = baseUrl;
    }

    public ILocator SpaceCards => _page.GetByTestId("spaces-list").Locator(".space-card");
    // Exact = true avoids matching section headings containing "Study Room"
    public ILocator SpaceSelect => _page.GetByLabel("Study room", new() { Exact = true });
    public ILocator DateInput => _page.GetByLabel("Date");
    public ILocator StartHourSelect => _page.GetByLabel("Start hour");
    public ILocator EndHourSelect => _page.GetByLabel("End hour");
    public ILocator AttendeesInput => _page.GetByLabel("Seats");
    public ILocator NameInput => _page.GetByLabel("Full name");
    public ILocator EmailInput => _page.GetByLabel("Email");
    public ILocator StudentCheckbox => _page.GetByLabel("Valid student ID");
    public ILocator KitCheckbox => _page.GetByLabel("Projector & markers kit");
    public ILocator VoucherInput => _page.GetByLabel("Voucher code");
    public ILocator EstimateButton => _page.GetByRole(AriaRole.Button, new() { Name = "Estimate fee" });
    public ILocator BookButton => _page.GetByRole(AriaRole.Button, new() { Name = "Book study room" });

    public ILocator EstimateBox => _page.GetByTestId("estimate-box");
    public ILocator EstimateDuration => _page.GetByTestId("est-duration");
    public ILocator EstimateDiscount => _page.GetByTestId("est-discount");
    public ILocator EstimateTotal => _page.GetByTestId("est-total");

    public ILocator FormError => _page.GetByTestId("form-error");
    public ILocator FormSuccess => _page.GetByTestId("form-success");

    public ILocator FilterSpaceSelect => _page.GetByLabel("Filter by room");
    public ILocator FilterStatusSelect => _page.GetByLabel("Filter by status");
    public ILocator ReservationsCount => _page.GetByTestId("reservations-count");
    public ILocator ListStatus => _page.GetByTestId("list-status");
    public ILocator ReservationCards => _page.GetByTestId("reservation-card");

    public ILocator StatActive => _page.GetByTestId("stat-active");
    public ILocator StatHours => _page.GetByTestId("stat-hours");
    public ILocator StatCancelled => _page.GetByTestId("stat-cancelled");
    public ILocator StatRevenue => _page.GetByTestId("stat-revenue");
    public ILocator SpaceAvailabilityPill(int roomId) => _page.GetByTestId($"space-avail-{roomId}");

    public async Task OpenAsync()
    {
        await _page.GotoAsync(_baseUrl);
        await Assertions.Expect(SpaceCards).ToHaveCountAsync(5);
    }

    public async Task PickRoomFromCatalogAsync(string nameFragment)
    {
        var card = SpaceCards.Filter(new() { HasText = nameFragment });
        await card.GetByRole(AriaRole.Button, new() { Name = "Select" }).ClickAsync();
    }

    public async Task BookSessionAsync(
        int roomId,
        string name,
        string email,
        DateOnly date,
        int startHour,
        int endHour,
        int attendees = 1,
        bool isStudent = false,
        bool includeKit = false,
        string? voucher = null)
    {
        await SpaceSelect.SelectOptionAsync(roomId.ToString());
        await DateInput.FillAsync(date.ToString("yyyy-MM-dd"));
        await StartHourSelect.SelectOptionAsync(startHour.ToString());
        await EndHourSelect.SelectOptionAsync(endHour.ToString());
        await AttendeesInput.FillAsync(attendees.ToString());
        await NameInput.FillAsync(name);
        await EmailInput.FillAsync(email);
        await StudentCheckbox.SetCheckedAsync(isStudent);
        await KitCheckbox.SetCheckedAsync(includeKit);
        await VoucherInput.FillAsync(voucher ?? string.Empty);
        await BookButton.ClickAsync();
    }
}
