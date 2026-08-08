using Mohandseto.Models;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.ViewModel
{
    public class AddAqarViewModel
    {
        public int Id { get; set; }

        //نوع العقار فيلا - استوديو- شقه - مصنع
        public int Type { get; set; }
        public string Target { get; set; }


        //حالة العقاربيع او ايجار
        [ForeignKey("offerType")]
        public int? OfferType { get; set; }
        public OfferType? offerType { get; set; }

        [ForeignKey("state")]
        public int? State { get; set; }
        public States? state { get; set; }


        //المساحة الخاصة بالعقار
        public int Area { get; set; }

        public string Region { get; set; }
        public int NoOfRooms { get; set; }
        public int NOOfBaths { get; set; }
        public int NoOfHalls { get; set; }
        public int NoOfAqar { get; set; }
        public int MeterPrice { get; set; }
        public string? Benefit { get; set; }
        public string? Description { get; set; }

        /// <summary>Selected together from one multi-file picker; mapped to the 8 image slots in order.</summary>
        public List<IFormFile>? Images { get; set; }

        [DataType(DataType.Upload)]
        public IFormFile VideoFile { get; set; }

        /// <summary>Map/plot image, kept separate from the gallery and the video.</summary>
        public IFormFile? LocationImage { get; set; }

        public string? Record { get; set; }
        public DateTime? PostDate { get; set; } = DateTime.Now;
        public DateTime? EndDate { get; set; } = DateTime.Now.AddDays(20);
        public int Price { get; set; }
        public int? EndPrice { get; set; }
        public bool IsFeatured { get; set; } = false;
        public int TypeRank { get; set; } = 0;
        public int TargetRank { get; set; } = 0;
        public int RegionRank { get; set; } = 0;

        [ForeignKey("partners")]
        public int? PartnerId { get; set; }

        public OurParteners? partners { get; set; }

        public List<AqarUser>? AqarUsers { get; set; } = new List<AqarUser>();
    }
}
