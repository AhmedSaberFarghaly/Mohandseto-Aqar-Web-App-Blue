using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Mohandseto.Models
{
    public class ApplicationIdentityUser:IdentityUser
    {
        public string Address { get; set; }
        public string? FrontND { get; set; }
        public string? BackND { get; set; }

        public List<AqarUser>? Aqar = new List<AqarUser>();
    }
}
