using Mohandseto.Models;

namespace Mohandseto.ViewModel
{
    public class ApplyOfferViewModel
    {
        public string Type { get; set; }
        //حالة العقار من بيع او ايجار
        public string Target { get; set; }
        //المساحة الخاصة بالعقار
        public int Area { get; set; }
        public string Region { get; set; }
        public int NoOfAqar { get; set; }
        public string? Description { get; set; }
        //حالة العقار متاح التقديم او تم البيع
        public string? State { get; set; }
        public string? Image1 { get; set; }
        public string? Image2 { get; set; }
        public string? Image3 { get; set; }
        public string? Image4 { get; set; }
        public string? Image5 { get; set; }
        public string? Record { get; set; }
        public DateTime? PostDate { get; set; }
        public DateTime? EndDate { get; set; }
        public int Price { get; set; }

        //public List<AqarUser>? AqarUsers { get; set; } = new List<AqarUser>();
        public int Id { get; set; }
        public int PriceOffer { get; set; }

        public DateTime Time { get; set; }

        public string UserId { get; set; }

        public int AqarId { get; set; }

    }
}
