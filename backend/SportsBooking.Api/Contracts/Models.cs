using System.ComponentModel.DataAnnotations;

namespace SportsBooking.Api.Contracts;

public record UserDto(Guid Id, string FullName, string Email, string Role);
public record AuthResponse(string Token, UserDto User);

public class RegisterRequest
{
    [Required, StringLength(150, MinimumLength = 2)]
    public string FullName { get; set; } = "";
    [Required, EmailAddress]
    public string Email { get; set; } = "";
    [Required, MinLength(8)]
    public string Password { get; set; } = "";
}

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";
    [Required]
    public string Password { get; set; } = "";
}

public class CourtRequest
{
    [Required, StringLength(120)]
    public string Name { get; set; } = "";
    [Required]
    public string Type { get; set; } = "Football";
    public string Location { get; set; } = "";
    public string Description { get; set; } = "";
    [Range(0, 100000000)]
    public decimal PricePerHour { get; set; }
    public string Status { get; set; } = "ACTIVE";
}

public record CourtDto(
    Guid Id, string Name, string Type, string Location,
    string Description, decimal PricePerHour, string Status);

public record AvailableSlotDto(
    Guid Id, string StartTime, string EndTime, bool IsAvailable);

public class CreateBookingRequest
{
    [Required]
    public Guid CourtId { get; set; }
    [Required]
    public Guid SlotId { get; set; }
    [Required]
    public DateOnly BookingDate { get; set; }
}

public record BookingDto(
    Guid Id, string Code, Guid CourtId, string CourtName,
    Guid SlotId, string SlotText, DateOnly BookingDate,
    string Status, decimal TotalPrice, DateTime CreatedAt,
    DateTime? HoldExpiresAt, string CustomerName, string CustomerEmail);

public record ReportSummaryDto(
    int TotalCourts, int ActiveCourts, int TotalBookings,
    int ConfirmedBookings, int HeldBookings, decimal Revenue);

public record NotificationDto(Guid Id, string Title, string Message, bool IsRead, DateTime CreatedAt);

public record NotificationPayload(Guid UserId, string Title, string Message);


public class TimeSlotRequest
{
    public TimeOnly StartTime { get; set; }
    public TimeOnly EndTime { get; set; }
}

public record TimeSlotDto(Guid Id, string StartTime, string EndTime, bool IsActive);

public class CourtBlockRequest
{
    [Required]
    public Guid CourtId { get; set; }
    [Required]
    public DateOnly BookingDate { get; set; }
    public Guid? SlotId { get; set; }
    [Required, StringLength(250)]
    public string Reason { get; set; } = "";
}

public record CourtBlockDto(Guid Id, Guid CourtId, string CourtName, DateOnly BookingDate, Guid? SlotId, string Reason);
