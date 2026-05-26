using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.Models
{
    public class PurchaseRequest
    {
        public int Id { get; set; }

        [Required, StringLength(80)]
        public string Name { get; set; } = string.Empty;

        [Required, RegularExpression("^01[0-9]{9}$")]
        public string Phone { get; set; } = string.Empty;

        [EmailAddress, StringLength(120)]
        public string? Email { get; set; }

        [Required, StringLength(120)]
        public string Region { get; set; } = string.Empty;

        [StringLength(80)]
        public string? TypeOfAqar { get; set; }

        [StringLength(80)]
        public string? OfferType { get; set; }

        public int? MinBudget { get; set; }
        public int? MaxBudget { get; set; }
        public int? MinArea { get; set; }

        [StringLength(1000)]
        public string? Description { get; set; }

        public string Status { get; set; } = "قيد التنفيذ";
        public bool IsVisible { get; set; } = true;
        public bool SoftDelete { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }

        [StringLength(1000)]
        public string? AdminNote { get; set; }

        [ForeignKey("ApplicationIdentityUsers")]
        public string? UserId { get; set; }
        public ApplicationIdentityUser? ApplicationIdentityUsers { get; set; }

        public List<PurchaseRequestInterest> Interests { get; set; } = new();
    }
}
