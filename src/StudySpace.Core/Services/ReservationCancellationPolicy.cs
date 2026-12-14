using StudySpace.Core.Exceptions;
using StudySpace.Core.Models;

namespace StudySpace.Core.Services;

public class ReservationCancellationPolicy
{
    public const int FreeCancelMinHours = 24;
    public const decimal LateCancelPenaltyRate = 0.25m;

    public (decimal Penalty, decimal Refund) Calculate(Reservation reservation, DateTime now)
    {
        // session starts on BookingDate at StartHour:00
        DateTime sessionStart = reservation.BookingDate.ToDateTime(new TimeOnly(reservation.StartHour, 0));

        if (now >= sessionStart)
            throw new CancellationNotAllowedException("Cannot cancel a reservation once the session has started.");

        // free cancellation when at least 24 hours remain before the session
        double hoursLeft = (sessionStart - now).TotalHours;
        if (hoursLeft >= FreeCancelMinHours)
            return (0m, reservation.TotalFee);

        // late cancellations keep a 25% penalty fee
        decimal penalty = Math.Round(reservation.TotalFee * LateCancelPenaltyRate, 2, MidpointRounding.AwayFromZero);
        decimal refund = reservation.TotalFee - penalty;
        return (penalty, refund);
    }
}
