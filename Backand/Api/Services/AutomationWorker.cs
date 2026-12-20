using Application.Features.Automation;
using MediatR;

namespace Api.Services;

/// <summary>Runs <see cref="RunAutomationCommand"/> periodically. Configure via Automation:Enabled / Automation:IntervalMinutes.</summary>
public sealed class AutomationWorker(IServiceScopeFactory scopes, IConfiguration configuration, ILogger<AutomationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue("Automation:Enabled", true)) { logger.LogInformation("Automation worker disabled."); return; }
        var interval = TimeSpan.FromMinutes(Math.Max(1, configuration.GetValue("Automation:IntervalMinutes", 60)));
        try { await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken); } catch (OperationCanceledException) { return; }
        using var timer = new PeriodicTimer(interval);
        do
        {
            try
            {
                await using var scope = scopes.CreateAsyncScope();
                var result = await scope.ServiceProvider.GetRequiredService<ISender>().Send(new RunAutomationCommand(), stoppingToken);
                logger.LogInformation("Automation run: {Debt} debt reminders, {Leads} lead follow-ups.", result.DebtReminders, result.LeadFollowUps);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { return; }
            catch (Exception ex) { logger.LogError(ex, "Automation run failed."); }
        } while (await WaitAsync(timer, stoppingToken));
    }

    private static async Task<bool> WaitAsync(PeriodicTimer timer, CancellationToken ct) { try { return await timer.WaitForNextTickAsync(ct); } catch (OperationCanceledException) { return false; } }
}
