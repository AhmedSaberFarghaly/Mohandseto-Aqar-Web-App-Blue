namespace Mohandseto.Models
{
    public class Owners
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Title { get; set; }
        public string? Description { get; set; }

        public string? Email { get; set; }

        public int Phone { get; set; }

        public string? Photo { get; set; }

        public bool delete { get; set; } = false;

    }
}
