using System.Text.Json.Serialization;

namespace Talabat.Core.Entities.Identity
{
    public class Address
    {
        public int Id { get; set; }
        public string FName { get; set; }
        public string LName { get; set; }
        public string Street { get; set; }
        public string City { get; set; }
        public string AppUserId { get; set; } // foreign key : User

        public string Country { get; set; }
        //[JsonIgnore]
        public AppUser User { get; set; } // Navigational Property [One]


    }
}