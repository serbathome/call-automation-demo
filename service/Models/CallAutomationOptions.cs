using System.ComponentModel.DataAnnotations;

namespace service.Models;

public class CallAutomationOptions
{
    public const string SectionName = "CallAutomation";
    
    [Required]
    public string ConnectionString { get; set; } = string.Empty;
    
    [Required]
    public string CallbackBaseUrl { get; set; } = string.Empty;
    
    [Required]
    public string CallerPhoneNumber { get; set; } = string.Empty;
}
