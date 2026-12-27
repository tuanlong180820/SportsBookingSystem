namespace SportsBooking.Api.Data;

public static class Roles
{
    public const string Customer = "Customer";
    public const string CourtManager = "CourtManager";
    public const string Administrator = "Administrator";
}

public static class BookingStatuses
{
    public const string Held = "HELD";
    public const string Confirmed = "CONFIRMED";
    public const string Expired = "EXPIRED";
    public const string Cancelled = "CANCELLED";
    public const string Failed = "FAILED";
}

public static class ReservationStatuses
{
    public const string Held = "HELD";
    public const string Confirmed = "CONFIRMED";
    public const string Expired = "EXPIRED";
    public const string Cancelled = "CANCELLED";
}

public class AppUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = Roles.Customer;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Court
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Type { get; set; } = "Football";
    public string Location { get; set; } = "";
    public string Description { get; set; } = "";
    public decimal PricePerHour { get; set; }
    public string Status { get; set; } = "ACTIVE";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class TimeSlot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
    public bool IsActive { get; set; } = true;
}

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Code { get; set; } = "";
    public Guid UserId { get; set; }
    public Guid CourtId { get; set; }
    public Guid SlotId { get; set; }
    public DateOnly BookingDate { get; set; }
    public string Status { get; set; } = BookingStatuses.Held;
    public decimal TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? HoldExpiresAt { get; set; }
    public AppUser? User { get; set; }
    public Court? Court { get; set; }
    public TimeSlot? TimeSlot { get; set; }
}

public class SlotReservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BookingId { get; set; }
    public Guid CourtId { get; set; }
    public Guid SlotId { get; set; }
    public DateOnly BookingDate { get; set; }
    public string Status { get; set; } = ReservationStatuses.Held;
    public DateTime? ExpiresAt { get; set; }
}

public class Payment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BookingId { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; } = "MOCK";
    public string Status { get; set; } = "SUCCEEDED";
    public string ProviderTransactionId { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Notification
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid UserId { get; set; }
    public string Title { get; set; } = "";
    public string Message { get; set; } = "";
    public bool IsRead { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class OutboxMessage
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string EventType { get; set; } = "";
    public string Payload { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
    public int Attempts { get; set; }
}


public class CourtBlock
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CourtId { get; set; }
    public DateOnly BookingDate { get; set; }
    public Guid? SlotId { get; set; } // null = khóa toàn bộ sân trong ngày
    public string Reason { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Court? Court { get; set; }
}
