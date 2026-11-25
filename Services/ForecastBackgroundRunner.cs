namespace Investment_Tracker.Services;

// Ruleaza calculul predictiilor in fundal, ca request-ul jobului sa raspunda imediat
// (cron-job.org are timeout, iar pe serverul gratuit Render calculul poate dura).
public class ForecastBackgroundRunner
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILogger<ForecastBackgroundRunner> _logger;
    private readonly SemaphoreSlim _running = new(1, 1);   // un singur calcul odata

    public ForecastBackgroundRunner(IServiceScopeFactory scopes, ILogger<ForecastBackgroundRunner> logger)
    {
        _scopes = scopes;
        _logger = logger;
    }

    /// Porneste calculul. Intoarce false daca un calcul ruleaza deja.
    public bool TryStart()
    {
        if (!_running.Wait(0))
            return false;

        _ = Task.Run(async () =>
        {
            try
            {
                // Scope nou = AppDbContext nou (request-ul care a pornit calculul s-a terminat deja)
                using var scope = _scopes.CreateScope();
                var service = scope.ServiceProvider.GetRequiredService<ForecastJobService>();
                var processed = await service.RunAsync();
                _logger.LogInformation("Forecast job finished: {Count} assets updated", processed);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Forecast job failed");
            }
            finally
            {
                _running.Release();
            }
        });

        return true;
    }
}