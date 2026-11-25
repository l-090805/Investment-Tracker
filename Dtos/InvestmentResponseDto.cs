namespace Investment_Tracker.Dtos
{
    public class InvestmentResponseDto
    {
        public int Id { get; set; }
        public string AssetCode { get; set; } = null!;
        public string AssetName { get; set; } = null!;          

        public decimal Quantity { get; set; }
        public decimal BuyPrice { get; set; }
        public DateOnly BuyDate { get; set; }

        public decimal CurrentPrice { get; set; }
        public DateTime? PriceUpdatedAt { get; set; }            
        public decimal CostBasis { get; set; }
        public decimal CurrentValue { get; set; }
        public decimal PnlUsd { get; set; }
        public decimal PnlPct { get; set; }


        public List<DateOnly> ChartDates { get; set; } = new();
        public List<decimal> ChartPrices { get; set; } = new();

        // NOU: sectiunea de predictie (Random Forest)
        public List<DateOnly> RecentDates { get; set; } = new();       // ultimele 30 de zile
        public List<decimal> RecentPrices { get; set; } = new();

        public List<DateOnly> ForecastDates { get; set; } = new();     // zilele prezise
        public List<decimal> ForecastEstimate { get; set; } = new();   // pretul estimat de model
        public List<decimal> ForecastLower { get; set; } = new();      // limita de jos (95%)
        public List<decimal> ForecastUpper { get; set; } = new();      // limita de sus (95%)

        public decimal? ForecastEstimateEnd { get; set; }   // estimarea pentru ultima zi prezisa
        public decimal? ForecastLowEnd { get; set; }
        public decimal? ForecastHighEnd { get; set; }
        public decimal? ForecastChangePct { get; set; }     // estimarea fata de pretul de azi, in %

        public decimal? ModelMape { get; set; }             // eroarea Random Forest din backtest, %
        public decimal? NaiveMape { get; set; }             // eroarea modelului naiv, %
        public string ForecastModel { get; set; } = "Random Forest";
    }
}
