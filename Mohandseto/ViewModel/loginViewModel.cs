using System.ComponentModel.DataAnnotations;

namespace Mohandseto.ViewModel
{
    public class loginViewModel
    {
        public string Username { get; set; }

        [RegularExpression("^.{7,}$")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
        [Display(Name ="Remember Me")]
        public bool Ispresisted { get; set; }
    }
}
