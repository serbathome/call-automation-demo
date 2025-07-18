using System.ComponentModel.DataAnnotations;

namespace service.Models;

public class SpeechServiceOptions
{
    public const string SectionName = "SpeechService";
    
    [Required]
    public string Endpoint { get; set; } = string.Empty;
    
    [Required]
    public string ApiKey { get; set; } = string.Empty;
    
    public string VoiceName { get; set; } = "en-US-AvaMultilingualNeural";
    public string OutputFormat { get; set; } = "Audio48Khz192KBitRateMonoMp3";
}
