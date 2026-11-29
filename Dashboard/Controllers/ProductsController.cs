using Dashboard.ServiceAbstraction;
using Dashboard.Services;
using Dashboard.ViewModels;
using DomainLayer.Models.ProductModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Peresistence.Store;

namespace Dashboard.Controllers
{
    public class ProductsController : Controller
    {
        private const long MaxBytesDefault = 2 * 1024 * 1024;
        private static readonly string[] AllowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };

        private readonly StoreDbContext _db;
        private readonly IImageService _images;
        private readonly long _maxBytes;

        public ProductsController(StoreDbContext db, IImageService images, IConfiguration config)
        {
            _db = db;
            _images = images;
            var mb = config.GetValue<int?>("ImageStorage:MaxSizeMB");
            _maxBytes = mb.HasValue ? mb.Value * 1024L * 1024L : MaxBytesDefault;
        }

        // GET /Products
        public async Task<IActionResult> Index(string? search, int? brandId, int? typeId, int page = 1)
        {
            const int pageSize = 10;
            if (page < 1) page = 1;

            var query = _db.Products.AsNoTracking()
                .Include(p => p.ProductBrand)
                .Include(p => p.ProductType)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(p => p.Name.Contains(search));
            if (brandId.HasValue)
                query = query.Where(p => p.BrandId == brandId.Value);
            if (typeId.HasValue)
                query = query.Where(p => p.TypeId == typeId.Value);

            var total = await query.CountAsync();

            var items = await query
                .OrderBy(p => p.Name)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            var model = new ProductListViewModel
            {
                Search = search,
                BrandId = brandId,
                TypeId = typeId,
                PageIndex = page,
                PageSize = pageSize,
                TotalCount = total,
                Brands = await BrandsAsync(),
                Types = await TypesAsync(),
                Items = items.Select(p => new ProductListItemViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    Price = p.Price,
                    Brand = p.ProductBrand?.Name ?? "",
                    Type = p.ProductType?.Name ?? "",
                    PictureFullUrl = _images.ToFullUrl(p.PictureUrl)
                }).ToList()
            };

            return View(model);
        }

        // GET /Products/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new ProductFormViewModel();
            await FillListsAsync(model);
            return View(model);
        }

        // POST /Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductFormViewModel model)
        {
            if (model.ImageFile is null)
                ModelState.AddModelError(nameof(model.ImageFile), "Image is required");
            else
                ValidateImage(model.ImageFile);

            if (!ModelState.IsValid)
            {
                await FillListsAsync(model);
                return View(model);
            }

            var path = await _images.SaveProductImageAsync(model.ImageFile!);

            var product = new Product
            {
                Name = model.Name.Trim(),
                Description = model.Description.Trim(),
                Price = model.Price,
                BrandId = model.BrandId,
                TypeId = model.TypeId,
                PictureUrl = path
            };

            _db.Products.Add(product);
            await _db.SaveChangesAsync();

            TempData["Success"] = $"Product \"{product.Name}\" was created.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Products/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
            if (product is null) return NotFound();

            var model = new ProductFormViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                BrandId = product.BrandId,
                TypeId = product.TypeId,
                CurrentPictureUrl = product.PictureUrl,
                CurrentPictureFullUrl = _images.ToFullUrl(product.PictureUrl)
            };
            await FillListsAsync(model);
            return View(model);
        }

        // POST /Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product is null) return NotFound();

            if (model.ImageFile is not null)
                ValidateImage(model.ImageFile);

            if (!ModelState.IsValid)
            {
                model.CurrentPictureUrl = product.PictureUrl;
                model.CurrentPictureFullUrl = _images.ToFullUrl(product.PictureUrl);
                await FillListsAsync(model);
                return View(model);
            }

            var oldPicture = product.PictureUrl;

            product.Name = model.Name.Trim();
            product.Description = model.Description.Trim();
            product.Price = model.Price;
            product.BrandId = model.BrandId;
            product.TypeId = model.TypeId;

            if (model.ImageFile is not null)
                product.PictureUrl = await _images.SaveProductImageAsync(model.ImageFile);

            await _db.SaveChangesAsync();

            // Remove the old file only after the DB update succeeded
            if (model.ImageFile is not null)
                await _images.DeleteIfUnusedAsync(oldPicture);

            TempData["Success"] = $"Product \"{product.Name}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        // GET /Products/Delete/5
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var product = await _db.Products.AsNoTracking()
                .Include(p => p.ProductBrand)
                .Include(p => p.ProductType)
                .FirstOrDefaultAsync(p => p.Id == id);
            if (product is null) return NotFound();

            return View(new ProductListItemViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Price = product.Price,
                Brand = product.ProductBrand?.Name ?? "",
                Type = product.ProductType?.Name ?? "",
                PictureFullUrl = _images.ToFullUrl(product.PictureUrl)
            });
        }

        // POST /Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
            if (product is null) return NotFound();

            var picture = product.PictureUrl;
            var name = product.Name;

            try
            {
                _db.Products.Remove(product);
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                TempData["Error"] = $"Cannot delete \"{name}\" because it is referenced by existing orders.";
                return RedirectToAction(nameof(Index));
            }

            await _images.DeleteIfUnusedAsync(picture);

            TempData["Success"] = $"Product \"{name}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------- helpers ----------

        private void ValidateImage(IFormFile file)
        {
            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();

            if (!AllowedExtensions.Contains(ext))
                ModelState.AddModelError(nameof(ProductFormViewModel.ImageFile), "Only .jpg, .png and .webp images are allowed");
            else if (file.Length == 0)
                ModelState.AddModelError(nameof(ProductFormViewModel.ImageFile), "The file is empty");
            else if (file.Length > _maxBytes)
                ModelState.AddModelError(nameof(ProductFormViewModel.ImageFile), $"Image must be {_maxBytes / (1024 * 1024)} MB or smaller");
        }

        private async Task FillListsAsync(ProductFormViewModel model)
        {
            model.Brands = await BrandsAsync();
            model.Types = await TypesAsync();
        }

        private async Task<List<SelectListItem>> BrandsAsync() 
        {
           return await _db.ProductBrands.AsNoTracking()
                .OrderBy(b => b.Name)
                .Select(b => new SelectListItem(b.Name, b.Id.ToString()))
                .ToListAsync();

        }
            

        private async Task<List<SelectListItem>> TypesAsync() =>
            await _db.ProductTypes.AsNoTracking().OrderBy(t => t.Name)
                .Select(t => new SelectListItem(t.Name, t.Id.ToString())).ToListAsync();
    }
}