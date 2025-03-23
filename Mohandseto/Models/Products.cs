using System.ComponentModel.DataAnnotations.Schema;

namespace Mohandseto.Models
{
    public class Products
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public int Price { get; set; }
        public string? Description { get; set; }
        public string State { get; set; }
        [ForeignKey("categories")]
        public int? ProductCatId { get; set; }
        public Categories? categories { get; set; }
    }
}
