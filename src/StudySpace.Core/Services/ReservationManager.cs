using StudySpace.Core.Exceptions;
using StudySpace.Core.Interfaces;
using StudySpace.Core.Models;

namespace StudySpace.Core.Services;

public class ReservationManager
{
    public const int MaxBillingAttempts = 2;

    private readonly IStudyRoomRepository _roomRepo;
    private readonly IReservationRepository _reservationRepo;
    private readonly IBillingGateway _billing;
    private readonly IEmailDispatcher _emails;
    private readonly ITimeProvider _clock;
    private readonly FeeEstimator _feeEstimator;
    private readonly ReservationCancellationPolicy _cancelPolicy;

    // constructor injection keeps external dependencies easy to replace with stubs or mocks in tests
    public ReservationManager(
        IStudyRoomRepository roomRepo,
        IReservationRepository reservationRepo,
        IBillingGateway billing,
        IEmailDispatcher emails,
        ITimeProvider clock,
        FeeEstimator? feeEstimator = null,
        ReservationCancellationPolicy? cancelPolicy = null)
    {
        _roomRepo = roomRepo;
        _reservationRepo = reservationRepo;
        _billing = billing;
        _emails = emails;
        _clock = clock;
        _feeEstimator = feeEstimator ?? new FeeEstimator();
        _cancelPolicy = cancelPolicy ?? new ReservationCancellationPolicy();
    }

    public IReadOnlyList<StudyRoom> GetRooms() => _roomRepo.GetAll();

    public IReadOnlyList<SlotAvailability> GetSlotAvailability(DateOnly date, int startHour, int endHour)
    {
        if (startHour < FeeEstimator.OpeningHour || endHour > FeeEstimator.ClosingHour || endHour <= startHour)
            throw new ReservationValidationException("Please select a valid hourly time slot.");

        var rooms = _roomRepo.GetAll();
        var activeOnDate = _reservationRepo.GetAll()
            .Where(r => r.Status == ReservationStatus.Active && r.BookingDate == date)
            .ToList();

        // a room is busy if any active reservation overlaps [startHour, endHour)
        return rooms.Select(room =>
        {
            bool busy = activeOnDate.Any(r =>
                r.RoomId == room.Id &&
                r.StartHour < endHour &&
                startHour < r.EndHour);
            return new SlotAvailability(room, !busy);
        }).ToList();
    }

    public ReservationOverview GetOverview()
    {
        var all = _reservationRepo.GetAll();
        var active = all.Where(r => r.Status == ReservationStatus.Active).ToList();
        var cancelled = all.Where(r => r.Status == ReservationStatus.Cancelled).ToList();

        return new ReservationOverview(
            all.Count,
            active.Count,
            cancelled.Count,
            active.Sum(r => r.DurationHours),
            active.Sum(r => r.TotalFee),
            cancelled.Sum(r => r.PenaltyFee));
    }

    public IReadOnlyList<Reservation> GetReservations(int? roomId = null, ReservationStatus? status = null)
    {
        IEnumerable<Reservation> items = _reservationRepo.GetAll();

        if (roomId.HasValue)
            items = items.Where(r => r.RoomId == roomId.Value);

        if (status.HasValue)
            items = items.Where(r => r.Status == status.Value);

        return items.OrderBy(r => r.BookingDate).ThenBy(r => r.StartHour).ThenBy(r => r.Id).ToList();
    }

    public FeeEstimate EstimateFee(
        int roomId,
        DateOnly date,
        int startHour,
        int endHour,
        int attendees,
        bool includeEquipmentKit,
        bool isStudent,
        string? voucherCode)
    {
        var room = _roomRepo.GetById(roomId) ?? throw new StudyRoomNotFoundException(roomId);
        var today = DateOnly.FromDateTime(_clock.Now);
        return _feeEstimator.Estimate(room, date, startHour, endHour, attendees, includeEquipmentKit, isStudent, voucherCode, today);
    }

