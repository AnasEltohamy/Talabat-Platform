using AutoMapper;
using Dashboard.ViewModels;
using DomainLayer.Contracts.ProductContracts;
using DomainLayer.Models.ProductModels;
using Microsoft.AspNetCore.Mvc;
using Service.Specifications;
using Shared;

namespace Dashboard.Controllers
{
    public class BrandsController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public BrandsController(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        // ---------------- Index ----------------
        public async Task<IActionResult> Index()
        {
            var brands = await _unitOfWork.GetRepository<ProductBrand, int>().GetAllAsync();
            var model = _mapper.Map<IEnumerable<LookupViewModel>>(brands.OrderBy(b => b.Name));
            return View(model);
        }

        // ---------------- Create ----------------
        [HttpGet]
        public IActionResult Create() => View(new LookupViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LookupViewModel model)
        {
            var repo = _unitOfWork.GetRepository<ProductBrand, int>();

            if (await NameExistsAsync(model.Name, null))
                ModelState.AddModelError(nameof(model.Name), "This brand already exists");

            if (!ModelState.IsValid) return View(model);

            var brand = _mapper.Map<LookupViewModel, ProductBrand>(model);
            brand.Name = brand.Name.Trim();
            await repo.AddAsync(brand);
            await _unitOfWork.SaveChangesAsync();

            TempData["Success"] = $"Brand \"{brand.Name}\" was created.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Edit ----------------
        [HttpGet]
        public async Task<IActionResult> Edit(int? id) => await LoadView(id, nameof(Edit));

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, LookupViewModel model)
        {
            if (id != model.Id) return BadRequest();

            if (await NameExistsAsync(model.Name, id))
                ModelState.AddModelError(nameof(model.Name), "This brand already exists");

            if (!ModelState.IsValid) return View(model);

            var repo = _unitOfWork.GetRepository<ProductBrand, int>();
            var brand = await repo.GetByIdAsync(id);
            if (brand is null) return NotFound();

            brand.Name = model.Name.Trim();
            repo.UpdateAsync(brand);
            await _unitOfWork.SaveChangesAsync();

            TempData["Success"] = $"Brand \"{brand.Name}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Delete ----------------
        [HttpGet]
        public async Task<IActionResult> Delete(int? id) => await LoadView(id, nameof(Delete));

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var brand = await _unitOfWork.GetRepository<ProductBrand, int>().GetByIdAsync(id);
            if (brand is null) return NotFound();

            // The DB deletes products together with their brand (cascade), so block it
            var productsCount = await _unitOfWork.GetRepository<Product, int>()
                .CountAsync(new TotalProductsSpecifications(new ProductQueryParameters { BrandId = id }));

            if (productsCount > 0)
            {
                TempData["Error"] = $"Cannot delete \"{brand.Name}\": it has {productsCount} product(s). Move or delete them first.";
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.GetRepository<ProductBrand, int>().DeleteAsync(brand);
            await _unitOfWork.SaveChangesAsync();

            TempData["Success"] = $"Brand \"{brand.Name}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- helpers ----------------
        private async Task<IActionResult> LoadView(int? id, string viewName)
        {
            if (id is null) return NotFound();

            var brand = await _unitOfWork.GetRepository<ProductBrand, int>().GetByIdAsync(id.Value);
            if (brand is null) return NotFound();

            return View(viewName, _mapper.Map<ProductBrand, LookupViewModel>(brand));
        }

        private async Task<bool> NameExistsAsync(string name, int? exceptId)
        {
            var brands = await _unitOfWork.GetRepository<ProductBrand, int>().GetAllAsync();
            return brands.Any(b => b.Id != exceptId
                                   && b.Name.Trim().ToLower() == name.Trim().ToLower());
        }
    }
}