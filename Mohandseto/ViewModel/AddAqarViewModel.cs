using Mohandseto.Models;

namespace Mohandseto.ViewModel
{
    public class AddAqarViewModel
    {
        public int Id { get; set; }
        //نوع العقار فيلا - استوديو- شقه - مصنع
        public string Type { get; set; }
        //حالة العقاربيع او ايجار
        public string OfferType { get; set; }
        //حالة العقار من بيع او ايجار
        public string Target { get; set; }
        //المساحة الخاصة بالعقار
        public int Area { get; set; }
        public string Region { get; set; }
        public int NoOfRooms { get; set; }
        public int NOOfBaths { get; set; }
        public int NoOfHalls { get; set; }
        public int NoOfAqar { get; set; }
        public string? Description { get; set; }
        //حالة العقار متاح التقديم او تم البيع
        public string? State { get; set; }
        public IFormFile? Image1 { get; set; }
        public IFormFile? Image2 { get; set; }
        public IFormFile? Image3 { get; set; }
        public IFormFile? Image4 { get; set; }
        public IFormFile? Image5 { get; set; }
        public string? Record { get; set; }
        public DateTime? PostDate { get; set; } = DateTime.Now;
        public DateTime? EndDate { get; set; } = DateTime.Now.AddDays(20);
        public int Price { get; set; }

        public List<AqarUser>? AqarUsers { get; set; } = new List<AqarUser>();
    }
}
