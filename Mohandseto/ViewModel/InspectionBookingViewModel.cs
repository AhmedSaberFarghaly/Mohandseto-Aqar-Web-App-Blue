using System.ComponentModel.DataAnnotations;

namespace Mohandseto.ViewModel
{
    public class InspectionBookingViewModel
    {
        [Required]
        public string PropertyId { get; set; } = string.Empty;

        public int PropertyNumber { get; set; }

        [Required(ErrorMessage = "الاسم مطلوب")]
        [StringLength(160, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [RegularExpression(@"^[+0-9\s()\-]{8,30}$", ErrorMessage = "أدخل رقم هاتف صحيح")]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "أدخل بريدًا إلكترونيًا صحيحًا")]
        [StringLength(160)]
        public string? Email { get; set; }

        [Required(ErrorMessage = "موعد المعاينة مطلوب")]
        public DateTime BookingDateTime { get; set; }

        [StringLength(2000)]
        public string? Notes { get; set; }
    }
}
