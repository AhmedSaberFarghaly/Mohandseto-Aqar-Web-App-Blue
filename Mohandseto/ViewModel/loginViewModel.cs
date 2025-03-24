using System.ComponentModel.DataAnnotations;

namespace Mohandseto.ViewModel
{
    public class loginViewModel
    {
        public string Username { get; set; }

        [RegularExpression("^.{7,}$")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
        
        public bool Ispresisted { get; set; }
    }
}
