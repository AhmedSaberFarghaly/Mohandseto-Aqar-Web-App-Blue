using System.ComponentModel.DataAnnotations;

namespace Mohandseto.ViewModel
{
    public class loginViewModel
    {
        //[RegularExpression(@"^[\u0600-\u06FFa-zA-Z ]+$", ErrorMessage = "الاسم يحتوي على حروف ومسافات باللغه الانجليزية فقط")]
        //[MaxLength(50, ErrorMessage = "أقصى عدد من الاحرف المسموح بها 50 حرف")]
        //[Display(Name = "اسم المستخدم")]
        //public string Username { get; set; }


        //[Display(Name = "الرقم السرى")]
        //[RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d)[a-zA-Z0-9\u0600-\u06FF !@#$%^&*()_+.,;:/\-]{6,}$",
        // ErrorMessage = "يجب أن يحتوى الرقم السرى على حروف وارقام ورموز")]


        //[DataType(DataType.Password)]
        //public string Password { get; set; }
        //[Display(Name ="تذكر البيانات")]
        //public bool Ispresisted { get; set; }

      
            [Required(ErrorMessage = "البريد الإلكتروني أو رقم الهاتف مطلوب")]
            [Display(Prompt = "البريد الإلكتروني أو رقم الهاتف")]
            public string Username { get; set; } = string.Empty;

            [Required(ErrorMessage = "كلمة المرور مطلوبة")]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            public bool RememberMe { get; set; }
       


    }
}
