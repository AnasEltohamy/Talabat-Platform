using System.Diagnostics;
using AutoMapper;
using Dashboard.Specifications;
using Dashboard.ViewModels;
using DomainLayer.Contracts.ProductContracts;
using DomainLayer.Models.IdentityModuls;
using DomainLayer.Models.OrderModel;
using DomainLayer.Models.OrderModuls;
using DomainLayer.Models.ProductModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Service.Specifications;
using Shared;

namespace Dashboard.Controllers
{
    public class HomeController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly UserManager<AppUser> _userManager;

        public HomeController(IUnitOfWork unitOfWork, IMapper mapper, UserManager<AppUser> userManager)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            var products = _unitOfWork.GetRepository<Product, int>();
            var brands = _unitOfWork.GetRepository<ProductBrand, int>();
            var types = _unitOfWork.GetRepository<ProductType, int>();
            var deliveryMethods = _unitOfWork.GetRepository<DeliveryMethod, int>();
            var orders = _unitOfWork.GetRepository<Order, Guid>();

            // Revenue = sum of (SubTotal + delivery cost) of the paid orders
            var paidOrders = await orders.GetAllAsync(new AllOrdersSpecifications(OrderStatus.PaymentReceived));
            var recentOrders = await orders.GetAllAsync(new AllOrdersSpecifications(null, null, 1, 5));

            var model = new HomeViewModel
            {
                DisplayName = user?.DisplayName ?? user?.Email ?? "Admin",

                ProductsCount = await products.CountAsync(new TotalProductsSpecifications(new ProductQueryParameters())),
                BrandsCount = (await brands.GetAllAsync()).Count(),
                TypesCount = (await types.GetAllAsync()).Count(),
                DeliveryMethodsCount = (await deliveryMethods.GetAllAsync()).Count(),

                OrdersCount = await orders.CountAsync(new AllOrdersSpecifications(null)),
                PendingCount = await orders.CountAsync(new AllOrdersSpecifications(OrderStatus.Pending)),
                PaidCount = paidOrders.Count(),
                FailedCount = await orders.CountAsync(new AllOrdersSpecifications(OrderStatus.PaymentFailed)),
                Revenue = paidOrders.Sum(o => o.SubTotal + o.DeliveryMethod.Cost),

                RecentOrders = _mapper.Map<List<OrderViewModel>>(recentOrders)
            };

            return View(model);
        }

        [AllowAnonymous]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}