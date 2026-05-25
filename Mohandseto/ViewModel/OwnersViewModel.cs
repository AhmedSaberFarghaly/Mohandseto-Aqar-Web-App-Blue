namespace Mohandseto.ViewModel
{
    public class OwnersViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string Title { get; set; }
        public string Description { get; set; }

        public string? Email { get; set; }

        public int Phone { get; set; }

        public IFormFile? Photo { get; set; }
    }
}
