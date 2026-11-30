using DomainLayer.Models.OrderModuls;

namespace Dashboard.ViewModels
{
    public class OrderViewModel
    {
        public Guid Id { get; set; }
        public string ShortId => Id.ToString()[..8].ToUpper();

        public string UserEmail { get; set; } = string.Empty;
        public DateTimeOffset OrderDate { get; set; }
        public OrderStatus Status { get; set; }

        public string CustomerName { get; set; } = string.Empty;
        public string Street { get; set; } = string.Empty;
        public string City { get; set; } = string.Empty;
        public string Country { get; set; } = string.Empty;

        public string DeliveryMethodName { get; set; } = string.Empty;
        public decimal DeliveryCost { get; set; }
        public decimal SubTotal { get; set; }
        public decimal Total { get; set; }

        public string? PaymentIntentId { get; set; }

        public List<OrderItemViewModel> Items { get; set; } = new();
    }
}
