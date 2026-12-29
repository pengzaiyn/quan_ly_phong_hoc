using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using QLPhongHoc_VietMy.Services;

namespace QLPhongHoc_VietMy.Services;

public sealed class VietMyScheduleSyncBackgroundService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly TimeSpan _interval;

    public VietMyScheduleSyncBackgroundService(IServiceScopeFactory scopeFactory, IConfiguration config)
    {
        _scopeFactory = scopeFactory;
        var minutes = config.GetValue<int?>("VietMyScheduleApi:SyncIntervalMinutes") ?? 180;
        if (minutes < 15) minutes = 15;
        _interval = TimeSpan.FromMinutes(minutes);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await RunSyncOnceAsync(stoppingToken);

        using var timer = new PeriodicTimer(_interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await RunSyncOnceAsync(stoppingToken);
        }
    }

    private async Task RunSyncOnceAsync(CancellationToken ct)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var syncService = scope.ServiceProvider.GetRequiredService<VietMyScheduleSyncService>();
            await syncService.SyncWindowAsync(null, ct);
        }
        catch
        {
        }
    }
}

