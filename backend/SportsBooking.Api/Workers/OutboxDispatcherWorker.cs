using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SportsBooking.Api.Contracts;
using SportsBooking.Api.Data;

namespace SportsBooking.Api.Workers;

public class OutboxDispatcherWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxDispatcherWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                using var scope = scopeFactory.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
                var batch = await db.OutboxMessages
                    .Where(x => x.ProcessedAt == null && x.Attempts < 5)
                    .OrderBy(x => x.CreatedAt)
                    .Take(20)
                    .ToListAsync(stoppingToken);

                foreach (var message in batch)
                {
                    try
                    {
                        var payload = JsonSerializer.Deserialize<NotificationPayload>(message.Payload);
                        if (payload is not null)
                        {
                            db.Notifications.Add(new Notification
                            {
                                UserId = payload.UserId,
                                Title = payload.Title,
                                Message = payload.Message,
                                CreatedAt = DateTime.UtcNow
                            });
                        }
                        message.ProcessedAt = DateTime.UtcNow;
                    }
                    catch (Exception ex)
                    {
                        message.Attempts++;
                        logger.LogWarning(ex, "Không thể xử lý Outbox message {MessageId}", message.Id);
                    }
                }

                if (batch.Count > 0) await db.SaveChangesAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Lỗi khi xử lý Outbox.");
            }

            await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
        }
    }
}
