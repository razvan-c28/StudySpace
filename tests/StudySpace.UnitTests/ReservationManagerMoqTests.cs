using Moq;
using StudySpace.Core.Exceptions;
using StudySpace.Core.Interfaces;
using StudySpace.Core.Models;
using StudySpace.Core.Services;

namespace StudySpace.UnitTests;

public class ReservationManagerMoqTests
{
    private readonly Mock<IStudyRoomRepository> _roomRepo = new();
    private readonly Mock<IReservationRepository> _resRepo = new();
    private readonly Mock<IBillingGateway> _billing = new();
    private readonly Mock<IEmailDispatcher> _emails = new();
    private readonly Mock<ITimeProvider> _clock = new();

    private static readonly StudyRoom PodRoom = new()
    {
        Id = 1,
        Code = "A101",
        Name = "A101 - Quiet Study Pod",
        Category = SpaceCategory.QuietPod,
        HourlyRate = 20m,
        Capacity = 2
    };

    public ReservationManagerMoqTests()
    {
        _clock.Setup(c => c.Now).Returns(new DateTime(2026, 10, 1, 9, 0, 0));
        _roomRepo.Setup(r => r.GetById(1)).Returns(PodRoom);
        _resRepo.Setup(r => r.GetByRoomAndDate(1, It.IsAny<DateOnly>())).Returns(Array.Empty<Reservation>());
        _resRepo.Setup(r => r.Save(It.IsAny<Reservation>())).Returns<Reservation>(r => { r.Id = 7; return r; });
    }

    private ReservationManager BuildManager() =>
        new(_roomRepo.Object, _resRepo.Object, _billing.Object, _emails.Object, _clock.Object);

    [Fact]
    public void CreateReservation_FirstChargeFailsSecondSucceeds_RetriesOnceAndSaves()
    {
        // simulate transient gateway failure on first attempt
        _billing.SetupSequence(b => b.Charge("razvan@uni.ro", 40m, It.IsAny<string>()))
            .Returns(false)
            .Returns(true);

        var manager = BuildManager();
        var saved = manager.CreateReservation(new CreateReservationRequest(1, "Razvan", "razvan@uni.ro", new DateOnly(2026, 10, 5), 10, 12, 1, false, false));

        Assert.Equal(7, saved.Id);
        _billing.Verify(b => b.Charge("razvan@uni.ro", 40m, It.IsAny<string>()), Times.Exactly(2));
        _resRepo.Verify(r => r.Save(It.IsAny<Reservation>()), Times.Once);
        _emails.Verify(e => e.SendReservationConfirmed(It.Is<Reservation>(r => r.Id == 7)), Times.Once);
    }

    [Fact]
    public void CreateReservation_BothBillingAttemptsFail_ThrowsWithoutSavingOrEmailing()
    {
        _billing.Setup(b => b.Charge(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>())).Returns(false);

        var manager = BuildManager();

        Assert.Throws<BillingFailedException>(() =>
            manager.CreateReservation(new CreateReservationRequest(1, "Razvan", "razvan@uni.ro", new DateOnly(2026, 10, 5), 10, 12, 1, false, false)));

        _billing.Verify(b => b.Charge(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>()), Times.Exactly(2));
        _resRepo.Verify(r => r.Save(It.IsAny<Reservation>()), Times.Never);
        _emails.Verify(e => e.SendReservationConfirmed(It.IsAny<Reservation>()), Times.Never);
    }

    [Fact]
    public void CreateReservation_EmailDispatcherThrows_StillReturnsActiveReservation()
    {
        // email failures should not roll back a completed reservation
        _billing.Setup(b => b.Charge(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>())).Returns(true);
        _emails.Setup(e => e.SendReservationConfirmed(It.IsAny<Reservation>())).Throws(new InvalidOperationException("Mail server down"));

        var manager = BuildManager();
        var saved = manager.CreateReservation(new CreateReservationRequest(1, "Razvan", "razvan@uni.ro", new DateOnly(2026, 10, 5), 10, 12, 1, false, false));

        Assert.Equal(ReservationStatus.Active, saved.Status);
        _resRepo.Verify(r => r.Save(It.IsAny<Reservation>()), Times.Once);
    }

    [Fact]
    public void CancelReservation_ExecutesRefundUpdateAndEmailInOrder()
    {
        var reservation = new Reservation
        {
            Id = 4,
            Code = "SS-20261001-4444",
            StudentEmail = "razvan@uni.ro",
            BookingDate = new DateOnly(2026, 10, 10),
            StartHour = 14,
            EndHour = 16,
            TotalFee = 40m,
            Status = ReservationStatus.Active
        };

        // record call order using Moq callbacks
        var calls = new List<string>();
        _resRepo.Setup(r => r.GetById(4)).Returns(reservation);
        _billing.Setup(b => b.Refund("razvan@uni.ro", 40m, "SS-20261001-4444"))
            .Callback(() => calls.Add("refund"))
            .Returns(true);
        _resRepo.Setup(r => r.Update(reservation))
            .Callback(() => calls.Add("update"));
        _emails.Setup(e => e.SendReservationCancelled(reservation, 40m))
            .Callback(() => calls.Add("email"));

        var manager = BuildManager();
        var outcome = manager.CancelReservation(4);

        Assert.Equal(0m, outcome.PenaltyFee);
        Assert.Equal(40m, outcome.RefundAmount);
        Assert.Equal(["refund", "update", "email"], calls);
    }

    [Theory]
    [InlineData("", "razvan@uni.ro")]
    [InlineData("   ", "razvan@uni.ro")]
    [InlineData("Razvan", "")]
    [InlineData("Razvan", "not-an-email")]
    public void CreateReservation_InvalidStudentContact_ThrowsBeforeBilling(string name, string email)
    {
        var manager = BuildManager();

        Assert.Throws<ReservationValidationException>(() =>
            manager.CreateReservation(new CreateReservationRequest(1, name, email, new DateOnly(2026, 10, 5), 10, 12, 1, false, false)));

        _billing.Verify(b => b.Charge(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public void CreateReservation_UnknownRoom_ThrowsStudyRoomNotFound()
    {
        _roomRepo.Setup(r => r.GetById(99)).Returns((StudyRoom?)null);
        var manager = BuildManager();

        Assert.Throws<StudyRoomNotFoundException>(() =>
            manager.CreateReservation(new CreateReservationRequest(99, "Razvan", "razvan@uni.ro", new DateOnly(2026, 10, 5), 10, 12, 1, false, false)));
    }

    [Fact]
    public void CancelReservation_UnknownId_ThrowsReservationNotFound()
    {
        _resRepo.Setup(r => r.GetById(404)).Returns((Reservation?)null);
        var manager = BuildManager();

        Assert.Throws<ReservationNotFoundException>(() => manager.CancelReservation(404));
    }

    [Fact]
    public void CancelReservation_AlreadyCancelled_ThrowsWithoutRefunding()
    {
        _resRepo.Setup(r => r.GetById(9)).Returns(new Reservation { Id = 9, Status = ReservationStatus.Cancelled });
        var manager = BuildManager();

        Assert.Throws<CancellationNotAllowedException>(() => manager.CancelReservation(9));
        _billing.Verify(b => b.Refund(It.IsAny<string>(), It.IsAny<decimal>(), It.IsAny<string>()), Times.Never);
    }
}
