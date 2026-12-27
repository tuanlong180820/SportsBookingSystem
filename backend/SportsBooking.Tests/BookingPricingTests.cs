using SportsBooking.Api.Modules.Bookings.Domain;
using Xunit;

namespace SportsBooking.Tests;

public class BookingPricingTests
{
    [Fact]
    public void Calculate_OneHour_ReturnsHourlyPrice()
    {
        var total = BookingPricing.Calculate(120_000m, new TimeOnly(18, 0), new TimeOnly(19, 0));
        Assert.Equal(120_000m, total);
    }

    [Fact]
    public void Calculate_TwoHours_ReturnsTwiceHourlyPrice()
    {
        var total = BookingPricing.Calculate(100_000m, new TimeOnly(18, 0), new TimeOnly(20, 0));
        Assert.Equal(200_000m, total);
    }

    [Fact]
    public void Calculate_InvalidTimeRange_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            BookingPricing.Calculate(100_000m, new TimeOnly(20, 0), new TimeOnly(19, 0)));
    }
}
