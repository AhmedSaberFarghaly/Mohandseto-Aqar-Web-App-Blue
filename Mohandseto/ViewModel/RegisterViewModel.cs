using Org.BouncyCastle.Asn1.X509;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.ViewModel
{
    public class RegisterViewModel
    {
       public int Id { get; set; }
        [RegularExpression(@"^[\u0600-\u06FFa-zA-Z ]+$", ErrorMessage = "الاسم يحتوي على حروف ومسافات باللغه الانجليزية فقط")]
        [MaxLength(50,ErrorMessage ="أقصى عدد من الاحرف المسموح بها 50 حرف")]
        [Display(Name = "اسم المستخدم")]
        public string Name { get; set; }
        [Display(Name = "البريد الالكترونى")]
        [RegularExpression("^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\\.[a-zA-Z]{2,}$", ErrorMessage = "برجاء ادخال ايمل صحيح!")]
        public string Email { get; set; }
        [Display(Name = "العنوان")]
        [MaxLength(50, ErrorMessage = "أقصى عدد من الاحرف المسموح بها 50 حرف")]
        public string Address { get; set; }
        [Display(Name = "الرقم السري")]

        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)[a-zA-Z0-9\u0600-\u06FF !@#$%^&*()_+.,;:/\-]{6,}$",
         ErrorMessage = "يجب أن يحتوى الرقم السرى على حروف وارقام ورموز")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
        [Display(Name = "تاكيد الرقم السرى")]

        [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)[a-zA-Z0-9\u0600-\u06FF !@#$%^&*()_+.,;:/\-]{6,}$",
         ErrorMessage = "يجب أن يحتوى الرقم السرى على حروف وارقام ورموز")]
        [DataType(DataType.Password)]
        [Compare("Password")]
        public string ConfirmPassword { get; set; }
        [Display(Name = "رقم الهاتف والواتس اب")]

        [RegularExpression("^01\\d{9}$", ErrorMessage = "برجاء ادخال رقم صحيح ")]
        public string Phone { get; set; }


        [DataType(DataType.Upload)]
        [Display(Name = "الوجهة الامامى لبطاقة الرقم القومى")]
        //[RegularExpression(@"(?i)\.(gif|jpe?g|png)$", ErrorMessage = "مسموح برفع ملفات صور فقط")]
        [NotMapped] // Add this attribute
        public IFormFile FrontId { get; set; }

        [DataType(DataType.Upload)]
        [Display(Name = "الوجهة الخلفي لبطاقة الرقم القومى")]
        //[RegularExpression(@"(?i)\.(gif|jpe?g|png)$", ErrorMessage = "مسموح برفع ملفات صور فقط")]
        [NotMapped] // Add this attribute
        public IFormFile BackId { get; set; }
    }
}