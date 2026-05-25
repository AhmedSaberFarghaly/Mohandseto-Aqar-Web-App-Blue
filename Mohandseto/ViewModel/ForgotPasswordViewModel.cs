using System.ComponentModel.DataAnnotations;

namespace Mohandseto.ViewModel
{
    public class ForgotPasswordViewModel
    {
        [Required]
        [EmailAddress]
        public string Email { get; set; }
    }
}
