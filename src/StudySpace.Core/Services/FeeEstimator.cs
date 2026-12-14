using StudySpace.Core.Exceptions;
using StudySpace.Core.Models;

namespace StudySpace.Core.Services;

public class FeeEstimator
{
    public const int OpeningHour = 8;
    public const int ClosingHour = 22;
    public const int MinHours = 1;
    public const int MaxHours = 6;
    public const int MaxAdvanceDays = 30;
    public const decimal EquipmentKitFee = 15m;
    public const decimal StudentDiscountRate = 0.20m;
    public const decimal Study10Rate = 0.10m;
    public const decimal Exam25Rate = 0.25m;
    public const int Exam25MinHours = 3;

    public FeeEstimate Estimate(
        StudyRoom room,
        DateOnly bookingDate,
        int startHour,
        int endHour,
        int attendees,
        bool includeEquipmentKit,
        bool isStudent,
        string? voucherCode,
        DateOnly today)
    {
        // check date bounds: today up to 30 days ahead
        if (bookingDate < today)
            throw new ReservationValidationException("Booking date cannot be in the past.");

        int daysAhead = bookingDate.DayNumber - today.DayNumber;
        if (daysAhead > MaxAdvanceDays)
            throw new ReservationValidationException($"Rooms can only be booked up to {MaxAdvanceDays} days ahead.");

        // verify campus operating hours (08:00 to 22:00) and duration (1 to 6 hours)
        if (startHour < OpeningHour || endHour > ClosingHour)
            throw new ReservationValidationException($"Booking hours must be between {OpeningHour}:00 and {ClosingHour}:00.");

        int duration = endHour - startHour;
        if (duration < MinHours)
            throw new ReservationValidationException("End hour must be after start hour.");

        if (duration > MaxHours)
            throw new ReservationValidationException($"A single session cannot exceed {MaxHours} hours.");

        if (attendees < 1 || attendees > room.Capacity)
            throw new ReservationValidationException($"Attendees must be between 1 and {room.Capacity} for this room.");

        // room rate multiplied by hours plus optional flat fee for projector/marker kit
        decimal roomFee = room.HourlyRate * duration;
        decimal equipmentFee = includeEquipmentKit ? EquipmentKitFee : 0m;
        decimal subtotal = roomFee + equipmentFee;

        // student ID gives 20% off by default
        decimal bestRate = 0m;
        string? discountLabel = null;

        if (isStudent)
        {
            bestRate = StudentDiscountRate;
            discountLabel = "Student ID (20%)";
        }

        // optional voucher code; only the highest discount applies (no stacking)
        if (!string.IsNullOrWhiteSpace(voucherCode))
        {
            var code = voucherCode.Trim().ToUpperInvariant();
            decimal voucherRate;
            string voucherLabel;

            if (code == "STUDY10")
            {
                voucherRate = Study10Rate;
                voucherLabel = "Voucher STUDY10 (10%)";
            }
            else if (code == "EXAM25")
            {
                if (duration < Exam25MinHours)
                    throw new ReservationValidationException($"Voucher EXAM25 requires at least {Exam25MinHours} hours.");

                voucherRate = Exam25Rate;
                voucherLabel = "Voucher EXAM25 (25%)";
            }
            else
            {
                throw new ReservationValidationException("Invalid voucher code.");
            }

            if (voucherRate > bestRate)
            {
                bestRate = voucherRate;
                discountLabel = voucherLabel;
            }
        }

        decimal discountAmount = Math.Round(subtotal * bestRate, 2, MidpointRounding.AwayFromZero);
        decimal totalFee = subtotal - discountAmount;

        return new FeeEstimate(
            duration,
            roomFee,
            equipmentFee,
            discountAmount,
            totalFee,
            discountLabel);
    }
}
