
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SportsBooking.Api.Contracts;
using SportsBooking.Api.Data;

namespace SportsBooking.Api.Modules.Administration.Services;

public class MaintenanceService(AppDbContext db)
{
    public async Task<int> ExpireBookingsAsync(
        CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var expiredReservations = await db.SlotReservations
            .Where(x =>
                x.Status == ReservationStatuses.Held &&
                x.ExpiresAt <= now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, ReservationStatuses.Expired),
                cancellationToken);

        await db.Bookings
            .Where(x =>
                x.Status == BookingStatuses.Held &&
                x.HoldExpiresAt <= now)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.Status, BookingStatuses.Expired)
                .SetProperty(x => x.HoldExpiresAt, (DateTime?)null),
                cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return expiredReservations;
    }

    public async Task<int> ProcessOutboxAsync(
        CancellationToken cancellationToken = default)
    {
        var processed = 0;

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var messages = await db.OutboxMessages
            .FromSqlRaw("""
                SELECT *
                FROM "shared"."OutboxMessages"
                WHERE "ProcessedAt" IS NULL
                  AND "Attempts" < 5
                ORDER BY "CreatedAt"
                LIMIT 20
                FOR UPDATE SKIP LOCKED
                """)
            .ToListAsync(cancellationToken);

        foreach (var message in messages)
        {
            try
            {
                var payload =
                    JsonSerializer.Deserialize<NotificationPayload>(
                        message.Payload);

                if (payload is null)
                    throw new InvalidOperationException(
                        "Outbox payload không hợp lệ.");

                db.Notifications.Add(new Notification
                {
                    UserId = payload.UserId,
                    Title = payload.Title,
                    Message = payload.Message,
                    CreatedAt = DateTime.UtcNow
                });

                message.ProcessedAt = DateTime.UtcNow;
                processed++;
            }
            catch (JsonException)
            {
                message.Attempts++;
            }
            catch (InvalidOperationException)
            {
                message.Attempts++;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return processed;
    }
}
