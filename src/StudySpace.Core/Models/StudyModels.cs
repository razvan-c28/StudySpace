namespace StudySpace.Core.Models;

public enum SpaceCategory
{
    QuietPod,
    GroupRoom,
    LabRoom
}

public enum ReservationStatus
{
    Active,
    Cancelled
}

public class StudyRoom
{
    public int Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public SpaceCategory Category { get; init; }
    public decimal HourlyRate { get; init; }
    public int Capacity { get; init; }
    public string EquipmentNote { get; init; } = string.Empty;
}

public class Reservation
{
    public int Id { get; set; }
    public string Code { get; init; } = string.Empty;
    public int RoomId { get; init; }
    public string RoomName { get; init; } = string.Empty;
    public string StudentName { get; init; } = string.Empty;
    public string StudentEmail { get; init; } = string.Empty;
    public DateOnly BookingDate { get; init; }
    public int StartHour { get; init; }
    public int EndHour { get; init; }
    public int DurationHours => EndHour - StartHour;
    public int Attendees { get; init; }
    public bool IncludeEquipmentKit { get; init; }
    public bool IsStudent { get; init; }
    public string? DiscountLabel { get; init; }
    public decimal RoomFee { get; init; }
    public decimal EquipmentFee { get; init; }
    public decimal DiscountAmount { get; init; }
    public decimal TotalFee { get; init; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Active;
    public DateTime CreatedAt { get; init; }
    public DateTime? CancelledAt { get; set; }
    public decimal PenaltyFee { get; set; }
    public decimal RefundAmount { get; set; }
}

public record CreateReservationRequest(
    int RoomId,
    string StudentName,
    string StudentEmail,
    DateOnly BookingDate,
    int StartHour,
    int EndHour,
    int Attendees,
    bool IncludeEquipmentKit,
    bool IsStudent,
    string? VoucherCode = null);

public record FeeEstimate(
    int DurationHours,
    decimal RoomFee,
    decimal EquipmentFee,
    decimal DiscountAmount,
    decimal TotalFee,
    string? DiscountLabel);

public record CancelOutcome(
    int ReservationId,
    string Code,
    decimal PenaltyFee,
    decimal RefundAmount);

public record SlotAvailability(
    StudyRoom Room,
    bool IsFree);

public record ReservationOverview(
    int TotalReservations,
    int ActiveCount,
    int CancelledCount,
    int ActiveHoursBooked,
    decimal ActiveRevenue,
    decimal PenaltiesCollected);
