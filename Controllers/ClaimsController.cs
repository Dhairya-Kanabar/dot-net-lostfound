using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LostAndFoundSystem.Data;
using LostAndFoundSystem.Models;

namespace LostAndFoundSystem.Controllers
{
    [Authorize]
    public class ClaimsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ClaimsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Claims/MyClaims
        public async Task<IActionResult> MyClaims()
        {
            var userId = _userManager.GetUserId(User);
            var claims = await _context.Claims
                .Include(c => c.LostItem)
                    .ThenInclude(l => l!.Category)
                .Include(c => c.FoundItem)
                    .ThenInclude(f => f!.Category)
                .Include(c => c.User)
                .Where(c => c.UserId == userId)
                .OrderByDescending(c => c.ClaimDate)
                .ToListAsync();

            return View(claims);
        }

        // POST: Claims/ClaimFoundItem/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClaimFoundItem(int foundItemId, string message)
        {
            var userId = _userManager.GetUserId(User);

            // Check if already claimed
            var existingClaim = await _context.Claims
                .FirstOrDefaultAsync(c => c.FoundItemId == foundItemId && c.UserId == userId);

            if (existingClaim != null)
            {
                TempData["Error"] = "You have already submitted a claim for this item.";
                return RedirectToAction("Details", "FoundItems", new { id = foundItemId });
            }

            var claim = new Claim
            {
                FoundItemId = foundItemId,
                UserId = userId ?? string.Empty,
                Message = message,
                Status = "Pending"
            };

            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Claim submitted successfully! Awaiting admin review.";
            return RedirectToAction("Details", "FoundItems", new { id = foundItemId });
        }

        // POST: Claims/ClaimLostItem/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ClaimLostItem(int lostItemId, string message)
        {
            var userId = _userManager.GetUserId(User);

            // Check if already claimed
            var existingClaim = await _context.Claims
                .FirstOrDefaultAsync(c => c.LostItemId == lostItemId && c.UserId == userId);

            if (existingClaim != null)
            {
                TempData["Error"] = "You have already submitted a claim for this item.";
                return RedirectToAction("Details", "LostItems", new { id = lostItemId });
            }

            var claim = new Claim
            {
                LostItemId = lostItemId,
                UserId = userId ?? string.Empty,
                Message = message,
                Status = "Pending"
            };

            _context.Claims.Add(claim);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Claim submitted successfully! Awaiting admin review.";
            return RedirectToAction("Details", "LostItems", new { id = lostItemId });
        }

        // GET: Claims/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var claim = await _context.Claims
                .Include(c => c.LostItem)
                    .ThenInclude(l => l!.Category)
                .Include(c => c.FoundItem)
                    .ThenInclude(f => f!.Category)
                .Include(c => c.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (claim == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (claim.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            return View(claim);
        }

        // POST: Claims/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            var claim = await _context.Claims.FindAsync(id);
            if (claim == null)
            {
                return NotFound();
            }

            var userId = _userManager.GetUserId(User);
            if (claim.UserId != userId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            if (claim.Status != "Pending")
            {
                TempData["Error"] = "Cannot delete a claim that has been reviewed.";
                return RedirectToAction(nameof(MyClaims));
            }

            _context.Claims.Remove(claim);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Claim deleted successfully.";
            return RedirectToAction(nameof(MyClaims));
        }
    }
}
