using System.ComponentModel.DataAnnotations;

namespace Mohandseto.ViewModel
{
    public sealed class SharedPropertyViewModel
    {
        [Required]
        public string SharedId { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int NoOfAqar { get; set; }

        [Required, MinLength(3)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Type { get; set; } = string.Empty;

        [Required]
        public string Target { get; set; } = string.Empty;

        [Required]
        public string Region { get; set; } = string.Empty;

        public string PartnerId { get; set; } = string.Empty;

        [Range(1, int.MaxValue)]
        public int Area { get; set; }

        [Range(0, int.MaxValue)]
        public int NoOfRooms { get; set; }

        [Range(0, int.MaxValue)]
        public int NoOfBaths { get; set; }

        [Range(0, int.MaxValue)]
        public int NoOfHalls { get; set; }

        [Range(0, int.MaxValue)]
        public int MinPrice { get; set; }

        [Range(0, int.MaxValue)]
        public int PricePerMeter { get; set; }

        public string Description { get; set; } = string.Empty;
        public string Benefit { get; set; } = string.Empty;

        /// <summary>One absolute image URL per line.</summary>
        public string ImageUrls { get; set; } = string.Empty;

        public string VideoUrl { get; set; } = string.Empty;
        public string LocationImageUrl { get; set; } = string.Empty;
        public string Status { get; set; } = "active";
        public bool IsVisible { get; set; } = true;
        public bool PublishToApp { get; set; } = true;
        public bool PublishToWeb { get; set; } = true;
        public bool IsFeatured { get; set; }

        [Range(0, int.MaxValue)]
        public int SortOrder { get; set; }

        public string SeoTitle { get; set; } = string.Empty;
        public string SeoDescription { get; set; } = string.Empty;
    }
}