    public Reservation CreateReservation(CreateReservationRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.StudentName))
            throw new ReservationValidationException("Name is required.");

        if (string.IsNullOrWhiteSpace(request.StudentEmail) || !request.StudentEmail.Contains('@'))
            throw new ReservationValidationException("A valid email address is required.");

        var room = _roomRepo.GetById(request.RoomId)
            ?? throw new StudyRoomNotFoundException(request.RoomId);

        var now = _clock.Now;
        var today = DateOnly.FromDateTime(now);
        var estimate = _feeEstimator.Estimate(
            room,
            request.BookingDate,
            request.StartHour,
            request.EndHour,
            request.Attendees,
            request.IncludeEquipmentKit,
            request.IsStudent,
            request.VoucherCode,
            today);

        // check overlap with active bookings on the same room and date (back-to-back slots are allowed)
        var existing = _reservationRepo.GetByRoomAndDate(room.Id, request.BookingDate);
        bool overlaps = existing.Any(r =>
            r.Status == ReservationStatus.Active &&
            r.StartHour < request.EndHour &&
            request.StartHour < r.EndHour);

        if (overlaps)
            throw new SlotUnavailableException($"'{room.Name}' is already reserved during that time slot.");

        string code = $"SS-{now:yyyyMMdd}-{Random.Shared.Next(1000, 9999)}";

        // try charging up to 2 times in case of a temporary gateway error
        bool charged = false;
        for (int attempt = 1; attempt <= MaxBillingAttempts; attempt++)
        {
            if (_billing.Charge(request.StudentEmail.Trim(), estimate.TotalFee, code))
            {
                charged = true;
                break;
            }
        }

        if (!charged)
            throw new BillingFailedException("Payment failed after retry. Please try again.");

        var reservation = new Reservation
        {
            Code = code,
            RoomId = room.Id,
            RoomName = room.Name,
            StudentName = request.StudentName.Trim(),
            StudentEmail = request.StudentEmail.Trim(),
            BookingDate = request.BookingDate,
            StartHour = request.StartHour,
            EndHour = request.EndHour,
            Attendees = request.Attendees,
            IncludeEquipmentKit = request.IncludeEquipmentKit,
            IsStudent = request.IsStudent,
            DiscountLabel = estimate.DiscountLabel,
            RoomFee = estimate.RoomFee,
            EquipmentFee = estimate.EquipmentFee,
            DiscountAmount = estimate.DiscountAmount,
            TotalFee = estimate.TotalFee,
            Status = ReservationStatus.Active,
            CreatedAt = now
        };

        var saved = _reservationRepo.Save(reservation);

        // sending email is best-effort so a mail outage does not fail a paid booking
        try
        {
            _emails.SendReservationConfirmed(saved);
        }
        catch
        {
            // ignored intentionally
        }

        return saved;
    }

    public CancelOutcome CancelReservation(int id)
    {
        var reservation = _reservationRepo.GetById(id)
            ?? throw new ReservationNotFoundException(id);

        if (reservation.Status == ReservationStatus.Cancelled)
            throw new CancellationNotAllowedException("Reservation is already cancelled.");

        var now = _clock.Now;
        var (penalty, refund) = _cancelPolicy.Calculate(reservation, now);

        // refund first, then persist cancelled state, then dispatch email
        if (refund > 0m)
        {
            bool refunded = _billing.Refund(reservation.StudentEmail, refund, reservation.Code);
            if (!refunded)
                throw new BillingFailedException("Refund could not be completed.");
        }

        reservation.Status = ReservationStatus.Cancelled;
        reservation.CancelledAt = now;
        reservation.PenaltyFee = penalty;
        reservation.RefundAmount = refund;
        _reservationRepo.Update(reservation);

        try
        {
            _emails.SendReservationCancelled(reservation, refund);
        }
        catch
        {
            // ignored intentionally
        }

        return new CancelOutcome(reservation.Id, reservation.Code, penalty, refund);
    }
}
