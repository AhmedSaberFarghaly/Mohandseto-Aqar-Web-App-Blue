using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.Models
{
    public class AqarUser
    {
        public int Id { get; set; }
        public DateTime Time { get; set; }= DateTime.Now;
        public int PriceOffer { get; set; }

        [ForeignKey("ApplicationIdentityUsers")]
        public string UserId { get; set; }
        public ApplicationIdentityUser? ApplicationIdentityUsers { get; set; }


        [ForeignKey("Aqar")]
        public int AqarId { get; set; }
        //public Aqar? Aqar { get; set; }
    }
}
