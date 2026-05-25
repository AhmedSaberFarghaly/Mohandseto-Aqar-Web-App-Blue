using System.ComponentModel.DataAnnotations;

namespace Mohandseto.ViewModel
{
    public class ResetPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }

        [Required]
        [StringLength(100, ErrorMessage = "The {0} must be at least {2} characters long.", MinimumLength = 6)]
        [DataType(DataType.Password)]
        public string Password { get; set; }

        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "الرقم السرى غير متطابق")]
        public string ConfirmPassword { get; set; }

        public string Token { get; set; }
    }
}
