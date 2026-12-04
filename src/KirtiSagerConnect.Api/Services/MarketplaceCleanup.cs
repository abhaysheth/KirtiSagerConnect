using KirtiSagerConnect.Infrastructure.Services;
namespace KirtiSagerConnect.Api.Services;
public sealed class MarketplaceCleanup(IServiceScopeFactory scopes,ILogger<MarketplaceCleanup> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct) {
        using var timer=new PeriodicTimer(TimeSpan.FromHours(1));
        do {
            try { using var scope=scopes.CreateScope(); await scope.ServiceProvider.GetRequiredService<MarketplaceImageService>().Cleanup(ct); }
            catch(OperationCanceledException) when(ct.IsCancellationRequested) { break; }
            catch(Exception) { logger.LogWarning("Marketplace file cleanup failed; it will retry next hour."); }
        } while(await timer.WaitForNextTickAsync(ct));
    }
}
