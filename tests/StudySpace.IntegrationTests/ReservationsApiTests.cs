using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using StudySpace.Core.Models;

namespace StudySpace.IntegrationTests;

// integration tests using WebApplicationFactory to test real HTTP routes in memory
public class ReservationsApiTests : IClassFixture<WebApplicationFactory<Program>>, IAsyncLifetime
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _client;

    public ReservationsApiTests(WebApplicationFactory<Program> factory)
    {
        // Testing environment enables /api/test/clear for clean isolation between tests
        _client = factory.WithWebHostBuilder(b => b.UseEnvironment("Testing")).CreateClient();
    }

    public async Task InitializeAsync()
    {
        await _client.PostAsync("/api/test/clear", null);
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetSpaces_ReturnsFiveStudyRooms()
    {
        var res = await _client.GetAsync("/api/spaces");

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var spaces = await res.Content.ReadFromJsonAsync<List<StudyRoom>>(JsonOptions);
        Assert.NotNull(spaces);
        Assert.Equal(5, spaces.Count);
    }

    [Fact]
    public async Task EstimateFee_ValidWithKitAndExam25_ReturnsExpectedEstimate()
    {
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(3));
        // Room 3 is 45 RON/h * 3h = 135 + 15 kit = 150, 25% off = 37.5 -> 112.5 RON
        var url = $"/api/estimate?roomId=3&date={date:yyyy-MM-dd}&startHour=10&endHour=13&attendees=4&includeEquipmentKit=true&isStudent=false&voucherCode=EXAM25";

        var res = await _client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        var estimate = await res.Content.ReadFromJsonAsync<FeeEstimate>(JsonOptions);
        Assert.NotNull(estimate);
        Assert.Equal(3, estimate.DurationHours);
        Assert.Equal(135m, estimate.RoomFee);
        Assert.Equal(15m, estimate.EquipmentFee);
        Assert.Equal(37.5m, estimate.DiscountAmount);
        Assert.Equal(112.5m, estimate.TotalFee);
    }

    [Fact]
    public async Task EstimateFee_UnknownRoom_Returns404()
    {
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(2));
        var res = await _client.GetAsync($"/api/estimate?roomId=99&date={date:yyyy-MM-dd}&startHour=10&endHour=12&attendees=1&includeEquipmentKit=false&isStudent=false");

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_ValidPayload_Returns201AndPersists()
    {
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(3));
        var req = new CreateReservationRequest(3, "Razvan Cojocaru", "razvan@uni.ro", date, 10, 12, 4, false, true);

        var res = await _client.PostAsJsonAsync("/api/reservations", req);

        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var created = await res.Content.ReadFromJsonAsync<Reservation>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(ReservationStatus.Active, created.Status);
        Assert.Equal(72m, created.TotalFee); // 2*45 = 90, -20% = 72

        var all = await _client.GetFromJsonAsync<List<Reservation>>("/api/reservations", JsonOptions);
        Assert.Single(all!);
    }

    [Fact]
    public async Task CreateReservation_OverlappingSlot_Returns409Conflict()
    {
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(4));
        var first = new CreateReservationRequest(2, "User A", "a@uni.ro", date, 10, 13, 2, false, false);
        var second = new CreateReservationRequest(2, "User B", "b@uni.ro", date, 12, 14, 1, false, false);

        var r1 = await _client.PostAsJsonAsync("/api/reservations", first);
        var r2 = await _client.PostAsJsonAsync("/api/reservations", second);

        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);
    }

    [Fact]
    public async Task CreateReservation_TooManyAttendees_Returns400BadRequest()
    {
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(3));
        // Room 1 capacity is 2 seats
        var invalid = new CreateReservationRequest(1, "Razvan", "r@uni.ro", date, 10, 12, 5, false, false);

        var res = await _client.PostAsJsonAsync("/api/reservations", invalid);

        Assert.Equal(HttpStatusCode.BadRequest, res.StatusCode);
    }

    [Fact]
    public async Task CancelReservation_Over24HoursAhead_RefundsFullAndUpdatesFilters()
    {
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(5));
        var createRes = await _client.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(1, "Razvan", "r@uni.ro", date, 10, 12, 1, false, false));
        var created = await createRes.Content.ReadFromJsonAsync<Reservation>(JsonOptions);

        var cancelRes = await _client.PostAsync($"/api/reservations/{created!.Id}/cancel", null);
        Assert.Equal(HttpStatusCode.OK, cancelRes.StatusCode);

        var outcome = await cancelRes.Content.ReadFromJsonAsync<CancelOutcome>(JsonOptions);
        Assert.Equal(0m, outcome!.PenaltyFee);
        Assert.Equal(created.TotalFee, outcome.RefundAmount);

        var active = await _client.GetFromJsonAsync<List<Reservation>>("/api/reservations?status=Active", JsonOptions);
        var cancelled = await _client.GetFromJsonAsync<List<Reservation>>("/api/reservations?status=Cancelled", JsonOptions);
        Assert.Empty(active!);
        Assert.Single(cancelled!);
    }

    [Fact]
    public async Task CancelReservation_UnknownId_Returns404()
    {
        var res = await _client.PostAsync("/api/reservations/9999/cancel", null);

        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public async Task GetSlotAvailability_MarksReservedRoomAsBusy()
    {
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(4));
        await _client.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(2, "Razvan", "r@uni.ro", date, 14, 16, 2, false, false));

        var res = await _client.GetAsync($"/api/spaces/availability?date={date:yyyy-MM-dd}&startHour=14&endHour=16");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);

        var slots = await res.Content.ReadFromJsonAsync<List<SlotAvailability>>(JsonOptions);
        Assert.False(slots!.Single(s => s.Room.Id == 2).IsFree);
        Assert.True(slots!.Single(s => s.Room.Id == 1).IsFree);
    }

    [Fact]
    public async Task GetOverview_ReturnsBookedHoursAndRevenue()
    {
        var date = DateOnly.FromDateTime(DateTime.Today.AddDays(3));
        await _client.PostAsJsonAsync("/api/reservations",
            new CreateReservationRequest(1, "Razvan", "r@uni.ro", date, 10, 13, 1, false, false));

        var overview = await _client.GetFromJsonAsync<ReservationOverview>("/api/overview", JsonOptions);

        Assert.NotNull(overview);
        Assert.Equal(1, overview.ActiveCount);
        Assert.Equal(3, overview.ActiveHoursBooked);
        Assert.Equal(60m, overview.ActiveRevenue);
    }
}
