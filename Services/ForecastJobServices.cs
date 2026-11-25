using Investment_Tracker.Data;
using Investment_Tracker.Entities;
using Investment_Tracker.Services.Forecasting;
using Microsoft.EntityFrameworkCore;

namespace Investment_Tracker.Services;

// Calculeaza predictiile Random Forest pentru asset-urile detinute si le salveaza in baza de date.
//  - predictia: o data pe zi pentru fiecare asset
//  - acuratetea (backtest): o data pe saptamana, fiindca e calculul cel mai costisitor
public class ForecastJobService
{
    public const int HistoryCalendarDays = 730;    // ~2 ani de istoric: destule exemple pentru Random Forest
    public const int HorizonCalendarDays = 7;      // prezicem o saptamana
    public const int AccuracyRefreshDays = 7;      // backtest-ul se reface saptamanal

    private readonly AppDbContext _db;
    private readonly ILogger<ForecastJobService> _logger;

    public ForecastJobService(AppDbContext db, ILogger<ForecastJobService> logger)
    {
        _db = db;
        _logger = logger;
    }

    /// Intoarce cate asset-uri au fost actualizate.
    public async Task<int> RunAsync(CancellationToken ct = default)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var heldIds = await _db.Investments.Select(i => i.assetId).Distinct().ToListAsync(ct);
        var assets = await _db.Assets.Where(a => heldIds.Contains(a.id)).ToListAsync(ct);

        var processed = 0;
        foreach (var asset in assets)
        {
            ct.ThrowIfCancellationRequested();

            var needsForecast = asset.forecastGeneratedOn != today;
            var needsAccuracy = asset.accuracyCheckedOn is null
                                || asset.accuracyCheckedOn.Value.AddDays(AccuracyRefreshDays) <= today;

            if (!needsForecast && !needsAccuracy)
                continue;

            try
            {
                if (await ProcessAsync(asset, today, needsForecast, needsAccuracy, ct))
                    processed++;
            }
            catch (Exception ex)
            {
                // O eroare la un asset nu le opreste pe celelalte
                _logger.LogWarning(ex, "Forecast failed for {Code}", asset.code);
            }
        }

        return processed;
    }

    private async Task<bool> ProcessAsync(
        Asset asset, DateOnly today, bool needsForecast, bool needsAccuracy, CancellationToken ct)
    {
        var tradesOnWeekends = asset.category == "Crypto";

        // Preturile zilnice, cronologic. La actiuni scoatem weekendul
        // (jobul de preturi scrie si sambata/duminica pretul de vineri).
        var history = await _db.PriceHistory
            .Where(p => p.assetId == asset.id && p.date <= today)
            .OrderBy(p => p.date)
            .Select(p => new { p.date, p.close })
            .ToListAsync(ct);

        var closes = history
            .Where(p => p.close > 0 && (tradesOnWeekends || !IsWeekend(p.date)))
            .Select(p => (double)p.close)
            .ToArray();

        // Zilele prezise: urmatoarele 7 zile la crypto, doar zilele de bursa la actiuni
        var futureDates = Enumerable.Range(1, HorizonCalendarDays)
            .Select(i => today.AddDays(i))
            .Where(d => tradesOnWeekends || !IsWeekend(d))
            .ToList();
        var steps = futureDates.Count;

        if (closes.Length < RandomForestForecaster.RequiredPrices(steps))
        {
            _logger.LogInformation("Forecast {Code}: not enough history yet ({Count} prices)", asset.code, closes.Length);
            return false;
        }

        if (needsForecast)
        {
            var forecast = RandomForestForecaster.Predict(closes, steps);
            if (forecast is null)
                return false;

            // Inlocuim predictia veche (intai stergem, apoi adaugam, din cauza indexului unic)
            var old = await _db.AssetForecasts.Where(f => f.assetId == asset.id).ToListAsync(ct);
            _db.AssetForecasts.RemoveRange(old);
            await _db.SaveChangesAsync(ct);

            for (var h = 0; h < steps; h++)
            {
                _db.AssetForecasts.Add(new AssetForecast
                {
                    assetId = asset.id,
                    step = h + 1,
                    date = futureDates[h],
                    estimate = ToDecimal(forecast.Estimates[h]),
                    lower = ToDecimal(forecast.Lower[h]),
                    upper = ToDecimal(forecast.Upper[h]),
                });
            }

            asset.forecastGeneratedOn = today;
            asset.forecastVolatility = ToDecimal(forecast.DailyVolatility);
        }

        if (needsAccuracy)
        {
            var accuracy = RandomForestForecaster.Backtest(closes, steps);
            if (accuracy is not null)
            {
                asset.modelMape = Math.Round((decimal)accuracy.ModelMape, 4);
                asset.naiveMape = Math.Round((decimal)accuracy.NaiveMape, 4);
                asset.accuracyCheckedOn = today;
            }
        }

        await _db.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Forecast {Code}: {Steps} days, model MAPE {Model}%, naive MAPE {Naive}%",
            asset.code, steps, asset.modelMape, asset.naiveMape);

        return true;
    }

    private static decimal ToDecimal(double value) => Math.Round((decimal)value, 8);

    private static bool IsWeekend(DateOnly d) =>
        d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday;
}