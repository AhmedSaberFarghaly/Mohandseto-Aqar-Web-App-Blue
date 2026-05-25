namespace Mohandseto.Models
{
    public class OurParteners
    {
        public int Id { get; set; }

        public string Name { get; set; }

        public string CompanyName { get; set; }

        public string? CompanyDescription { get; set; }
        public DateTime BeginingContract { get; set; } = DateTime.Now;

        public DateTime? EndingContract { get; set; }

        public int Phone { get; set; }

        public bool delete { get; set; } = false;
        public List<Aqar>? Aqars { get; set; } = new List<Aqar>();
    }
}
