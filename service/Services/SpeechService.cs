using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.Extensions.Options;
using service.Models;
using service.Services;

namespace service.Services;

public class SpeechService : ISpeechService
{
    private readonly SpeechServiceOptions _options;
    private readonly IStorageService _storageService;
    private readonly ILogger<SpeechService> _logger;

    public SpeechService(
        IOptions<SpeechServiceOptions> options,
        IStorageService storageService,
        ILogger<SpeechService> logger)
    {
        _options = options.Value ?? throw new ArgumentNullException(nameof(options));
        _storageService = storageService ?? throw new ArgumentNullException(nameof(storageService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        ValidateConfiguration();
    }

    public async Task<string> TextToSpeechAsync(string message, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Message cannot be null or empty", nameof(message));
        }

        var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
        var fileName = $"speech_output_{timestamp}.mp3";
        var tempFilePath = Path.Combine(Path.GetTempPath(), fileName);

        try
        {
            _logger.LogInformation("Starting text-to-speech conversion for message length: {MessageLength}", message.Length);

            await GenerateAudioFileAsync(message, tempFilePath, cancellationToken);
            
            _logger.LogInformation("Audio file generated successfully: {FilePath}", tempFilePath);

            var blobUrl = await _storageService.UploadFileAsync(tempFilePath, fileName, cancellationToken);
            
            _logger.LogInformation("Audio file uploaded successfully: {BlobUrl}", blobUrl);
            
            return blobUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during text-to-speech conversion");
            throw;
        }
        finally
        {
            // Clean up temporary file
            if (File.Exists(tempFilePath))
            {
                try
                {
                    File.Delete(tempFilePath);
                    _logger.LogDebug("Temporary file cleaned up: {FilePath}", tempFilePath);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to delete temporary file: {FilePath}", tempFilePath);
                }
            }
        }
    }

    private async Task GenerateAudioFileAsync(string message, string outputPath, CancellationToken cancellationToken)
    {
        var speechConfig = SpeechConfig.FromEndpoint(new Uri(_options.Endpoint), _options.ApiKey);
        speechConfig.SpeechSynthesisVoiceName = _options.VoiceName;
        
        // Set output format based on configuration
        var outputFormat = _options.OutputFormat switch
        {
            "Audio48Khz192KBitRateMonoMp3" => SpeechSynthesisOutputFormat.Audio48Khz192KBitRateMonoMp3,
            "Audio24Khz160KBitRateMonoMp3" => SpeechSynthesisOutputFormat.Audio24Khz160KBitRateMonoMp3,
            "Audio16Khz128KBitRateMonoMp3" => SpeechSynthesisOutputFormat.Audio16Khz128KBitRateMonoMp3,
            _ => SpeechSynthesisOutputFormat.Audio48Khz192KBitRateMonoMp3
        };
        
        speechConfig.SetSpeechSynthesisOutputFormat(outputFormat);

        using var audioConfig = AudioConfig.FromWavFileOutput(outputPath);
        using var speechSynthesizer = new SpeechSynthesizer(speechConfig, audioConfig);

        var result = await speechSynthesizer.SpeakTextAsync(message);
        
        switch (result.Reason)
        {
            case ResultReason.SynthesizingAudioCompleted:
                _logger.LogDebug("Speech synthesis completed successfully");
                break;
            case ResultReason.Canceled:
                var cancellation = SpeechSynthesisCancellationDetails.FromResult(result);
                var errorMessage = $"Speech synthesis was canceled: {cancellation.Reason}";
                if (cancellation.Reason == CancellationReason.Error)
                {
                    errorMessage += $". Error code: {cancellation.ErrorCode}. Error details: {cancellation.ErrorDetails}";
                }
                _logger.LogError(errorMessage);
                throw new InvalidOperationException(errorMessage);
            default:
                var defaultError = $"Speech synthesis failed with reason: {result.Reason}";
                _logger.LogError(defaultError);
                throw new InvalidOperationException(defaultError);
        }
    }

    private void ValidateConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_options.Endpoint))
        {
            throw new InvalidOperationException("Speech service endpoint is not configured");
        }

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException("Speech service API key is not configured");
        }

        if (!Uri.TryCreate(_options.Endpoint, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException("Speech service endpoint is not a valid URI");
        }
    }
}
