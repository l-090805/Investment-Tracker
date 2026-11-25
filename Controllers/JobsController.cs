using Investment_Tracker.Services;
using Microsoft.AspNetCore.Mvc;

namespace Investment_Tracker.Controllers;

// Endpoint-uri apelate de cron-job.org, protejate cu o cheie secreta.
[ApiController]
[Route("api/jobs")]
public class JobsController : ControllerBase
{
    private readonly PriceRefreshService _refresh;
    private readonly ForecastBackgroundRunner _forecastRunner;
    private readonly IConfiguration _config;

    public JobsController(PriceRefreshService refresh, ForecastBackgroundRunner forecastRunner, IConfiguration config)
    {
        _refresh = refresh;
        _forecastRunner = forecastRunner;
        _config = config;
    }

    // La 15 minute: actualizeaza preturile, apoi porneste predictiile in fundal
    [HttpPost("refresh-prices")]
    public async Task<IActionResult> RefreshPrices()
    {
        if (!IsAuthorized())
            return Unauthorized("invalid job key");

        var prices = await _refresh.RefreshHeldAssetsAsync();
        var forecastStarted = _forecastRunner.TryStart();

        return Ok(new { prices, forecastStarted });
    }

    // Pentru testare: calculeaza predictiile acum si asteapta rezultatul
    [HttpPost("refresh-forecasts")]
    public async Task<IActionResult> RefreshForecasts([FromServices] ForecastJobService forecasts)
    {
        if (!IsAuthorized())
            return Unauthorized("invalid job key");

        var processed = await forecasts.RunAsync(HttpContext.RequestAborted);
        return Ok(new { processed });
    }

    private bool IsAuthorized()
    {
        var expectedKey = _config["Jobs:Key"];
        var providedKey = Request.Headers["X-Job-Key"].FirstOrDefault();
        return !string.IsNullOrEmpty(expectedKey) && providedKey == expectedKey;
    }
}