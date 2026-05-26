using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.Models
{
    public class Marketing
    {
        public int Id { get; set; }
        [RegularExpression(@"^[a-zA-Z\s]{4,30}$")]
        public string Name { get; set; }
        [RegularExpression("^[0-9]+$")]
        public int AqarNo { get; set; }
        public string Region { get; set; }
        [RegularExpression("^01[0-9]{9}$")]
        public string phone { get; set; }
        [RegularExpression(@"^\d+$", ErrorMessage = "يرجى إدخال أرقام فقط.")]

        public int Area { get; set; }

        public string states { get; set; }

        public string? Address { get; set; }

        public string? TypeOfAqar { get; set; }

        public string? Target { get; set; }

        public int Price { get; set; }

        public int Rooms { get; set; }

        public string? PlotNumber { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        public bool softDelete { get; set; }=false;

        public string Action { get; set; } = "قيد التنفيذ";

        //[RegularExpression(@"^[\p{L}\d\s]{10,250}$",ErrorMessage ="يجب الايقل الوصف عن 10 احرف ولا يزيد عن 250حرف")]
        public string? Description { get; set; }

        [ForeignKey("ApplicationIdentityUsers")]
        public string? UserId { get; set; }
        public ApplicationIdentityUser? ApplicationIdentityUsers { get; set; }

        


    }
}
