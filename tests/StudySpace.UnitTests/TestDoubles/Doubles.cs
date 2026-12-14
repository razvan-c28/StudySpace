using StudySpace.Core.Interfaces;
using StudySpace.Core.Models;

namespace StudySpace.UnitTests.TestDoubles;

// Stub: returns a controlled current time so date and 24h cancellation tests are deterministic
public class ClockStub : ITimeProvider
{
    public DateTime Now { get; set; }

    public ClockStub(DateTime initialNow) => Now = initialNow;
}

// Stub: simulates billing charge/refund responses and tracks invocation counts
public class BillingStub : IBillingGateway
{
    private readonly Queue<bool> _chargeQueue = new();
    public bool RefundOutcome { get; set; } = true;
    public int ChargeCalls { get; private set; }
    public int RefundCalls { get; private set; }
    public decimal LastRefund { get; private set; }

    public BillingStub(params bool[] chargeOutcomes)
    {
        foreach (var o in chargeOutcomes)
            _chargeQueue.Enqueue(o);
    }

    public bool Charge(string email, decimal amount, string referenceCode)
    {
        ChargeCalls++;
        return _chargeQueue.Count > 0 ? _chargeQueue.Dequeue() : true;
    }

    public bool Refund(string email, decimal amount, string referenceCode)
    {
        RefundCalls++;
        LastRefund = amount;
        return RefundOutcome;
    }
}

// Spy: records every confirmation or cancellation email sent by ReservationManager
public class EmailSpy : IEmailDispatcher
{
    public List<Reservation> ConfirmedEmails { get; } = [];
    public List<(Reservation Reservation, decimal Refund)> CancelledEmails { get; } = [];

    public void SendReservationConfirmed(Reservation reservation) => ConfirmedEmails.Add(reservation);

    public void SendReservationCancelled(Reservation reservation, decimal refundAmount) =>
        CancelledEmails.Add((reservation, refundAmount));
}

// Fake: lightweight in-memory store used to test full reservation flows without a real database
public class InMemoryReservationFake : IReservationRepository
{
    private readonly List<Reservation> _list = [];
    private int _nextId = 1;

    public IReadOnlyList<Reservation> GetAll() => _list.ToList();
    public Reservation? GetById(int id) => _list.FirstOrDefault(r => r.Id == id);
    public IReadOnlyList<Reservation> GetByRoomAndDate(int roomId, DateOnly date) =>
        _list.Where(r => r.RoomId == roomId && r.BookingDate == date).ToList();

    public Reservation Save(Reservation reservation)
    {
        reservation.Id = _nextId++;
        _list.Add(reservation);
        return reservation;
    }

    public void Update(Reservation reservation)
    {
        int i = _list.FindIndex(r => r.Id == reservation.Id);
        if (i >= 0) _list[i] = reservation;
    }

    public void Clear()
    {
        _list.Clear();
        _nextId = 1;
    }
}
