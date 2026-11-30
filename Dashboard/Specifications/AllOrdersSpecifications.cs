using System.Linq.Expressions;
using DomainLayer.Models.OrderModel;
using DomainLayer.Models.OrderModuls;
using Service.Specifications;

namespace Dashboard.Specifications
{
    public class AllOrdersSpecifications : BaseSpecifications<Order, Guid>
    {
        // List with paging (newest first)
        public AllOrdersSpecifications(OrderStatus? status, string? email, int pageIndex, int pageSize)
            : base(BuildCriteria(status, email))
        {
            AddInclude(O => O.DeliveryMethod);
            AddInclude(O => O.Items);
            AddOrderByDesc(O => O.OrderDate);
            ApplyPagination((pageIndex - 1) * pageSize, pageSize);
        }

        // No paging: used for counting and for revenue
        public AllOrdersSpecifications(OrderStatus? status)
            : base(BuildCriteria(status, null))
        {
            AddInclude(O => O.DeliveryMethod);
        }

        private static Expression<Func<Order, bool>> BuildCriteria(OrderStatus? status, string? email)
        {
            string? search = email?.Trim().ToLower();

            return O =>
                (!status.HasValue || O.OrderStatus == status.Value) &&
                (string.IsNullOrEmpty(search) || O.UserEmail.ToLower().Contains(search));
        }
    }
}