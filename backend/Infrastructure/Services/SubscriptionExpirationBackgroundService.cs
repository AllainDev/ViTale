using Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Services;

/// <summary>
/// Periodically scans for Active premium subscriptions whose ExpiresAt has passed
/// and marks them Expired. Drives the "no grace period" rule from the spec.
/// </summary>
public class SubscriptionExpirationBackgroundService : BackgroundService
{
    private readonly IServiceProvider _services;
    private readonly ILogger<SubscriptionExpirationBackgroundService> _logger;
    private readonly TimeSpan _interval;

    public SubscriptionExpirationBackgroundService(
        IServiceProvider services,
        ILogger<SubscriptionExpirationBackgroundService> logger,
        Microsoft.Extensions.Configuration.IConfiguration config)
    {
        _services = services;
        _logger = logger;
        var minutes = config.GetValue<int?>("Subscription:ExpirationIntervalMinutes") ?? 5;
        _interval = TimeSpan.FromMinutes(minutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "SubscriptionExpirationBackgroundService started; interval = {Interval}", _interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await using var scope = _services.CreateAsyncScope();
                var subService = scope.ServiceProvider.GetRequiredService<ISubscriptionService>();
                var expired = await subService.ExpireOverdueAsync(stoppingToken);
                if (expired > 0)
                {
                    _logger.LogInformation("Expired {Count} subscription(s)", expired);
                }
            }
            catch (OperationCanceledException) { /* shutting down */ }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Subscription expiration sweep failed; will retry");
            }

            try
            {
                await Task.Delay(_interval, stoppingToken);
            }
            catch (OperationCanceledException) { /* shutting down */ }
        }
    }
}