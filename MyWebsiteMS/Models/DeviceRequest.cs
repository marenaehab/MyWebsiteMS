using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace MyWebsiteMS.Models;

// One row in the DeviceRequests table: a User asks the store to keep a device for them
public class DeviceRequest
{
    public int Id { get; set; }

    // Which device was requested
    public int DeviceId { get; set; }
    public Device? Device { get; set; }

    // Who asked. The controller fills it from the logged-in account, never from the form,
    // so [ValidateNever] tells MVC not to expect it in the form.
    [ValidateNever]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser? User { get; set; }

    [Required, RegularExpression("01[0-9]{9}", ErrorMessage = "Enter an 11-digit mobile number that starts with 01.")]
    [StringLength(11), Display(Name = "Mobile number")]
    public string Phone { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; } = DateTime.Now;
}
