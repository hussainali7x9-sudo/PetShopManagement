namespace PetShopManagement
{
    public class Pet
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Type { get; set; } = "";
        public string Breed { get; set; } = "";
        public int Age { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; } = 5;
    }
}