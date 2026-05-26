using System.ComponentModel.DataAnnotations;

namespace Mohandseto.Models
{
    public class AdSlide
    {
        public int Id { get; set; }

        [Required, StringLength(180)]
        public string Title { get; set; } = string.Empty;

        [StringLength(250)]
        public string? Subtitle { get; set; }

        [Required, StringLength(500)]
        public string ImageUrl { get; set; } = string.Empty;

        [StringLength(500)]
        public string? LinkUrl { get; set; }

        public int DisplayOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
        public bool SoftDelete { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
    }
}
