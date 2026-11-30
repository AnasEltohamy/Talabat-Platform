using Dashboard.Constants;
using Dashboard.ViewModels;
using DomainLayer.Models.IdentityModuls;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace Dashboard.Controllers
{
    // Only SuperAdmin can manage users
    [Authorize(Roles = AppRoles.SuperAdmin)]
    public class UsersController : Controller
    {
        private const int PageSize = 10;
        private static readonly string[] AllowedRoles = { "", AppRoles.Admin, AppRoles.SuperAdmin };

        private readonly UserManager<AppUser> _userManager;

        public UsersController(UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }

        // ---------------- Index ----------------
        public async Task<IActionResult> Index(string? search, int page = 1)
        {
            if (page < 1) page = 1;

            var query = _userManager.Users.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
            {
                var s = search.Trim().ToLower();
                query = query.Where(u => u.Email!.ToLower().Contains(s) || u.DisplayName.ToLower().Contains(s));
            }

            var total = await query.CountAsync();

            var users = await query
                .OrderBy(u => u.Email)
                .Skip((page - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            var model = new List<UserViewModel>();
            foreach (var u in users)
                model.Add(await ToViewModelAsync(u));

            ViewBag.Search = search;
            ViewBag.Page = page;
            ViewBag.Total = total;
            ViewBag.TotalPages = (int)Math.Ceiling(total / (double)PageSize);

            return View(model);
        }

        // ---------------- Create ----------------
        [HttpGet]
        public IActionResult Create()
        {
            LoadRoles("");
            return View(new UserFormViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Password))
                ModelState.AddModelError(nameof(model.Password), "Password is required");

            if (!AllowedRoles.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), "Invalid role");

            if (ModelState.IsValid && await _userManager.FindByEmailAsync(model.Email.Trim()) is not null)
                ModelState.AddModelError(nameof(model.Email), "This email is already registered");

            if (!ModelState.IsValid)
            {
                LoadRoles(model.Role);
                return View(model);
            }

            var user = new AppUser
            {
                DisplayName = model.DisplayName.Trim(),
                Email = model.Email.Trim(),
                UserName = model.Email.Trim()
            };

            var result = await _userManager.CreateAsync(user, model.Password!);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                LoadRoles(model.Role);
                return View(model);
            }

            if (model.Role != "")
                await _userManager.AddToRoleAsync(user, model.Role);

            TempData["Success"] = $"User \"{user.Email}\" was created.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Edit ----------------
        [HttpGet]
        public async Task<IActionResult> Edit(string? id)
        {
            if (id is null) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user is null) return NotFound();

            var role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? "";
            LoadRoles(role);

            return View(new UserFormViewModel
            {
                Id = user.Id,
                DisplayName = user.DisplayName,
                Email = user.Email ?? "",
                Role = role
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, UserFormViewModel model)
        {
            if (id != model.Id) return BadRequest();

            var user = await _userManager.FindByIdAsync(id);
            if (user is null) return NotFound();

            var oldRole = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? "";
            var me = await _userManager.GetUserAsync(User);

            if (!AllowedRoles.Contains(model.Role))
                ModelState.AddModelError(nameof(model.Role), "Invalid role");

            // nobody can change his own role (to avoid locking himself out)
            if (me is not null && me.Id == user.Id && model.Role != oldRole)
                ModelState.AddModelError(nameof(model.Role), "You cannot change your own role");

            if (!ModelState.IsValid)
            {
                model.Email = user.Email ?? "";
                LoadRoles(model.Role);
                return View(model);
            }

            user.DisplayName = model.DisplayName.Trim();
            var result = await _userManager.UpdateAsync(user);
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);

                model.Email = user.Email ?? "";
                LoadRoles(model.Role);
                return View(model);
            }

            if (oldRole != model.Role)
            {
                if (oldRole != "")
                    await _userManager.RemoveFromRoleAsync(user, oldRole);
                if (model.Role != "")
                    await _userManager.AddToRoleAsync(user, model.Role);
            }

            TempData["Success"] = $"User \"{user.Email}\" was updated.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- Delete ----------------
        [HttpGet]
        public async Task<IActionResult> Delete(string? id)
        {
            if (id is null) return NotFound();

            var user = await _userManager.FindByIdAsync(id);
            if (user is null) return NotFound();

            return View(await ToViewModelAsync(user));
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user is null) return NotFound();

            var me = await _userManager.GetUserAsync(User);
            if (me is not null && me.Id == user.Id)
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            var result = await _userManager.DeleteAsync(user);
            if (!result.Succeeded)
            {
                TempData["Error"] = $"Could not delete \"{user.Email}\".";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"User \"{user.Email}\" was deleted.";
            return RedirectToAction(nameof(Index));
        }

        // ---------------- helpers ----------------
        private async Task<UserViewModel> ToViewModelAsync(AppUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);
            return new UserViewModel
            {
                Id = user.Id,
                Email = user.Email ?? "",
                DisplayName = user.DisplayName,
                Role = roles.FirstOrDefault() ?? ""
            };
        }

        private void LoadRoles(string selected)
        {
            var items = new[]
            {
                new { Value = "", Text = "Customer (no dashboard access)" },
                new { Value = AppRoles.Admin, Text = AppRoles.Admin },
                new { Value = AppRoles.SuperAdmin, Text = AppRoles.SuperAdmin }
            };
            ViewBag.Roles = new SelectList(items, "Value", "Text", selected);
        }
    }
}