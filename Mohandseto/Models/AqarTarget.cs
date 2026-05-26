using System.ComponentModel.DataAnnotations;

namespace Mohandseto.Models
{
    public class AqarTarget
    {
        public int Id { get; set; }

        [Required, StringLength(120)]
        public string Name { get; set; } = string.Empty;

        public int DisplayOrder { get; set; } = 0;
        public bool SoftDelete { get; set; } = false;
    }
}
