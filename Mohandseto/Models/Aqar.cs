using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.Models
{
    public class Aqar
    {
        public int Id { get; set; }
        public string Target { get; set; }
         //المساحة الخاصة بالعقار
        public int Area { get; set; }
        public string Region { get; set; }
        public int NoOfRooms { get; set; }
        public int NOOfBaths { get; set; }
        public int NoOfHalls { get; set; }
        public int NoOfAqar { get; set; }
        public int? MeterPrice { get; set; }
        public string? Benefit { get; set; }
        public string? Description { get; set; }
        //حالة العقار متاح التقديم او تم البيع
        public string Image1 { get; set; }
        public string Image2 { get; set; }
        public string Image3 { get; set; }
        public string Image4 { get; set; }
        public string Image5 { get; set; }
        public string? Image6 { get; set; }
        public string? Image7 { get; set; }
        public string? Image8 { get; set; }
        [DataType(DataType.Upload)]
        //[FileExtensions(Extensions = "mp4,mov,avi", ErrorMessage = "Only video files (.mp4, .mov, .avi) are allowed.")]
        public string VideoFile { get; set; }
        public string? LocationImage { get; set; }
        public DateTime? PostDate { get; set; }= DateTime.Now;
        public DateTime? EndDate { get; set; }=DateTime.Now.AddDays(10);
        public int Price { get; set; }
        public int? EndPrice { get; set; }
        public bool SoftDelete { get; set; } = false;
        public bool IsFeatured { get; set; } = false;
        public int TypeRank { get; set; } = 0;
        public int TargetRank { get; set; } = 0;
        public int RegionRank { get; set; } = 0;
        [NotMapped]
        public string? CatalogId { get; set; }
        [NotMapped]
        public string? CatalogTitle { get; set; }
        [NotMapped]
        public List<string> CatalogImages { get; set; } = new();
        [NotMapped]
        public string? CatalogLocationImageUrl { get; set; }
        [NotMapped]
        public bool CatalogIsVisible { get; set; } = true;
        [NotMapped]
        public bool CatalogPublishToApp { get; set; } = true;
        [NotMapped]
        public bool CatalogPublishToWeb { get; set; } = true;
        [NotMapped]
        public string CatalogStatus { get; set; } = "active";

        [ForeignKey("state")]
        public int? State { get; set; }
        public States? state { get; set; }

        //نوع العقار فيلا - استوديو- شقه - مصنع
        [ForeignKey("TypesOfAqar")]
        public int? Type { get; set; }

        public TypesOfAqar? TypesOfAqar { get; set; }
        //حالة العقاربيع او ايجار
        [ForeignKey("offerType")]
        public int? OfferType { get; set; }
        public OfferType? offerType { get; set; }

        [ForeignKey("partners")]
        public int? PartnerId { get; set; }

        public OurParteners? partners { get; set; }

        public List<AqarUser>? AqarUsers { get; set; } = new List<AqarUser>();

      
    }
}
