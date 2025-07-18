using Azure.Communication;
using Azure.Communication.CallAutomation;
using Azure.Messaging;
using Microsoft.Extensions.Options;
using service.Models;
using service.Services;

namespace service.Services;

public class CallAutomationService : ICallAutomationService
{
    private readonly CallAutomationOptions _options;
    private readonly ISpeechService _speechService;
    private readonly ILogger<CallAutomationService> _logger;
    private readonly CallAutomationClient _callAutomationClient;
    private readonly Dictionary<string, string> _activeConnections;

    public CallAutomationService(
        IOptions<CallAutomationOptions> options,
        ISpeechService speechService,
        ILogger<CallAutomationService> logger)
    {
        _options = options.Value ?? throw new ArgumentNullException(nameof(options));
        _speechService = speechService ?? throw new ArgumentNullException(nameof(speechService));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        ValidateConfiguration();
        
        _callAutomationClient = new CallAutomationClient(_options.ConnectionString);
        _activeConnections = new Dictionary<string, string>();
    }

    public async Task<string> CreateCallAsync(string phoneNumber, string callbackUrl, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
        {
            throw new ArgumentException("Phone number cannot be null or empty", nameof(phoneNumber));
        }

        if (string.IsNullOrWhiteSpace(callbackUrl))
        {
            throw new ArgumentException("Callback URL cannot be null or empty", nameof(callbackUrl));
        }

        try
        {
            _logger.LogInformation("Creating call to phone number: {PhoneNumber}", phoneNumber);

            var callInvite = new CallInvite(
                new PhoneNumberIdentifier(phoneNumber),
                new PhoneNumberIdentifier(_options.CallerPhoneNumber)
            );

            var createCallResult = await _callAutomationClient.CreateCallAsync(
                callInvite,
                new Uri(callbackUrl),
                cancellationToken: cancellationToken
            );

            var callConnectionId = createCallResult.Value.CallConnection.CallConnectionId;
            
            _logger.LogInformation("Call created successfully. Connection ID: {CallConnectionId}", callConnectionId);
            
            return callConnectionId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating call to phone number: {PhoneNumber}", phoneNumber);
            throw;
        }
    }

    public async Task HandleCallbackAsync(string callConnectionId, string eventType, object eventData, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(callConnectionId))
        {
            throw new ArgumentException("Call connection ID cannot be null or empty", nameof(callConnectionId));
        }

        try
        {
            _logger.LogInformation("Handling callback event: {EventType} for connection: {CallConnectionId}", eventType, callConnectionId);

            // Handle different event types
            switch (eventType.ToLowerInvariant())
            {
                case "callconnected":
                    await HandleCallConnectedAsync(callConnectionId, cancellationToken);
                    break;
                case "playcompleted":
                    await HandlePlayCompletedAsync(callConnectionId, cancellationToken);
                    break;
                case "playfailed":
                    await HandlePlayFailedAsync(callConnectionId, eventData, cancellationToken);
                    break;
                default:
                    _logger.LogInformation("Unhandled event type: {EventType}", eventType);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling callback for connection: {CallConnectionId}", callConnectionId);
            throw;
        }
    }

    public async Task<string> PrepareAudioForCallAsync(string message, string callConnectionId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(message))
        {
            throw new ArgumentException("Message cannot be null or empty", nameof(message));
        }

        if (string.IsNullOrWhiteSpace(callConnectionId))
        {
            throw new ArgumentException("Call connection ID cannot be null or empty", nameof(callConnectionId));
        }

        try
        {
            _logger.LogInformation("Preparing audio for call connection: {CallConnectionId}", callConnectionId);

            var audioUrl = await _speechService.TextToSpeechAsync(message, cancellationToken);
            
            // Store the audio URL for this connection
            _activeConnections[callConnectionId] = audioUrl;
            
            _logger.LogInformation("Audio prepared successfully for connection: {CallConnectionId}", callConnectionId);
            
            return audioUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error preparing audio for call connection: {CallConnectionId}", callConnectionId);
            throw;
        }
    }

    private async Task HandleCallConnectedAsync(string callConnectionId, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Call connected for connection: {CallConnectionId}", callConnectionId);

            var callConnection = _callAutomationClient.GetCallConnection(callConnectionId);
            var callProperties = await callConnection.GetCallConnectionPropertiesAsync(cancellationToken);
            
            var targetParticipant = callProperties.Value.Targets?.FirstOrDefault();
            
            if (targetParticipant is PhoneNumberIdentifier phoneNumber && 
                _activeConnections.TryGetValue(callConnectionId, out var audioUrl))
            {
                _logger.LogInformation("Playing audio to: {PhoneNumber}", phoneNumber.PhoneNumber);

                var audioFileUri = new Uri(audioUrl);
                var fileSource = new FileSource(audioFileUri);

                var playMediaOptions = new PlayOptions(fileSource, new PhoneNumberIdentifier[] { phoneNumber })
                {
                    Loop = false,
                    OperationContext = "PlayMessage"
                };

                var playResult = await callConnection.GetCallMedia().PlayAsync(playMediaOptions, cancellationToken);

                if (playResult.GetRawResponse().Status == 202)
                {
                    _logger.LogInformation("Successfully started playing audio for connection: {CallConnectionId}", callConnectionId);
                }
                else
                {
                    _logger.LogError("Failed to start playing audio for connection: {CallConnectionId}, Status: {Status}", 
                        callConnectionId, playResult.GetRawResponse().Status);
                }
            }
            else
            {
                _logger.LogError("Could not determine target phone number or audio URL for connection: {CallConnectionId}", callConnectionId);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling call connected event for connection: {CallConnectionId}", callConnectionId);
            throw;
        }
    }

    private async Task HandlePlayCompletedAsync(string callConnectionId, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Audio playback completed for connection: {CallConnectionId}", callConnectionId);

            var callConnection = _callAutomationClient.GetCallConnection(callConnectionId);
            await callConnection.HangUpAsync(true, cancellationToken);
            
            // Clean up the connection
            _activeConnections.Remove(callConnectionId);
            
            _logger.LogInformation("Call ended and cleaned up for connection: {CallConnectionId}", callConnectionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling play completed event for connection: {CallConnectionId}", callConnectionId);
            throw;
        }
    }

    private Task HandlePlayFailedAsync(string callConnectionId, object eventData, CancellationToken cancellationToken)
    {
        _logger.LogError("Audio playback failed for connection: {CallConnectionId}, Event data: {EventData}", 
            callConnectionId, eventData);
        
        // Clean up the connection
        _activeConnections.Remove(callConnectionId);
        
        return Task.CompletedTask;
    }

    private void ValidateConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new InvalidOperationException("Call automation connection string is not configured");
        }

        if (string.IsNullOrWhiteSpace(_options.CallbackBaseUrl))
        {
            throw new InvalidOperationException("Callback base URL is not configured");
        }

        if (string.IsNullOrWhiteSpace(_options.CallerPhoneNumber))
        {
            throw new InvalidOperationException("Caller phone number is not configured");
        }

        if (!Uri.TryCreate(_options.CallbackBaseUrl, UriKind.Absolute, out _))
        {
            throw new InvalidOperationException("Callback base URL is not a valid URI");
        }
    }
}
