using AutoMapper;
using Dashboard.Specifications;
using Dashboard.ViewModels;
using DomainLayer.Contracts.ProductContracts;
using DomainLayer.Models.OrderModel;
using DomainLayer.Models.OrderModuls;
using Microsoft.AspNetCore.Mvc;
using Service.Specifications;

namespace Dashboard.Controllers
{
    public class OrdersController : Controller
    {
        private const int PageSize = 10;

        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public OrdersController(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        // ---------------- Index ----------------
        public async Task<IActionResult> Index(OrderStatus? status, string? email, int page = 1)
        {
            if (page < 1) page = 1;

            var repo = _unitOfWork.GetRepository<Order, Guid>();
            var orders = await repo.GetAllAsync(new AllOrdersSpecifications(status, email, page, PageSize));

            // count with the same filters, without paging
            var total = await repo.CountAsync(new AllOrdersSpecifications(status, email, 1, int.MaxValue));

            ViewBag.Status = status;
            ViewBag.Email = email;
            ViewBag.Page = page;
            ViewBag.Total = total;
            ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize);

            var model = _mapper.Map<IEnumerable<OrderViewModel>>(orders);
            return View(model);
        }

        // ---------------- Details ----------------
        public async Task<IActionResult> Details(Guid? id)
        {
            if (id is null) return NotFound();

            var order = await _unitOfWork.GetRepository<Order, Guid>()
                                         .GetByIdAsync(new OrderWithIncludesSpecifications(id.Value));
            if (order is null) return NotFound();

            return View(_mapper.Map<Order, OrderViewModel>(order));
        }
    }
}