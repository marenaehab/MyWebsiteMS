using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWebsiteMS.Models;

namespace MyWebsiteMS.Controllers;

[Authorize] // must be logged in
public class HomeController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public HomeController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        ViewData["FullName"] = user?.FullName;

        var devices = await _context.Devices.OrderByDescending(d => d.Id).ToListAsync();

        // Same address, different homepage for each role
        if (User.IsInRole("Admin")) return View("AdminHome", devices);
        return View("UserHome", devices);
    }

    [AllowAnonymous]
    public IActionResult Error()
    {
        return View();
    }
}