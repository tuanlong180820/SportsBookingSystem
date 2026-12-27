
using Microsoft.AspNetCore.Mvc;
using SportsBooking.Api.Modules.Administration.Services;

namespace SportsBooking.Api.Modules.Administration.Controllers;

[ApiController]
[Route("api/maintenance")]
public class MaintenanceController(
    MaintenanceService maintenanceService,
    IConfiguration configuration,
    ILogger<MaintenanceController> logger) : ControllerBase
{
    // Endpoint dành cho Vercel Cron.
    [HttpGet("run")]
    public async Task<IActionResult> RunFromCron(
        CancellationToken cancellationToken)
    {
        var expectedSecret = configuration["CRON_SECRET"];
        var authorization = Request.Headers.Authorization.ToString();
        var expectedAuthorization = $"Bearer {expectedSecret}";

        if (string.IsNullOrWhiteSpace(expectedSecret) ||
            !string.Equals(
                authorization,
                expectedAuthorization,
                StringComparison.Ordinal))
        {
            return Unauthorized(new
            {
                message = "Không có quyền thực hiện bảo trì."
            });
        }

        return await ExecuteMaintenanceAsync(cancellationToken);
    }

    // Giữ endpoint POST hiện tại để kiểm thử hoặc gọi thủ công.
    [HttpPost("run")]
    public async Task<IActionResult> RunManually(
        CancellationToken cancellationToken)
    {
        var expectedSecret = configuration["Maintenance:Secret"];
        var providedSecret =
            Request.Headers["X-Maintenance-Secret"].ToString();

        if (string.IsNullOrWhiteSpace(expectedSecret) ||
            string.IsNullOrWhiteSpace(providedSecret) ||
            !string.Equals(
                expectedSecret,
                providedSecret,
                StringComparison.Ordinal))
        {
            return Unauthorized(new
            {
                message = "Không có quyền thực hiện bảo trì."
            });
        }

        return await ExecuteMaintenanceAsync(cancellationToken);
    }

    private async Task<IActionResult> ExecuteMaintenanceAsync(
        CancellationToken cancellationToken)
    {
        try
        {
            var expired = await maintenanceService.ExpireBookingsAsync(
                cancellationToken);

            var processed = await maintenanceService.ProcessOutboxAsync(
                cancellationToken);

            logger.LogInformation(
                "Maintenance completed. Expired reservations: {Expired}, processed outbox: {Processed}",
                expired,
                processed);

            return Ok(new
            {
                message = "Maintenance completed.",
                expiredReservations = expired,
                processedOutboxMessages = processed,
                executedAt = DateTime.UtcNow
            });
        }
        catch (OperationCanceledException)
            when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Maintenance execution failed.");

            return StatusCode(500, new
            {
                message = "Không thể hoàn thành tác vụ bảo trì."
            });
        }
    }
}
