using System.Diagnostics;
using Dashboard.ViewModels;
using DomainLayer.Models.IdentityModuls;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Peresistence.Store;

namespace Dashboard.Controllers
{
    public class HomeController : Controller
    {
        private readonly StoreDbContext _storeDb;
        private readonly UserManager<AppUser> _userManager;

        public HomeController(StoreDbContext storeDb, UserManager<AppUser> userManager)
        {
            _storeDb = storeDb;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            var model = new HomeViewModel
            {
                DisplayName = user?.DisplayName ?? user?.Email ?? "Admin",
                ProductsCount = await _storeDb.Products.CountAsync(),
                BrandsCount = await _storeDb.ProductBrands.CountAsync(),
                TypesCount = await _storeDb.ProductTypes.CountAsync(),
                DeliveryMethodsCount = await _storeDb.DeliveryMethods.CountAsync()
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