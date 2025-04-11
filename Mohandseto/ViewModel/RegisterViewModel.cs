using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.ViewModel
{
    public class RegisterViewModel
    {
       public int Id { get; set; }
        [RegularExpression("^.{4,}$")]
        public string Name { get; set; }
        [RegularExpression("^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\\.[a-zA-Z]{2,}$", ErrorMessage = "Please Enter valid Email"),]
        public string Email { get; set; }
        public string Address { get; set; }

        [RegularExpression("^.{7,}$")]
        [DataType(DataType.Password)]
        public string Password { get; set; }
        [RegularExpression("^.{7,}$")]
        [DataType(DataType.Password)]
        [Compare("Password")]
        public string ConfirmPassword { get; set; }
        [RegularExpression("^01\\d{9}$", ErrorMessage = "Please Enter Valid Phone Number")]
        public string Phone { get; set; }

        [DataType(DataType.Upload)]
        [Display(Name = "Front ID Image")]
        [NotMapped] // Add this attribute
        public IFormFile FrontId { get; set; }

        [DataType(DataType.Upload)]
        [Display(Name = "Back ID Image")]
        [NotMapped] // Add this attribute
        public IFormFile BackId { get; set; }
    }
}