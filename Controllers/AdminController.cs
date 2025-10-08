using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LostAndFoundSystem.Data;
using LostAndFoundSystem.Models;
using LostAndFoundSystem.Models.ViewModels;

namespace LostAndFoundSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;

        public AdminController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager)
        {
            _context = context;
            _userManager = userManager;
            _roleManager = roleManager;
        }

        // GET: Admin/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var model = new DashboardViewModel
            {
                TotalLostItems = await _context.LostItems.CountAsync(),
                TotalFoundItems = await _context.FoundItems.CountAsync(),
                TotalReturnedItems = await _context.LostItems.CountAsync(l => l.Status == "Returned") +
                                     await _context.FoundItems.CountAsync(f => f.Status == "Returned"),
                PendingApprovals = await _context.LostItems.CountAsync(l => l.Status == "Pending") +
                                   await _context.FoundItems.CountAsync(f => f.Status == "Pending"),
                PendingClaims = await _context.Claims.CountAsync(c => c.Status == "Pending"),
                TotalUsers = await _userManager.Users.CountAsync(),
                TotalCategories = await _context.Categories.CountAsync(),

                RecentLostItems = await _context.LostItems
                    .Include(l => l.Category)
                    .Include(l => l.User)
                    .OrderByDescending(l => l.CreatedDate)
                    .Take(5)
                    .ToListAsync(),

                RecentFoundItems = await _context.FoundItems
                    .Include(f => f.Category)
                    .Include(f => f.User)
                    .OrderByDescending(f => f.CreatedDate)
                    .Take(5)
                    .ToListAsync(),

                RecentClaims = await _context.Claims
                    .Include(c => c.User)
                    .Include(c => c.LostItem)
                    .Include(c => c.FoundItem)
                    .OrderByDescending(c => c.ClaimDate)
                    .Take(5)
                    .ToListAsync()
            };

            return View(model);
        }

        // GET: Admin/VerifyLostItems
        public async Task<IActionResult> VerifyLostItems()
        {
            var items = await _context.LostItems
                .Include(l => l.Category)
                .Include(l => l.User)
                .Where(l => l.Status == "Pending")
                .OrderByDescending(l => l.CreatedDate)
                .ToListAsync();

            return View(items);
        }

        // POST: Admin/ApproveLostItem/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveLostItem(int id, string? adminNotes)
        {
            var item = await _context.LostItems.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            item.Status = "Approved";
            item.AdminNotes = adminNotes;

            _context.Update(item);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Lost item approved successfully.";
            return RedirectToAction(nameof(VerifyLostItems));
        }

        // POST: Admin/RejectLostItem/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectLostItem(int id, string? adminNotes)
        {
            var item = await _context.LostItems.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            item.Status = "Rejected";
            item.AdminNotes = adminNotes;

            _context.Update(item);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Lost item rejected.";
            return RedirectToAction(nameof(VerifyLostItems));
        }

        // GET: Admin/VerifyFoundItems
        public async Task<IActionResult> VerifyFoundItems()
        {
            var items = await _context.FoundItems
                .Include(f => f.Category)
                .Include(f => f.User)
                .Where(f => f.Status == "Pending")
                .OrderByDescending(f => f.CreatedDate)
                .ToListAsync();

            return View(items);
        }

        // POST: Admin/ApproveFoundItem/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveFoundItem(int id, string? adminNotes)
        {
            var item = await _context.FoundItems.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            item.Status = "Approved";
            item.AdminNotes = adminNotes;

            _context.Update(item);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Found item approved successfully.";
            return RedirectToAction(nameof(VerifyFoundItems));
        }

        // POST: Admin/RejectFoundItem/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectFoundItem(int id, string? adminNotes)
        {
            var item = await _context.FoundItems.FindAsync(id);
            if (item == null)
            {
                return NotFound();
            }

            item.Status = "Rejected";
            item.AdminNotes = adminNotes;

            _context.Update(item);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Found item rejected.";
            return RedirectToAction(nameof(VerifyFoundItems));
        }

        // GET: Admin/VerifyClaims
        public async Task<IActionResult> VerifyClaims()
        {
            var claims = await _context.Claims
                .Include(c => c.User)
                .Include(c => c.LostItem)
                    .ThenInclude(l => l!.Category)
                .Include(c => c.LostItem)
                    .ThenInclude(l => l!.User)
                .Include(c => c.FoundItem)
                    .ThenInclude(f => f!.Category)
                .Include(c => c.FoundItem)
                    .ThenInclude(f => f!.User)
                .Where(c => c.Status == "Pending")
                .OrderByDescending(c => c.ClaimDate)
                .ToListAsync();

            return View(claims);
        }

        // POST: Admin/ApproveClaim/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveClaim(int id, string? adminNotes)
        {
            var claim = await _context.Claims
                .Include(c => c.LostItem)
                .Include(c => c.FoundItem)
                .FirstOrDefaultAsync(c => c.Id == id);

            if (claim == null)
            {
                return NotFound();
            }

            claim.Status = "Approved";
            claim.AdminNotes = adminNotes;
            claim.ReviewedDate = DateTime.Now;

            // Mark item as Returned
            if (claim.LostItem != null)
            {
                claim.LostItem.Status = "Returned";
            }
            if (claim.FoundItem != null)
            {
                claim.FoundItem.Status = "Returned";
            }

            _context.Update(claim);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Claim approved successfully! Item marked as returned.";
            return RedirectToAction(nameof(VerifyClaims));
        }

        // POST: Admin/RejectClaim/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RejectClaim(int id, string? adminNotes)
        {
            var claim = await _context.Claims.FindAsync(id);
            if (claim == null)
            {
                return NotFound();
            }

            claim.Status = "Rejected";
            claim.AdminNotes = adminNotes;
            claim.ReviewedDate = DateTime.Now;

            _context.Update(claim);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Claim rejected.";
            return RedirectToAction(nameof(VerifyClaims));
        }

        // GET: Admin/ManageUsers
        public async Task<IActionResult> ManageUsers()
        {
            var users = await _userManager.Users.ToListAsync();
            return View(users);
        }

        // POST: Admin/MakeAdmin/userId
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MakeAdmin(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            if (!await _roleManager.RoleExistsAsync("Admin"))
            {
                await _roleManager.CreateAsync(new IdentityRole("Admin"));
            }

            if (!await _userManager.IsInRoleAsync(user, "Admin"))
            {
                await _userManager.AddToRoleAsync(user, "Admin");
                TempData["Success"] = $"{user.FullName} has been granted Admin role.";
            }
            else
            {
                TempData["Info"] = $"{user.FullName} is already an Admin.";
            }

            return RedirectToAction(nameof(ManageUsers));
        }

        // POST: Admin/RemoveAdmin/userId
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoveAdmin(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound();
            }

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                await _userManager.RemoveFromRoleAsync(user, "Admin");
                TempData["Success"] = $"Admin role removed from {user.FullName}.";
            }
            else
            {
                TempData["Info"] = $"{user.FullName} is not an Admin.";
            }

            return RedirectToAction(nameof(ManageUsers));
        }

        // GET: Admin/ManageCategories
        public async Task<IActionResult> ManageCategories()
        {
            var categories = await _context.Categories.ToListAsync();
            return View(categories);
        }

        // GET: Admin/CreateCategory
        public IActionResult CreateCategory()
        {
            return View();
        }

        // POST: Admin/CreateCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(Category category)
        {
            if (ModelState.IsValid)
            {
                _context.Add(category);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Category created successfully.";
                return RedirectToAction(nameof(ManageCategories));
            }

            return View(category);
        }

        // GET: Admin/EditCategory/5
        public async Task<IActionResult> EditCategory(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            return View(category);
        }

        // POST: Admin/EditCategory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, Category category)
        {
            if (id != category.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(category);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Category updated successfully.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CategoryExists(category.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(ManageCategories));
            }

            return View(category);
        }

        // POST: Admin/DeleteCategory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category == null)
            {
                return NotFound();
            }

            // Check if category is in use
            var inUse = await _context.LostItems.AnyAsync(l => l.CategoryId == id) ||
                        await _context.FoundItems.AnyAsync(f => f.CategoryId == id);

            if (inUse)
            {
                TempData["Error"] = "Cannot delete category as it is being used by items.";
                return RedirectToAction(nameof(ManageCategories));
            }

            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Category deleted successfully.";
            return RedirectToAction(nameof(ManageCategories));
        }

        private bool CategoryExists(int id)
        {
            return _context.Categories.Any(e => e.Id == id);
        }
    }
}
