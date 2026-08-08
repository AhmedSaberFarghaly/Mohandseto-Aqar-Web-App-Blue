using Mohandseto.Services;

namespace Mohandseto.ViewModel
{
    public sealed class SharedContentHubViewModel
    {
        public List<CrmSlide> Slides { get; set; } = new();
        public List<CrmSlide> Offers { get; set; } = new();
        public List<CrmMap> Maps { get; set; } = new();
        public List<CrmSupply> Supplies { get; set; } = new();
        public List<CrmLookup> Categories { get; set; } = new();
        public List<CrmLookup> Units { get; set; } = new();
        public CrmPublicSettings Settings { get; set; } = new();
        public List<CrmBroadcast> Broadcasts { get; set; } = new();
    }
}
