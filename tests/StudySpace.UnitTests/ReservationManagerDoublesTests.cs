using StudySpace.Core.Exceptions;
using StudySpace.Core.Infrastructure;
using StudySpace.Core.Models;
using StudySpace.Core.Services;
using StudySpace.UnitTests.TestDoubles;

namespace StudySpace.UnitTests;

public class ReservationManagerDoublesTests
{
    private readonly InMemoryStudyRoomRepository _roomRepo = new();
    private readonly InMemoryReservationFake _reservationFake = new();
    private readonly BillingStub _billingStub = new();
    private readonly EmailSpy _emailSpy = new();
    private readonly ClockStub _clockStub = new(new DateTime(2026, 10, 1, 9, 0, 0));

    private ReservationManager BuildManager() =>
        new(_roomRepo, _reservationFake, _billingStub, _emailSpy, _clockStub);

    [Fact]
    public void CreateReservation_ValidRequest_SavesChargesAndSendsEmail()
    {
        var manager = BuildManager();
        var req = new CreateReservationRequest(
            RoomId: 3,
            StudentName: "Razvan Cojocaru",
            StudentEmail: "razvan@uni.ro",
            BookingDate: new DateOnly(2026, 10, 5),
            StartHour: 10,
            EndHour: 12,
            Attendees: 4,
            IncludeEquipmentKit: true,
            IsStudent: true);

        var created = manager.CreateReservation(req);

        Assert.Equal(1, created.Id);
        Assert.Equal(ReservationStatus.Active, created.Status);
        Assert.Equal(84m, created.TotalFee); // (2*45 + 15) = 105, -20% student = 84
        Assert.Equal(1, _billingStub.ChargeCalls);
        Assert.Single(_emailSpy.ConfirmedEmails);
        Assert.Single(_reservationFake.GetAll());
    }

    [Fact]
    public void CreateReservation_OverlappingSlotOnSameRoomAndDate_ThrowsSlotUnavailable()
    {
        var manager = BuildManager();
        var date = new DateOnly(2026, 10, 6);
        manager.CreateReservation(new CreateReservationRequest(3, "Alice", "a@uni.ro", date, 10, 13, 3, false, false));

        var conflict = new CreateReservationRequest(3, "Bob", "b@uni.ro", date, 12, 15, 2, false, false);

        Assert.Throws<SlotUnavailableException>(() => manager.CreateReservation(conflict));
        Assert.Single(_reservationFake.GetAll());
    }

    [Fact]
    public void CreateReservation_BackToBackTimeSlots_IsAllowed()
    {
        var manager = BuildManager();
        var date = new DateOnly(2026, 10, 6);
        manager.CreateReservation(new CreateReservationRequest(3, "Alice", "a@uni.ro", date, 10, 12, 3, false, false));

        var next = manager.CreateReservation(new CreateReservationRequest(3, "Bob", "b@uni.ro", date, 12, 14, 3, false, false));

        Assert.Equal(2, next.Id);
        Assert.Equal(2, _reservationFake.GetAll().Count);
    }

    [Fact]
    public void CreateReservation_SameSlotAfterPreviousCancelled_IsAllowed()
    {
        var manager = BuildManager();
        var date = new DateOnly(2026, 10, 6);
        var first = manager.CreateReservation(new CreateReservationRequest(1, "Alice", "a@uni.ro", date, 10, 12, 1, false, false));
        manager.CancelReservation(first.Id);

        var second = manager.CreateReservation(new CreateReservationRequest(1, "Bob", "b@uni.ro", date, 10, 12, 1, false, false));

        Assert.Equal(ReservationStatus.Active, second.Status);
    }

    [Fact]
    public void CancelReservation_LateCancelWithClockStub_Applies25PercentPenalty()
    {
        var manager = BuildManager();
        var date = new DateOnly(2026, 10, 5);
        var res = manager.CreateReservation(new CreateReservationRequest(1, "Razvan", "r@uni.ro", date, 14, 16, 1, false, false));

        // move clock to 10 hours before start time
        _clockStub.Now = new DateTime(2026, 10, 5, 4, 0, 0);

        var outcome = manager.CancelReservation(res.Id);

        Assert.Equal(10m, outcome.PenaltyFee); // 25% of 40
        Assert.Equal(30m, outcome.RefundAmount);
        Assert.Equal(1, _billingStub.RefundCalls);
        Assert.Equal(30m, _billingStub.LastRefund);
        Assert.Single(_emailSpy.CancelledEmails);
    }

    [Fact]
    public void GetSlotAvailability_MarksBusyRoomFalseAndOthersTrue()
    {
        var manager = BuildManager();
        var date = new DateOnly(2026, 10, 8);
        manager.CreateReservation(new CreateReservationRequest(2, "Razvan", "r@uni.ro", date, 11, 13, 2, false, false));

        var slots = manager.GetSlotAvailability(date, 12, 14);

        Assert.Equal(5, slots.Count);
        Assert.False(slots.Single(s => s.Room.Id == 2).IsFree);
        Assert.True(slots.Single(s => s.Room.Id == 1).IsFree);
    }

    [Fact]
    public void GetSlotAvailability_InvalidHours_ThrowsValidationException()
    {
        var manager = BuildManager();

        Assert.Throws<ReservationValidationException>(() =>
            manager.GetSlotAvailability(new DateOnly(2026, 10, 8), 14, 12));
    }

    [Fact]
    public void GetOverview_ComputesActiveCancelledHoursAndRevenue()
    {
        var manager = BuildManager();
        var date = new DateOnly(2026, 10, 5);
        var r1 = manager.CreateReservation(new CreateReservationRequest(1, "User 1", "u1@uni.ro", date, 10, 12, 1, false, false));
        manager.CreateReservation(new CreateReservationRequest(3, "User 2", "u2@uni.ro", date, 13, 16, 4, false, false));

        // cancel r1 late to generate a 25% penalty
        _clockStub.Now = new DateTime(2026, 10, 5, 6, 0, 0);
        manager.CancelReservation(r1.Id);

        var overview = manager.GetOverview();

        Assert.Equal(2, overview.TotalReservations);
        Assert.Equal(1, overview.ActiveCount);
        Assert.Equal(1, overview.CancelledCount);
        Assert.Equal(3, overview.ActiveHoursBooked);
        Assert.Equal(135m, overview.ActiveRevenue);
        Assert.Equal(10m, overview.PenaltiesCollected);
    }
}
