using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace MyWebsiteMS.Models;

// Runs at startup and adds the first data: roles, Admin account, sample devices
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services, IConfiguration config)
    {
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var context = services.GetRequiredService<AppDbContext>();

        // 0. Create the database and its tables if they are missing (runs the files in Migrations)
        await context.Database.MigrateAsync();

        // 1. The two roles
        foreach (var role in new[] { "Admin", "User" })
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 2. The Admin account. Email and password come from secrets.json
        string email = config["AdminAccount:Email"]
            ?? throw new InvalidOperationException("AdminAccount:Email is missing from secrets.json");
        string password = config["AdminAccount:Password"]
            ?? throw new InvalidOperationException("AdminAccount:Password is missing from secrets.json");

        var admin = await userManager.FindByEmailAsync(email);
        if (admin == null)
        {
            admin = new ApplicationUser { UserName = email, Email = email, FullName = "Store Admin" };
            var result = await userManager.CreateAsync(admin, password);
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(string.Join(" ", result.Errors.Select(e => e.Description)));
            }
        }

        if (!await userManager.IsInRoleAsync(admin, "Admin"))
        {
            await userManager.AddToRoleAsync(admin, "Admin");
        }

        // 3. Sample devices, only when the table is empty
        if (!await context.Devices.AnyAsync())
        {
            context.Devices.AddRange(
                new Device { Name = "iPhone 13 128GB", Brand = "Apple", Type = "Mobile", Price = 24500, BatteryHealth = 88, ScreenScore = 5, BodyScore = 4 },
                new Device { Name = "Galaxy S22", Brand = "Samsung", Type = "Mobile", Price = 17800, BatteryHealth = 81, ScreenScore = 4, BodyScore = 3, Defects = "Light scratches on the frame." },
                new Device { Name = "ThinkPad T14", Brand = "Lenovo", Type = "Laptop", Price = 21000, BatteryHealth = 74, ScreenScore = 4, BodyScore = 4 },
                new Device { Name = "iPad 9th Gen", Brand = "Apple", Type = "Tablet", Price = 13200, BatteryHealth = 91, ScreenScore = 4, BodyScore = 5 },
                new Device { Name = "Redmi Note 11", Brand = "Xiaomi", Type = "Mobile", Price = 5400, BatteryHealth = 66, ScreenScore = 3, BodyScore = 2, Defects = "Dent on the back cover. Battery needs replacing soon." });
            await context.SaveChangesAsync();
        }
    }
}
