using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.Models
{
    public class FeedBack
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public string? Subject { get; set; }
        public string? Email { get; set; }

        public string Body { get; set; }

        //[ForeignKey("User")]
        //public string? user { get; set; }
        //public ApplicationIdentityUser? User { get; set; }

    }
}
