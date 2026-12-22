using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyWebsiteMS.Models;

namespace MyWebsiteMS.Controllers;

[Authorize] // must be logged in
public class DevicesController : Controller
{
    private readonly AppDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _environment; // tells us where the wwwroot folder is

    // Photo rules: only these file types, and at most 2 MB
    private static readonly string[] AllowedPhotoTypes = { ".jpg", ".jpeg", ".png", ".webp" };
    private const long MaxPhotoSize = 2 * 1024 * 1024;

    public DevicesController(AppDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment environment)
    {
        _context = context;
        _userManager = userManager;
        _environment = environment;
    }

    // READ: all devices (Admin and User)
    public async Task<IActionResult> Index()
    {
        var devices = await _context.Devices.OrderByDescending(d => d.Id).ToListAsync();
        return View(devices);
    }

    // READ: one device (Admin and User)
    public async Task<IActionResult> Details(int id)
    {
        var device = await _context.Devices.FindAsync(id);
        if (device == null) return NotFound();

        // Hide the request form if this User already requested the device
        string? myId = _userManager.GetUserId(User);
        ViewData["AlreadyRequested"] = await _context.DeviceRequests
            .AnyAsync(r => r.DeviceId == id && r.UserId == myId);

        return View(device);
    }

    // CREATE: show the empty form
    [Authorize(Roles = "Admin")]
    public IActionResult Create()
    {
        return View();
    }

    // CREATE: receive the form and save
    // "photo" is the file from <input type="file" name="photo">. It is empty if no file was chosen.
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Device device, IFormFile? photo)
    {
        CheckPhoto(photo);
        if (!ModelState.IsValid) return View(device);

        if (photo != null)
        {
            device.ImagePath = await SavePhotoAsync(photo);
        }

        _context.Devices.Add(device);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{device.Name} was added.";
        return RedirectToAction(nameof(Index));
    }

    // UPDATE: show the form with the current values
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var device = await _context.Devices.FindAsync(id);
        if (device == null) return NotFound();
        return View(device);
    }

    // UPDATE: save the changes
    [HttpPost]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Device device, IFormFile? photo)
    {
        if (id != device.Id) return NotFound();

        // Read the current photo from the database, because the form does not send it back
        var saved = await _context.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id);
        if (saved == null) return NotFound();
        device.ImagePath = saved.ImagePath;

        CheckPhoto(photo);
        if (!ModelState.IsValid) return View(device);

        // A new photo replaces the old one. No new photo keeps the old one.
        if (photo != null)
        {
            DeletePhoto(saved.ImagePath);
            device.ImagePath = await SavePhotoAsync(photo);
        }

        _context.Devices.Update(device);
        await _context.SaveChangesAsync();
        TempData["Success"] = $"{device.Name} was updated.";
        return RedirectToAction(nameof(Index));
    }

    // DELETE: ask for confirmation
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var device = await _context.Devices.FindAsync(id);
        if (device == null) return NotFound();
        return View(device);
    }

    // DELETE: really delete
    [HttpPost, ActionName("Delete")]
    [Authorize(Roles = "Admin")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var device = await _context.Devices.FindAsync(id);
        if (device == null) return NotFound();

        _context.Devices.Remove(device);
        await _context.SaveChangesAsync();
        DeletePhoto(device.ImagePath); // the photo file goes too
        TempData["Success"] = $"{device.Name} was deleted.";
        return RedirectToAction(nameof(Index));
    }

    // ---------- Photo helpers ----------

    // Server-side check. JavaScript checks the same rules, but a user can turn JavaScript off.
    private void CheckPhoto(IFormFile? photo)
    {
        if (photo == null) return;

        string extension = Path.GetExtension(photo.FileName).ToLowerInvariant();
        if (!AllowedPhotoTypes.Contains(extension) || !photo.ContentType.StartsWith("image/"))
        {
            ModelState.AddModelError("photo", "Choose a JPG, PNG or WEBP image.");
        }
        else if (photo.Length > MaxPhotoSize)
        {
            ModelState.AddModelError("photo", "The photo must be 2 MB or smaller.");
        }
    }

    // Saves the file in wwwroot/uploads/devices and returns its web address
    private async Task<string> SavePhotoAsync(IFormFile photo)
    {
        string folder = Path.Combine(_environment.WebRootPath, "uploads", "devices");
        Directory.CreateDirectory(folder); // does nothing if the folder is already there

        // A new random name, so two photos never have the same name
        // and the name the user typed is never used on our server
        string fileName = Guid.NewGuid() + Path.GetExtension(photo.FileName).ToLowerInvariant();

        using (var stream = new FileStream(Path.Combine(folder, fileName), FileMode.Create))
        {
            await photo.CopyToAsync(stream);
        }

        return "/uploads/devices/" + fileName;
    }

    // Deletes an old photo file, if there is one
    private void DeletePhoto(string? imagePath)
    {
        if (string.IsNullOrEmpty(imagePath)) return;

        string fullPath = Path.Combine(_environment.WebRootPath, "uploads", "devices", Path.GetFileName(imagePath));
        if (System.IO.File.Exists(fullPath))
        {
            System.IO.File.Delete(fullPath);
        }
    }
}
