using StudySpace.Core.Exceptions;
using StudySpace.Core.Models;
using StudySpace.Core.Services;

namespace StudySpace.UnitTests;

public class CancellationPolicyTests
{
    private readonly ReservationCancellationPolicy _policy = new();

    private static Reservation SampleReservation(DateOnly date, int startHour, decimal totalFee = 120m) => new()
    {
        Id = 1,
        Code = "SS-20261001-1234",
        BookingDate = date,
        StartHour = startHour,
        EndHour = startHour + 2,
        TotalFee = totalFee
    };

    [Fact]
    public void Calculate_Exactly24HoursBeforeStart_IsFree()
    {
        var res = SampleReservation(new DateOnly(2026, 10, 10), startHour: 14, totalFee: 120m);
        // exact 24h boundary
        var now = new DateTime(2026, 10, 9, 14, 0, 0);

        var (penalty, refund) = _policy.Calculate(res, now);

        Assert.Equal(0m, penalty);
        Assert.Equal(120m, refund);
    }

    [Fact]
    public void Calculate_MoreThan24HoursBeforeStart_IsFree()
    {
        var res = SampleReservation(new DateOnly(2026, 10, 10), startHour: 14, totalFee: 100m);
        var now = new DateTime(2026, 10, 7, 10, 0, 0);

        var (penalty, refund) = _policy.Calculate(res, now);

        Assert.Equal(0m, penalty);
        Assert.Equal(100m, refund);
    }

    [Fact]
    public void Calculate_JustUnder24HoursBeforeStart_Applies25PercentPenalty()
    {
        var res = SampleReservation(new DateOnly(2026, 10, 10), startHour: 14, totalFee: 120m);
        // 23h 59m before start -> late cancellation boundary
        var now = new DateTime(2026, 10, 9, 14, 1, 0);

        var (penalty, refund) = _policy.Calculate(res, now);

        Assert.Equal(30m, penalty);
        Assert.Equal(90m, refund);
    }

    [Fact]
    public void Calculate_AtExactStartTime_ThrowsCancellationNotAllowedException()
    {
        var res = SampleReservation(new DateOnly(2026, 10, 10), startHour: 14);
        var now = new DateTime(2026, 10, 10, 14, 0, 0);

        Assert.Throws<CancellationNotAllowedException>(() => _policy.Calculate(res, now));
    }

    [Fact]
    public void Calculate_AfterStartTime_ThrowsCancellationNotAllowedException()
    {
        var res = SampleReservation(new DateOnly(2026, 10, 10), startHour: 14);
        var now = new DateTime(2026, 10, 10, 15, 30, 0);

        Assert.Throws<CancellationNotAllowedException>(() => _policy.Calculate(res, now));
    }
}
