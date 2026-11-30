namespace Dashboard.ViewModels
{
    public class HomeViewModel
    {
        public string DisplayName { get; set; } = string.Empty;

        public int ProductsCount { get; set; }
        public int BrandsCount { get; set; }
        public int TypesCount { get; set; }
        public int DeliveryMethodsCount { get; set; }

        public int OrdersCount { get; set; }
        public int PendingCount { get; set; }
        public int PaidCount { get; set; }
        public int FailedCount { get; set; }
        public decimal Revenue { get; set; }

        public List<OrderViewModel> RecentOrders { get; set; } = new();
    }
}