using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWebsiteMS.Models;

namespace MyWebsiteMS.Controllers;

[Authorize] // must be logged in
public class RequestsController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public RequestsController(AppDbContext context, UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    // Admin sees every request. A User sees only their own.
    public async Task<IActionResult> Index()
    {
        var requests = _context.DeviceRequests
            .Include(r => r.Device) // also load the device of each request
            .Include(r => r.User)   // and the account that asked
            .OrderByDescending(r => r.CreatedAt);

        if (User.IsInRole("Admin"))
        {
            return View(await requests.ToListAsync());
        }

        string myId = _userManager.GetUserId(User)!;
        return View(await requests.Where(r => r.UserId == myId).ToListAsync());
    }

    // A User requests a device. The Admin does not need to request from his own store.
    [HttpPost]
    [Authorize(Roles = "User")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DeviceRequest request)
    {
        var device = await _context.Devices.FindAsync(request.DeviceId);
        if (device == null) return NotFound();

        if (!ModelState.IsValid)
        {
            TempData["Error"] = "Enter an 11-digit mobile number that starts with 01.";
            return RedirectToAction("Details", "Devices", new { id = device.Id });
        }

        // The user id comes from the login cookie, so nobody can request in another person's name
        string myId = _userManager.GetUserId(User)!;

        bool alreadyRequested = await _context.DeviceRequests
            .AnyAsync(r => r.DeviceId == device.Id && r.UserId == myId);
        if (alreadyRequested)
        {
            TempData["Error"] = $"You already requested {device.Name}.";
            return RedirectToAction(nameof(Index));
        }

        request.UserId = myId;
        request.CreatedAt = DateTime.Now;
        _context.DeviceRequests.Add(request);
        await _context.SaveChangesAsync();

        TempData["Success"] = $"Your request for {device.Name} was sent. The store will call you.";
        return RedirectToAction(nameof(Index));
    }

    // The Admin removes a request after calling the customer
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var request = await _context.DeviceRequests.FindAsync(id);
        if (request == null) return NotFound();

        _context.DeviceRequests.Remove(request);
        await _context.SaveChangesAsync();
        TempData["Success"] = "The request was removed.";
        return RedirectToAction(nameof(Index));
    }
}
