using Mohandseto.Services;

namespace Mohandseto.ViewModel
{
    public sealed class SharedLookupsViewModel
    {
        public List<SharedLookupSectionViewModel> Sections { get; set; } = new();
    }

    public sealed class SharedLookupSectionViewModel
    {
        public string Resource { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public List<CrmLookup> Items { get; set; } = new();
    }
}
