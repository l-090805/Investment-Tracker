namespace Investment_Tracker.Entities
{
    // Un punct din predictia unui asset: estimarea pentru o zi viitoare.
    // Predictia e calculata o data pe zi si e comuna tuturor utilizatorilor care detin asset-ul.
    public class AssetForecast
    {
        public int id { get; set; }

        public int assetId { get; set; }
        public Asset asset { get; set; } = null!;

        public int step { get; set; }            // 1 = prima zi prezisa, 2 = a doua ...
        public DateOnly date { get; set; }       // ziua prezisa
        public decimal estimate { get; set; }    // pretul estimat de Random Forest
        public decimal lower { get; set; }       // limita de jos a intervalului 95%
        public decimal upper { get; set; }       // limita de sus a intervalului 95%
    }
}