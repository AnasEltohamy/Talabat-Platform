using AutoMapper;
using Dashboard.Helpers;
using Dashboard.ViewModels;
using DomainLayer.Contracts.ProductContracts;
using DomainLayer.Models.ProductModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Service.Specifications;
using Shared;

namespace Dashboard.Controllers
{
    public class ProductsController : Controller
    {
        private const long MaxImageSize = 2 * 1024 * 1024; // 2 MB
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly string _imagesFolder;   // physical folder (inside the API's wwwroot)
        private readonly string _imagesPrefix;   // what we store in the DB: images/products

        public ProductsController(IUnitOfWork unitOfWork, IMapper mapper,
                                  IConfiguration configuration, IWebHostEnvironment env)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _imagesFolder = Path.GetFullPath(Path.Combine(env.ContentRootPath,
                                configuration["ImageStorage:ProductsFolder"]!));
            _imagesPrefix = configuration["ImageStorage:RelativeUrlPrefix"]!.Trim('/');
        }

        // ---------------- Index ----------------
        public async Task<IActionResult> Index(string? search, int? brandId, int? typeId, int page = 1)
        {
            var query = new ProductQueryParameters
            {
                search = search,
                BrandId = brandId,
                TypeId = typeId,
                PageIndex = page,
                PageSize = 10
            };

            var repo = _unitOfWork.GetRepository<Product, int>();
            var products = await repo.GetAllAsync(new ProductWithIncludesSpecifications(query));
            var total = await repo.CountAsync(new TotalProductsSpecifications(query));

            await LoadListsAsync(brandId, typeId);
            ViewBag.Search = search;
            ViewBag.BrandId = brandId;
            ViewBag.TypeId = typeId;
            ViewBag.Page = query.PageIndex;
            ViewBag.Total = total;
            ViewBag.TotalPages = (int) Math.Ceiling(total / 10.0);

            var model = _mapper.Map<IEnumerable<ProductViewModel>>(products);
            return View(model);
        }

        // ---------------- Create ----------------
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadListsAsync();
            return View(new ProductViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel model)
        {
            if (model.Image is null)
                ModelState.AddModelError(nameof(model.Image), "Image is required");
            else
                ValidateImage(model.Image);

            if (!ModelState.IsValid)
            {
                await LoadListsAsync(model.BrandId, model.TypeId);
                return View(model);
            }

            model.PictureUrl = SaveImage(model.Image!);

            var product = _mapper.Map<ProductViewModel, Product>(model);
            await _unitOfWork.GetRepository<Product, int>().AddAsync(product);
            await _unitOfWork.SaveChangesAsync();

            TempData["Success"] = $"Product \"{product.Name}\" was created.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Details / Edit / Delete (GET) ----------------
        [HttpGet]
        public Task<IActionResult> Details(int? id) => LoadProductView(id, nameof(Details));

        [HttpGet]
        public Task<IActionResult> Edit(int? id) => LoadProductView(id, nameof(Edit));

        [HttpGet]
        public Task<IActionResult> Delete(int? id) => LoadProductView(id, nameof(Delete));

        // ---------------- Edit (POST) ----------------
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductViewModel model)
        {
            if (id != model.Id) return BadRequest();

            if (model.Image is not null)
                ValidateImage(model.Image);

            var repo = _unitOfWork.GetRepository<Product, int>();
            var product = await repo.GetByIdAsync(id);
            if (product is null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.PictureUrl = product.PictureUrl;
                await LoadListsAsync(model.BrandId, model.TypeId);
                return View(model);
            }

            var oldPicture = product.PictureUrl;
            model.PictureUrl = oldPicture;
            if (model.Image is not null)
                model.PictureUrl = SaveImage(model.Image);

            _mapper.Map(model, product);
            repo.UpdateAsync(product);
            await _unitOfWork.SaveChangesAsync();

            // delete the old file only after the DB update succeeded
            if (model.Image is not null)
                DeleteImage(oldPicture);

            TempData["Success"] = $"Product \"{product.Name}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Delete (POST) ----------------
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var repo = _unitOfWork.GetRepository<Product, int>();
            var product = await repo.GetByIdAsync(id);
            if (product is null) return NotFound();

            var picture = product.PictureUrl;
            var name = product.Name;

            try
            {
                repo.DeleteAsync(product);
                await _unitOfWork.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = $"Cannot delete \"{name}\" because it is used in existing orders.";
                return RedirectToAction(nameof(Index));
            }

            DeleteImage(picture);

            TempData["Success"] = $"Product \"{name}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- helpers ----------------
        private async Task<IActionResult> LoadProductView(int? id, string viewName)
        {
            if (id is null) return NotFound();

            var product = await _unitOfWork.GetRepository<Product, int>()
                                           .GetByIdAsync(new ProductWithIncludesSpecifications(id.Value));
            if (product is null) return NotFound();

            var model = _mapper.Map<Product, ProductViewModel>(product);

            if (viewName == nameof(Edit))
                await LoadListsAsync(model.BrandId, model.TypeId);

            return View(viewName, model);
        }

        private async Task LoadListsAsync(int? brandId = null, int? typeId = null)
        {
            var brands = await _unitOfWork.GetRepository<ProductBrand, int>().GetAllAsync();
            var types = await _unitOfWork.GetRepository<ProductType, int>().GetAllAsync();

            ViewBag.Brands = new SelectList(brands.OrderBy(b => b.Name), "Id", "Name", brandId);
            ViewBag.Types = new SelectList(types.OrderBy(t => t.Name), "Id", "Name", typeId);
        }

        private void ValidateImage(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(ext))
                ModelState.AddModelError(nameof(ProductViewModel.Image), "Only .jpg, .png and .webp images are allowed");
            else if (file.Length == 0)
                ModelState.AddModelError(nameof(ProductViewModel.Image), "The file is empty");
            else if (file.Length > MaxImageSize)
                ModelState.AddModelError(nameof(ProductViewModel.Image), "Image must be 2 MB or smaller");
        }

        private string SaveImage(IFormFile file)
        {
            var fileName = DocumentSettings.UploadFile(file, _imagesFolder);
            return $"{_imagesPrefix}/{fileName}";
        }

        private void DeleteImage(string? pictureUrl)
        {
            if (string.IsNullOrWhiteSpace(pictureUrl)) return;
            DocumentSettings.DeleteFile(Path.GetFileName(pictureUrl), _imagesFolder);
        }
    }
}