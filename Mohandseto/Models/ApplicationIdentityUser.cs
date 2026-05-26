using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.Models
{
    public class ApplicationIdentityUser:IdentityUser
    {
        [PersonalData]
        public override string PhoneNumber { get; set; }
        public string Address { get; set; }
        public string? FrontND { get; set; }
        public string? BackND { get; set; }
        public string? PermissionsJson { get; set; }

        [ForeignKey("feedBack")]
        public int? FeedbackId { get; set; }
        public FeedBack? feedBack { get; set; }

        public List<AqarUser>? Aqar = new List<AqarUser>();

        public List<Marketing> marketings = new List<Marketing>();

    }
}
