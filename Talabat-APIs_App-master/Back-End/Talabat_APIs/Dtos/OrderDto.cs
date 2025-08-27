using System.ComponentModel.DataAnnotations;

namespace Talabat_APIs.Dtos
{
    public class OrderDto
    {        
        [Required]
        public string BasketId { get; set; }
        [Required]
        public int DeliveryMethodId { get; set; }
        public AddressDto shipToAddress { get; set; }
    }
}
