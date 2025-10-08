using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using LostAndFoundSystem.Data;
using LostAndFoundSystem.Models;

namespace LostAndFoundSystem.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _context;

    public HomeController(ILogger<HomeController> logger, ApplicationDbContext context)
    {
        _logger = logger;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.TotalLostItems = await _context.LostItems.CountAsync(l => l.Status == "Approved");
        ViewBag.TotalFoundItems = await _context.FoundItems.CountAsync(f => f.Status == "Approved");
        ViewBag.TotalReturnedItems = await _context.LostItems.CountAsync(l => l.Status == "Returned") +
                                     await _context.FoundItems.CountAsync(f => f.Status == "Returned");

        var recentLostItems = await _context.LostItems
            .Include(l => l.Category)
            .Where(l => l.Status == "Approved")
            .OrderByDescending(l => l.CreatedDate)
            .Take(6)
            .ToListAsync();

        var recentFoundItems = await _context.FoundItems
            .Include(f => f.Category)
            .Where(f => f.Status == "Approved")
            .OrderByDescending(f => f.CreatedDate)
            .Take(6)
            .ToListAsync();

        ViewBag.RecentLostItems = recentLostItems;
        ViewBag.RecentFoundItems = recentFoundItems;

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
