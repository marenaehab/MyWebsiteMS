using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace MyWebsiteMS.Models;

// One row in the Devices table
public class Device
{
    public int Id { get; set; }

    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Brand { get; set; } = string.Empty;

    [Required, RegularExpression("Mobile|Laptop|Tablet", ErrorMessage = "Choose Mobile, Laptop or Tablet.")]
    [StringLength(30)]
    public string Type { get; set; } = string.Empty;

    [Range(1, 1000000), Display(Name = "Price (EGP)")]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Price { get; set; }

    [Range(0, 100), Display(Name = "Battery health (%)")]
    public int BatteryHealth { get; set; }

    [Range(1, 5), Display(Name = "Screen condition (1-5)")]
    public int ScreenScore { get; set; }

    [Range(1, 5), Display(Name = "Body condition (1-5)")]
    public int BodyScore { get; set; }

    [StringLength(500), Display(Name = "Known defects")]
    public string? Defects { get; set; }

    // Address of the uploaded photo, for example /uploads/devices/abc.jpg. Empty if there is no photo.
    // The controller fills it after saving the file, so it is never taken from the form.
    [StringLength(200), ValidateNever]
    public string? ImagePath { get; set; }

    // Calculated from the inspection, so it is not stored in the database
    public string Grade
    {
        get
        {
            int lowest = Math.Min(ScreenScore, BodyScore);
            if (BatteryHealth >= 85 && lowest >= 4) return "A";
            if (BatteryHealth >= 70 && lowest >= 3) return "B";
            return "C";
        }
    }
}
