using AutoMapper;
using Dashboard.ViewModels;
using DomainLayer.Contracts.ProductContracts;
using DomainLayer.Models.ProductModels;
using Microsoft.AspNetCore.Mvc;
using Service.Specifications;
using Shared;

namespace Dashboard.Controllers
{
    public class TypesController : Controller
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public TypesController(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        // ---------------- Index ----------------
        public async Task<IActionResult> Index()
        {
            var types = await _unitOfWork.GetRepository<ProductType, int>().GetAllAsync();
            var model = _mapper.Map<IEnumerable<LookupViewModel>>(types.OrderBy(t => t.Name));
            return View(model);
        }

        // ---------------- Create ----------------
        [HttpGet]
        public IActionResult Create() => View(new LookupViewModel());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LookupViewModel model)
        {
            var repo = _unitOfWork.GetRepository<ProductType, int>();

            if (await NameExistsAsync(model.Name, null))
                ModelState.AddModelError(nameof(model.Name), "This type already exists");

            if (!ModelState.IsValid) return View(model);

            var type = _mapper.Map<LookupViewModel, ProductType>(model);
            type.Name = type.Name.Trim();
            await repo.AddAsync(type);
            await _unitOfWork.SaveChangesAsync();

            TempData["Success"] = $"Type \"{type.Name}\" was created.";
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
                ModelState.AddModelError(nameof(model.Name), "This type already exists");

            if (!ModelState.IsValid) return View(model);

            var repo = _unitOfWork.GetRepository<ProductType, int>();
            var type = await repo.GetByIdAsync(id);
            if (type is null) return NotFound();

            type.Name = model.Name.Trim();
            repo.UpdateAsync(type);
            await _unitOfWork.SaveChangesAsync();

            TempData["Success"] = $"Type \"{type.Name}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Delete ----------------
        [HttpGet]
        public async Task<IActionResult> Delete(int? id) => await LoadView(id, nameof(Delete));

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var type = await _unitOfWork.GetRepository<ProductType, int>().GetByIdAsync(id);
            if (type is null) return NotFound();

            // The DB deletes products together with their type (cascade), so block it
            var productsCount = await _unitOfWork.GetRepository<Product, int>()
                .CountAsync(new TotalProductsSpecifications(new ProductQueryParameters { TypeId = id }));

            if (productsCount > 0)
            {
                TempData["Error"] = $"Cannot delete \"{type.Name}\": it has {productsCount} product(s). Move or delete them first.";
                return RedirectToAction(nameof(Index));
            }

            _unitOfWork.GetRepository<ProductType, int>().DeleteAsync(type);
            await _unitOfWork.SaveChangesAsync();

            TempData["Success"] = $"Type \"{type.Name}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- helpers ----------------
        private async Task<IActionResult> LoadView(int? id, string viewName)
        {
            if (id is null) return NotFound();

            var type = await _unitOfWork.GetRepository<ProductType, int>().GetByIdAsync(id.Value);
            if (type is null) return NotFound();

            return View(viewName, _mapper.Map<ProductType, LookupViewModel>(type));
        }

        private async Task<bool> NameExistsAsync(string name, int? exceptId)
        {
            var types = await _unitOfWork.GetRepository<ProductType, int>().GetAllAsync();
            return types.Any(t => t.Id != exceptId
                                  && t.Name.Trim().ToLower() == name.Trim().ToLower());
        }
    }
}