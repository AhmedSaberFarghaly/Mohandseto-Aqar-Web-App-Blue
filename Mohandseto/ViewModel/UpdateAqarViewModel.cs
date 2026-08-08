namespace Mohandseto.ViewModel
{
    public class UpdateAqarViewModel
    {
        public int Id { get; set; }
        public int? Type { get; set; }       // For dropdown selection (from TypesOfAqar)
        public int? OfferType { get; set; }   // For dropdown selection (from OfferType)
        public int? State { get; set; }            // From States
        public int? PartnerId { get; set; } 
        public string Target { get; set; }
        public int Area { get; set; }
        public string Region { get; set; }
        public int NoOfRooms { get; set; }
        public int NOOfBaths { get; set; }
        public int NoOfHalls { get; set; }
        public int NoOfAqar { get; set; }
        public int? MeterPrice { get; set; }
        public string? Benefit { get; set; }
        public string Description { get; set; }
        public DateTime? EndDate { get; set; }
        public int Price { get; set; }
        public bool IsFeatured { get; set; } = false;
        public int TypeRank { get; set; } = 0;
        public int TargetRank { get; set; } = 0;
        public int RegionRank { get; set; } = 0;

        /// <summary>Selected together from one multi-file picker; fills the image slots in order starting from the first, leaving the rest untouched.</summary>
        public List<IFormFile>? Images { get; set; }
        public IFormFile VideoFile { get; set; }

        /// <summary>Map/plot image, kept separate from the gallery and the video.</summary>
        public IFormFile? LocationImage { get; set; }
        public string? CurrentLocationImage { get; set; }

        public string? CurrentImage1 { get; set; }
        public string? CurrentImage2 { get; set; }
        public string? CurrentImage3 { get; set; }
        public string? CurrentImage4 { get; set; }
        public string? CurrentImage5 { get; set; }
        public string? CurrentImage6 { get; set; }
        public string? CurrentImage7 { get; set; }
        public string? CurrentImage8 { get; set; }
        public string? CurrentVideoFile { get; set; }

    }
}
