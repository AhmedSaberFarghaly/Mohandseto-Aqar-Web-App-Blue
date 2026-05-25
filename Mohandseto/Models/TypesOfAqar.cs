namespace Mohandseto.Models
{
    public class TypesOfAqar
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public List<Aqar>? Aqars { get; set; } = new List<Aqar>();

    }
}
