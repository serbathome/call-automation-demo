using System.ComponentModel.DataAnnotations;

namespace service.Models;

public class StorageOptions
{
    public const string SectionName = "Storage";
    
    [Required]
    public string ConnectionString { get; set; } = string.Empty;
    
    [Required]
    public string ContainerName { get; set; } = "speech-files";
}
