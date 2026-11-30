using DomainLayer.Models.OrderModel;
using System;

namespace Service.Specifications
{
    public class OrderByPaymentIntentSpecifications : BaseSpecifications<Order, Guid>
    {
        public OrderByPaymentIntentSpecifications(string paymentIntentId)
            : base(O => O.PaymentIntentId == paymentIntentId)
        {
            AddInclude(O => O.Items);
        }
    }
}