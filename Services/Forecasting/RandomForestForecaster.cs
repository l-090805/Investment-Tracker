namespace Investment_Tracker.Services.Forecasting
{
    public record ForecastResult(double[] Estimates, double[] Lower, double[] Upper, double DailyVolatility);

    public record AccuracyResult(double ModelMape, double NaiveMape, int Tests);

    /// Predictie "direct multi-horizon": cate un Random Forest pentru fiecare pas h = 1..steps.
    /// Modelul h invata: caracteristicile zilei d  ->  randamentul ln(pret[d+h] / pret[d]).
    /// Pretul estimat = pretul de azi * e^(randamentul prezis).
    /// Conul (95%) se calculeaza din volatilitate, in jurul estimarii.
    public static class RandomForestForecaster
    {
        public const int MinTrainSamples = 100;
        public const int VolatilityWindow = 60;
        private const double Z = 1.96;

        // Parametrii modelului (aceiasi ca in ModelLab)
        private const int MaxDepth = 4;
        private const int MinLeaf = 15;
        private const int FeaturesPerSplit = 3;
        private const int Seed = 42;

        /// Cate preturi sunt necesare ca sa putem face o predictie pe 'steps' pasi.
        public static int RequiredPrices(int steps) => PriceFeatures.Lookback + MinTrainSamples + steps + 1;

        /// closes = preturile zilnice (cronologic), ultimul = azi.
        /// steps  = cate zile de tranzactionare prezicem (7 la crypto, 5 la actiuni).
        public static ForecastResult? Predict(double[] closes, int steps, int trees = 100)
        {
            if (closes.Length < RequiredPrices(steps))
                return null;

            var today = closes.Length - 1;
            var current = closes[today];

            // Caracteristicile se calculeaza o singura data, pentru toate zilele
            var features = new double[today + 1][];
            for (var d = PriceFeatures.Lookback; d <= today; d++)
                features[d] = PriceFeatures.Build(closes, d);

            var sigma = DailyVolatility(closes, VolatilityWindow);

            var estimates = new double[steps];
            var lower = new double[steps];
            var upper = new double[steps];

            for (var h = 1; h <= steps; h++)
            {
                var predictedReturn = PredictReturn(closes, features, today, h, trees);

                estimates[h - 1] = current * Math.Exp(predictedReturn);
                var spread = Z * sigma * Math.Sqrt(h);
                lower[h - 1] = estimates[h - 1] * Math.Exp(-spread);
                upper[h - 1] = estimates[h - 1] * Math.Exp(spread);
            }

            return new ForecastResult(estimates, lower, upper, sigma);
        }

        /// Testeaza modelul pe trecut (walk-forward), ca in ModelLab:
        /// la fiecare punct de test modelul vede doar trecutul si prezice urmatorii 'steps' pasi.
        /// Intoarce eroarea medie (MAPE) a modelului si a modelului naiv, pe aceleasi zile.
        public static AccuracyResult? Backtest(double[] closes, int steps, int testPoints = 10, int trees = 50)
        {
            var modelErrors = new List<double>();
            var naiveErrors = new List<double>();
            var tests = 0;

            // Punctele de test sunt la distanta 'steps' unul de altul (testele nu se suprapun),
            // iar ultimul are deja rezultatul complet cunoscut.
            for (var k = testPoints; k >= 1; k--)
            {
                var today = closes.Length - 1 - steps * k;
                if (today + 1 < RequiredPrices(steps))
                    continue;

                var forecast = Predict(closes[..(today + 1)], steps, trees);
                if (forecast is null)
                    continue;

                for (var h = 1; h <= steps; h++)
                {
                    var actual = closes[today + h];
                    modelErrors.Add(Math.Abs(actual - forecast.Estimates[h - 1]) / actual);
                    naiveErrors.Add(Math.Abs(actual - closes[today]) / actual);
                }
                tests++;
            }

            if (tests == 0)
                return null;

            return new AccuracyResult(modelErrors.Average() * 100, naiveErrors.Average() * 100, tests);
        }

        // Antreneaza Random Forest-ul pentru pasul h, doar pe zilele cu rezultat cunoscut azi
        // (d + h <= today), si prezice randamentul pentru azi.
        private static double PredictReturn(double[] closes, double[][] features, int today, int h, int trees)
        {
            var lastLabeled = today - h;
            var count = lastLabeled - PriceFeatures.Lookback + 1;

            var x = new double[count][];
            var y = new double[count];
            for (var k = 0; k < count; k++)
            {
                var d = PriceFeatures.Lookback + k;
                x[k] = features[d];
                y[k] = Math.Log(closes[d + h] / closes[d]);
            }

            var forest = new RandomForestRegressor(trees, MaxDepth, MinLeaf, FeaturesPerSplit, Seed);
            forest.Fit(x, y);
            return forest.Predict(features[today]);
        }

        // Abaterea standard a randamentelor zilnice din ultimele 'window' zile
        private static double DailyVolatility(double[] closes, int window)
        {
            var count = Math.Min(window, closes.Length - 1);
            var returns = new double[count];
            for (var k = 0; k < count; k++)
            {
                var i = closes.Length - count + k;
                returns[k] = Math.Log(closes[i] / closes[i - 1]);
            }

            var mean = returns.Average();
            return Math.Sqrt(returns.Sum(r => (r - mean) * (r - mean)) / (returns.Length - 1));
        }
    }

}
