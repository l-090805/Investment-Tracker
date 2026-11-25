namespace Investment_Tracker.Services.Forecasting
{
    /// Cele 6 caracteristici calculate din preturi pentru ziua d (identice cu ModelLab).
    /// Toate sunt relative (randamente / procente), deci functioneaza pentru orice asset.
    /// Pentru ziua d se folosesc DOAR preturile pana la d inclusiv.
    public static class PriceFeatures
    {
        /// Cate zile de istoric sunt necesare inainte de prima zi cu caracteristici.
        public const int Lookback = 30;

        public static double[] Build(IReadOnlyList<double> p, int d)
        {
            // Randamente logaritmice pe 1, 7 si 30 de zile
            var ret1 = Math.Log(p[d] / p[d - 1]);
            var ret7 = Math.Log(p[d] / p[d - 7]);
            var ret30 = Math.Log(p[d] / p[d - 30]);

            // Distanta fata de media ultimelor 20 de zile (ex. 0.05 = cu 5% peste medie)
            double ma20 = 0;
            for (var i = d - 19; i <= d; i++) ma20 += p[i];
            ma20 /= 20;
            var distMa20 = p[d] / ma20 - 1;

            // Volatilitatea: abaterea standard a randamentelor zilnice din ultimele 20 de zile
            var returns = new double[20];
            for (var k = 0; k < 20; k++)
                returns[k] = Math.Log(p[d - 19 + k] / p[d - 20 + k]);
            var mean = returns.Average();
            var vol20 = Math.Sqrt(returns.Average(r => (r - mean) * (r - mean)));

            // Panta trendului log-liniar pe ultimele 30 de zile
            var slope30 = LogSlope(p, d - 29, d);

            return new[] { ret1, ret7, ret30, distMa20, vol20, slope30 };
        }

        // Panta regresiei OLS a lui ln(pret) pe zilele [from, to]
        private static double LogSlope(IReadOnlyList<double> p, int from, int to)
        {
            var n = to - from + 1;
            var tMean = (n - 1) / 2.0;

            double yMean = 0;
            for (var i = 0; i < n; i++) yMean += Math.Log(p[from + i]);
            yMean /= n;

            double num = 0, den = 0;
            for (var i = 0; i < n; i++)
            {
                var y = Math.Log(p[from + i]);
                num += (i - tMean) * (y - yMean);
                den += (i - tMean) * (i - tMean);
            }
            return den == 0 ? 0 : num / den;
        }
    }

}
