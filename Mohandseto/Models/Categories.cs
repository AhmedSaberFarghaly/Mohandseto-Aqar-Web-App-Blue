namespace Mohandseto.Models
{
    public class Categories
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public string UnitName { get; set; }

        List<Products>? products = new List<Products>();
    }
}
