using Microsoft.EntityFrameworkCore;
using SportsBooking.Api.Data;

namespace SportsBooking.Api.Workers;

public class BookingExpirationWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<BookingExpirationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var now = DateTime.UtcNow;

                await db.SlotReservations
                    .Where(x => x.Status == ReservationStatuses.Held && x.ExpiresAt <= now)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.Status, ReservationStatuses.Expired), stoppingToken);

                await db.Bookings
                    .Where(x => x.Status == BookingStatuses.Held && x.HoldExpiresAt <= now)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(x => x.Status, BookingStatuses.Expired)
                        .SetProperty(x => x.HoldExpiresAt, (DateTime?)null), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi giải phóng lượt giữ chỗ hết hạn.");
            }

            await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
        }
    }
}
