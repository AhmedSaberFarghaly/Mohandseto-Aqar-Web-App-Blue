using System.ComponentModel.DataAnnotations;

namespace Mohandseto.Models
{
    public sealed class FavoriteProperty
    {
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [MaxLength(200)]
        public string PropertyKey { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ApplicationIdentityUser? User { get; set; }
    }
}
