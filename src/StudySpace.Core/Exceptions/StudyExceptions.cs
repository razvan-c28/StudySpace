namespace StudySpace.Core.Exceptions;

public class ReservationValidationException : Exception
{
    public ReservationValidationException(string message) : base(message) { }
}

public class StudyRoomNotFoundException : Exception
{
    public StudyRoomNotFoundException(int roomId) : base($"Study room with id {roomId} was not found.") { }
}

public class ReservationNotFoundException : Exception
{
    public ReservationNotFoundException(int id) : base($"Reservation with id {id} was not found.") { }
}

public class SlotUnavailableException : Exception
{
    public SlotUnavailableException(string message) : base(message) { }
}

public class BillingFailedException : Exception
{
    public BillingFailedException(string message) : base(message) { }
}

public class CancellationNotAllowedException : Exception
{
    public CancellationNotAllowedException(string message) : base(message) { }
}
