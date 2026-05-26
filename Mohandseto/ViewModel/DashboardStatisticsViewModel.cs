namespace Mohandseto.ViewModel
{
    public class DashboardStatisticsViewModel
    {
        public int TotalAqars { get; set; }
        public int FeaturedAqars { get; set; }
        public int PurchaseRequests { get; set; }
        public int MarketingRequests { get; set; }
        public List<DashboardStatRow> ByType { get; set; } = new();
        public List<DashboardStatRow> ByOfferType { get; set; } = new();
        public List<DashboardStatRow> ByTarget { get; set; } = new();
        public List<DashboardStatRow> ByRegion { get; set; } = new();
        public List<DashboardStatRow> ByAreaRange { get; set; } = new();
        public List<DashboardStatRow> ByPriceRange { get; set; } = new();
    }

    public class DashboardStatRow
    {
        public string Name { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}
