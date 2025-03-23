using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.Models
{
    public class ProductUser
    {
        public int Id { get; set; }
        public int Qantity { get; set; }
        public DateTime Time { get; set; }
        [ForeignKey("ApplicationIdentityUser")]
        public string? UserId { get; set; }
        public ApplicationIdentityUser? ApplicationIdentityUser { get; set; }
        [ForeignKey("Product")]
        public int? ProductId { get; set; }
        public Products? Product { get; set; }


    }
}
