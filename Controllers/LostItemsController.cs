using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using LostAndFoundSystem.Data;
using LostAndFoundSystem.Models;
using LostAndFoundSystem.Models.ViewModels;

namespace LostAndFoundSystem.Controllers
{
    [Authorize]
    public class LostItemsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public LostItemsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: LostItems
        public async Task<IActionResult> Index(string? searchString, int? categoryId, string? status)
        {
            var items = _context.LostItems
                .Include(l => l.Category)
                .Include(l => l.User)
                .Where(l => l.Status == "Approved")
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                items = items.Where(l => l.Name.Contains(searchString) || l.Location.Contains(searchString) || l.Description.Contains(searchString));
            }

            if (categoryId.HasValue)
            {
                items = items.Where(l => l.CategoryId == categoryId.Value);
            }

            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.SearchString = searchString;
            ViewBag.CategoryId = categoryId;

            return View(await items.OrderByDescending(l => l.CreatedDate).ToListAsync());
        }

        // GET: LostItems/MyItems
        public async Task<IActionResult> MyItems()
        {
            var userId = _userManager.GetUserId(User);
            var items = await _context.LostItems
                .Include(l => l.Category)
                .Where(l => l.UserId == userId)
                .OrderByDescending(l => l.CreatedDate)
                .ToListAsync();

            return View(items);
        }

        // GET: LostItems/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lostItem = await _context.LostItems
                .Include(l => l.Category)
                .Include(l => l.User)
                .Include(l => l.Claims)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (lostItem == null)
            {
                return NotFound();
            }

            return View(lostItem);
        }

        // GET: LostItems/Create
        public IActionResult Create()
        {
            ViewBag.Categories = new SelectList(_context.Categories.Where(c => c.IsActive), "Id", "Name");
            return View();
        }

        // POST: LostItems/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(LostItemViewModel model)
        {
            if (ModelState.IsValid)
            {
                var lostItem = new LostItem
                {
                    Name = model.Name,
                    Description = model.Description,
                    CategoryId = model.CategoryId,
                    Location = model.Location,
                    DateLost = model.DateLost,
                    UserId = _userManager.GetUserId(User) ?? string.Empty
                };

                // Handle image upload
                if (model.ImageFile != null && model.ImageFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "lostitems");
                    Directory.CreateDirectory(uploadsFolder);
                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + model.ImageFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ImageFile.CopyToAsync(fileStream);
                    }

                    lostItem.ImagePath = "/uploads/lostitems/" + uniqueFileName;
                }

                _context.Add(lostItem);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Lost item added successfully! Awaiting admin approval.";
                return RedirectToAction(nameof(MyItems));
            }

            ViewBag.Categories = new SelectList(_context.Categories.Where(c => c.IsActive), "Id", "Name", model.CategoryId);
            return View(model);
        }

        // GET: LostItems/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lostItem = await _context.LostItems.FindAsync(id);
            if (lostItem == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (lostItem.UserId != userId)
            {
                return Forbid();
            }

            var model = new LostItemViewModel
            {
                Id = lostItem.Id,
                Name = lostItem.Name,
                Description = lostItem.Description,
                CategoryId = lostItem.CategoryId,
                Location = lostItem.Location,
                DateLost = lostItem.DateLost,
                ImagePath = lostItem.ImagePath
            };

            ViewBag.Categories = new SelectList(_context.Categories.Where(c => c.IsActive), "Id", "Name", model.CategoryId);
            return View(model);
        }

        // POST: LostItems/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, LostItemViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var lostItem = await _context.LostItems.FindAsync(id);
                    if (lostItem == null)
                    {
                        return NotFound();
                    }

                    var userId = _userManager.GetUserId(User);
                    if (lostItem.UserId != userId)
                    {
                        return Forbid();
                    }

                    lostItem.Name = model.Name;
                    lostItem.Description = model.Description;
                    lostItem.CategoryId = model.CategoryId;
                    lostItem.Location = model.Location;
                    lostItem.DateLost = model.DateLost;

                    // Handle new image upload
                    if (model.ImageFile != null && model.ImageFile.Length > 0)
                    {
                        // Delete old image
                        if (!string.IsNullOrEmpty(lostItem.ImagePath))
                        {
                            string oldImagePath = Path.Combine(_webHostEnvironment.WebRootPath, lostItem.ImagePath.TrimStart('/'));
                            if (System.IO.File.Exists(oldImagePath))
                            {
                                System.IO.File.Delete(oldImagePath);
                            }
                        }

                        // Upload new image
                        string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "lostitems");
                        Directory.CreateDirectory(uploadsFolder);
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + model.ImageFile.FileName;
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await model.ImageFile.CopyToAsync(fileStream);
                        }

                        lostItem.ImagePath = "/uploads/lostitems/" + uniqueFileName;
                    }

                    // Reset to pending if edited
                    lostItem.Status = "Pending";

                    _context.Update(lostItem);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Lost item updated successfully! Awaiting admin approval.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LostItemExists(model.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(MyItems));
            }

            ViewBag.Categories = new SelectList(_context.Categories.Where(c => c.IsActive), "Id", "Name", model.CategoryId);
            return View(model);
        }

        // POST: LostItems/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var lostItem = await _context.LostItems
                .Include(l => l.Claims)
                .FirstOrDefaultAsync(l => l.Id == id);
                
            if (lostItem == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (lostItem.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            // Delete related claims first
            if (lostItem.Claims != null && lostItem.Claims.Any())
            {
                _context.Claims.RemoveRange(lostItem.Claims);
            }

            // Delete image if exists
            if (!string.IsNullOrEmpty(lostItem.ImagePath))
            {
                string imagePath = Path.Combine(_webHostEnvironment.WebRootPath, lostItem.ImagePath.TrimStart('/'));
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            _context.LostItems.Remove(lostItem);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Lost item deleted successfully.";
            return RedirectToAction(nameof(MyItems));
        }

        // POST: LostItems/MarkAsFound/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsFound(int id)
        {
            var lostItem = await _context.LostItems.FindAsync(id);
            if (lostItem == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (lostItem.UserId != userId)
            {
                return Forbid();
            }

            lostItem.Status = "Found";
            _context.Update(lostItem);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Item marked as found!";
            return RedirectToAction(nameof(MyItems));
        }

        private bool LostItemExists(int id)
        {
            return _context.LostItems.Any(e => e.Id == id);
        }
    }
}
