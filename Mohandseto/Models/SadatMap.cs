using System.ComponentModel.DataAnnotations;

namespace Mohandseto.Models
{
    public class SadatMap
    {
        public int Id { get; set; }

        [Required, StringLength(160)]
        public string RegionName { get; set; } = string.Empty;

        [StringLength(180)]
        public string? Title { get; set; }

        [StringLength(600)]
        public string? Description { get; set; }

        [Required, StringLength(500)]
        public string FilePath { get; set; } = string.Empty;

        [StringLength(260)]
        public string? OriginalFileName { get; set; }

        [StringLength(120)]
        public string? ContentType { get; set; }

        public long FileSize { get; set; }
        public int DisplayOrder { get; set; } = 0;
        public bool IsActive { get; set; } = true;
        public bool SoftDelete { get; set; } = false;
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public DateTime? UpdatedAt { get; set; }
    }
}
