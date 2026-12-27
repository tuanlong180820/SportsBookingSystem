namespace SportsBooking.Api.Modules.Bookings.Domain;

public static class BookingPricing
{
    public static decimal Calculate(decimal pricePerHour, TimeOnly start, TimeOnly end)
    {
        var duration = (decimal)(end.ToTimeSpan() - start.ToTimeSpan()).TotalHours;
        if (duration <= 0)
            throw new ArgumentException("Thời gian kết thúc phải sau thời gian bắt đầu.");

        if (pricePerHour < 0)
            throw new ArgumentException("Đơn giá không được âm.");

        return pricePerHour * duration;
    }
}
