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
    public class FoundItemsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public FoundItemsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: FoundItems
        public async Task<IActionResult> Index(string? searchString, int? categoryId)
        {
            var items = _context.FoundItems
                .Include(f => f.Category)
                .Include(f => f.User)
                .Where(f => f.Status == "Approved")
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                items = items.Where(f => f.Name.Contains(searchString) || f.Location.Contains(searchString) || f.Description.Contains(searchString));
            }

            if (categoryId.HasValue)
            {
                items = items.Where(f => f.CategoryId == categoryId.Value);
            }

            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.SearchString = searchString;
            ViewBag.CategoryId = categoryId;

            return View(await items.OrderByDescending(f => f.CreatedDate).ToListAsync());
        }

        // GET: FoundItems/MyItems
        public async Task<IActionResult> MyItems()
        {
            var userId = _userManager.GetUserId(User);
            var items = await _context.FoundItems
                .Include(f => f.Category)
                .Where(f => f.UserId == userId)
                .OrderByDescending(f => f.CreatedDate)
                .ToListAsync();

            return View(items);
        }

        // GET: FoundItems/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var foundItem = await _context.FoundItems
                .Include(f => f.Category)
                .Include(f => f.User)
                .Include(f => f.Claims)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (foundItem == null)
            {
                return NotFound();
            }

            return View(foundItem);
        }

        // GET: FoundItems/Create
        public IActionResult Create()
        {
            ViewBag.Categories = new SelectList(_context.Categories.Where(c => c.IsActive), "Id", "Name");
            return View();
        }

        // POST: FoundItems/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(FoundItemViewModel model)
        {
            if (ModelState.IsValid)
            {
                var foundItem = new FoundItem
                {
                    Name = model.Name,
                    Description = model.Description,
                    CategoryId = model.CategoryId,
                    Location = model.Location,
                    DateFound = model.DateFound,
                    UserId = _userManager.GetUserId(User) ?? string.Empty
                };

                // Handle image upload
                if (model.ImageFile != null && model.ImageFile.Length > 0)
                {
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "founditems");
                    Directory.CreateDirectory(uploadsFolder);
                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + model.ImageFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await model.ImageFile.CopyToAsync(fileStream);
                    }

                    foundItem.ImagePath = "/uploads/founditems/" + uniqueFileName;
                }

                _context.Add(foundItem);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Found item added successfully! Awaiting admin approval.";
                return RedirectToAction(nameof(MyItems));
            }

            ViewBag.Categories = new SelectList(_context.Categories.Where(c => c.IsActive), "Id", "Name", model.CategoryId);
            return View(model);
        }

        // GET: FoundItems/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var foundItem = await _context.FoundItems.FindAsync(id);
            if (foundItem == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (foundItem.UserId != userId)
            {
                return Forbid();
            }

            var model = new FoundItemViewModel
            {
                Id = foundItem.Id,
                Name = foundItem.Name,
                Description = foundItem.Description,
                CategoryId = foundItem.CategoryId,
                Location = foundItem.Location,
                DateFound = foundItem.DateFound,
                ImagePath = foundItem.ImagePath
            };

            ViewBag.Categories = new SelectList(_context.Categories.Where(c => c.IsActive), "Id", "Name", model.CategoryId);
            return View(model);
        }

        // POST: FoundItems/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, FoundItemViewModel model)
        {
            if (id != model.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var foundItem = await _context.FoundItems.FindAsync(id);
                    if (foundItem == null)
                    {
                        return NotFound();
                    }

                    var userId = _userManager.GetUserId(User);
                    if (foundItem.UserId != userId)
                    {
                        return Forbid();
                    }

                    foundItem.Name = model.Name;
                    foundItem.Description = model.Description;
                    foundItem.CategoryId = model.CategoryId;
                    foundItem.Location = model.Location;
                    foundItem.DateFound = model.DateFound;

                    // Handle new image upload
                    if (model.ImageFile != null && model.ImageFile.Length > 0)
                    {
                        // Delete old image
                        if (!string.IsNullOrEmpty(foundItem.ImagePath))
                        {
                            string oldImagePath = Path.Combine(_webHostEnvironment.WebRootPath, foundItem.ImagePath.TrimStart('/'));
                            if (System.IO.File.Exists(oldImagePath))
                            {
                                System.IO.File.Delete(oldImagePath);
                            }
                        }

                        // Upload new image
                        string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "founditems");
                        Directory.CreateDirectory(uploadsFolder);
                        string uniqueFileName = Guid.NewGuid().ToString() + "_" + model.ImageFile.FileName;
                        string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await model.ImageFile.CopyToAsync(fileStream);
                        }

                        foundItem.ImagePath = "/uploads/founditems/" + uniqueFileName;
                    }

                    // Reset to pending if edited
                    foundItem.Status = "Pending";

                    _context.Update(foundItem);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Found item updated successfully! Awaiting admin approval.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!FoundItemExists(model.Id))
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

        // POST: FoundItems/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var foundItem = await _context.FoundItems
                .Include(f => f.Claims)
                .FirstOrDefaultAsync(f => f.Id == id);
                
            if (foundItem == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (foundItem.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            // Delete related claims first
            if (foundItem.Claims != null && foundItem.Claims.Any())
            {
                _context.Claims.RemoveRange(foundItem.Claims);
            }

            // Delete image if exists
            if (!string.IsNullOrEmpty(foundItem.ImagePath))
            {
                string imagePath = Path.Combine(_webHostEnvironment.WebRootPath, foundItem.ImagePath.TrimStart('/'));
                if (System.IO.File.Exists(imagePath))
                {
                    System.IO.File.Delete(imagePath);
                }
            }

            _context.FoundItems.Remove(foundItem);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Found item deleted successfully.";
            return RedirectToAction(nameof(MyItems));
        }

        private bool FoundItemExists(int id)
        {
            return _context.FoundItems.Any(e => e.Id == id);
        }
    }
}
