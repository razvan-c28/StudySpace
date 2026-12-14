using StudySpace.Core.Interfaces;
using StudySpace.Core.Models;

namespace StudySpace.Core.Infrastructure;

// static campus study room catalog so the demo works out of the box without a database
public class InMemoryStudyRoomRepository : IStudyRoomRepository
{
    private readonly List<StudyRoom> _rooms =
    [
        new StudyRoom
        {
            Id = 1,
            Code = "A101",
            Name = "A101 - Quiet Study Pod",
            Category = SpaceCategory.QuietPod,
            HourlyRate = 20m,
            Capacity = 2,
            EquipmentNote = "Soundproof booth with whiteboard and power outlets"
        },
        new StudyRoom
        {
            Id = 2,
            Code = "A102",
            Name = "A102 - Reading Cabin",
            Category = SpaceCategory.QuietPod,
            HourlyRate = 25m,
            Capacity = 2,
            EquipmentNote = "Window desk with reading lamps and fast Wi-Fi"
        },
        new StudyRoom
        {
            Id = 3,
            Code = "B201",
            Name = "B201 - Team Room North",
            Category = SpaceCategory.GroupRoom,
            HourlyRate = 45m,
            Capacity = 6,
            EquipmentNote = "Round table with 55 inch screen and HDMI dock"
        },
        new StudyRoom
        {
            Id = 4,
            Code = "B202",
            Name = "B202 - Project Room South",
            Category = SpaceCategory.GroupRoom,
            HourlyRate = 55m,
            Capacity = 8,
            EquipmentNote = "Large table, wall whiteboard and ceiling projector"
        },
        new StudyRoom
        {
            Id = 5,
            Code = "C301",
            Name = "C301 - Presentation Lab",
            Category = SpaceCategory.LabRoom,
            HourlyRate = 80m,
            Capacity = 12,
            EquipmentNote = "Smart board, audio system and rehearsal seating"
        }
    ];

    public IReadOnlyList<StudyRoom> GetAll() => _rooms;

    public StudyRoom? GetById(int id) => _rooms.FirstOrDefault(r => r.Id == id);
}

// in-memory reservation store with a standard lock for thread safety across HTTP calls
public class InMemoryReservationRepository : IReservationRepository
{
    private readonly object _lock = new();
    private readonly List<Reservation> _reservations = [];
    private int _nextId = 1;

    public IReadOnlyList<Reservation> GetAll()
    {
        lock (_lock)
        {
            return _reservations.ToList();
        }
    }

    public Reservation? GetById(int id)
    {
        lock (_lock)
        {
            return _reservations.FirstOrDefault(r => r.Id == id);
        }
    }

    public IReadOnlyList<Reservation> GetByRoomAndDate(int roomId, DateOnly date)
    {
        lock (_lock)
        {
            return _reservations.Where(r => r.RoomId == roomId && r.BookingDate == date).ToList();
        }
    }

    public Reservation Save(Reservation reservation)
    {
        lock (_lock)
        {
            reservation.Id = _nextId++;
            _reservations.Add(reservation);
            return reservation;
        }
    }

    public void Update(Reservation reservation)
    {
        lock (_lock)
        {
            int index = _reservations.FindIndex(r => r.Id == reservation.Id);
            if (index >= 0)
                _reservations[index] = reservation;
        }
    }

    public void Clear()
    {
        lock (_lock)
        {
            _reservations.Clear();
            _nextId = 1;
        }
    }
}

public class DemoBillingGateway : IBillingGateway
{
    public bool Charge(string email, decimal amount, string referenceCode) => amount > 0m;

    public bool Refund(string email, decimal amount, string referenceCode) => amount >= 0m;
}

public class DemoEmailDispatcher : IEmailDispatcher
{
    public void SendReservationConfirmed(Reservation reservation)
    {
        // demo placeholder for email delivery
    }

    public void SendReservationCancelled(Reservation reservation, decimal refundAmount)
    {
        // demo placeholder for email delivery
    }
}
