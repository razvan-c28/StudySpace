using StudySpace.Core.Models;

namespace StudySpace.Core.Interfaces;

public interface IStudyRoomRepository
{
    IReadOnlyList<StudyRoom> GetAll();
    StudyRoom? GetById(int id);
}

public interface IReservationRepository
{
    IReadOnlyList<Reservation> GetAll();
    Reservation? GetById(int id);
    IReadOnlyList<Reservation> GetByRoomAndDate(int roomId, DateOnly date);
    Reservation Save(Reservation reservation);
    void Update(Reservation reservation);
    void Clear();
}

public interface IBillingGateway
{
    bool Charge(string email, decimal amount, string referenceCode);
    bool Refund(string email, decimal amount, string referenceCode);
}

public interface IEmailDispatcher
{
    void SendReservationConfirmed(Reservation reservation);
    void SendReservationCancelled(Reservation reservation, decimal refundAmount);
}

public interface ITimeProvider
{
    DateTime Now { get; }
}

public class SystemTimeProvider : ITimeProvider
{
    public DateTime Now => DateTime.Now;
}
