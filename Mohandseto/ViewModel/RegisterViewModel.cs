using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.ViewModel
{
    public class RegisterViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "الاسم الكامل مطلوب")]
        [RegularExpression(@"^[\u0600-\u06FFa-zA-Z ]+$", ErrorMessage = "الاسم يجب أن يحتوي على حروف ومسافات فقط")]
        [MaxLength(50, ErrorMessage = "أقصى عدد مسموح به 50 حرفًا")]
        [Display(Name = "الاسم الكامل")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "البريد الإلكتروني مطلوب")]
        [Display(Name = "البريد الإلكتروني")]
        [EmailAddress(ErrorMessage = "برجاء إدخال بريد إلكتروني صحيح")]
        [MaxLength(120, ErrorMessage = "أقصى عدد مسموح به 120 حرفًا")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "العنوان مطلوب")]
        [Display(Name = "العنوان")]
        [MaxLength(150, ErrorMessage = "أقصى عدد مسموح به 150 حرفًا")]
        public string Address { get; set; } = string.Empty;

        [Required(ErrorMessage = "كلمة المرور مطلوبة")]
        [Display(Name = "كلمة المرور")]
        [StringLength(100, MinimumLength = 6, ErrorMessage = "كلمة المرور يجب ألا تقل عن 6 أحرف")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
        [Display(Name = "تأكيد كلمة المرور")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "كلمتا المرور غير متطابقتين")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [Display(Name = "رقم الهاتف")]
        [RegularExpression("^01[0125]\\d{8}$", ErrorMessage = "برجاء إدخال رقم هاتف مصري صحيح")]
        public string Phone { get; set; } = string.Empty;

        // Dashboard-only fields. Customer registration mirrors the mobile app
        // profile and intentionally does not request national ID images.
        [DataType(DataType.Upload)]
        [Display(Name = "الوجهة الامامى لبطاقة الرقم القومى")]
        [NotMapped]
        public IFormFile? FrontId { get; set; }

        [DataType(DataType.Upload)]
        [Display(Name = "الوجهة الخلفي لبطاقة الرقم القومى")]
        [NotMapped]
        public IFormFile? BackId { get; set; }
    }
}
