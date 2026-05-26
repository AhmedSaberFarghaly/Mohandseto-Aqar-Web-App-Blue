using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.Models
{
    public class PurchaseRequestInterest
    {
        public int Id { get; set; }
        public int PurchaseRequestId { get; set; }
        public PurchaseRequest? PurchaseRequest { get; set; }

        [ForeignKey("ApplicationIdentityUsers")]
        public string UserId { get; set; } = string.Empty;
        public ApplicationIdentityUser? ApplicationIdentityUsers { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }
}
