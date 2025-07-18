namespace service.Services;

public interface ISpeechService
{
    Task<string> TextToSpeechAsync(string message, CancellationToken cancellationToken = default);
}

public interface IStorageService
{
    Task<string> UploadFileAsync(string filePath, string fileName, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(string fileName, CancellationToken cancellationToken = default);
}

public interface ICallAutomationService
{
    Task<string> CreateCallAsync(string phoneNumber, string callbackUrl, CancellationToken cancellationToken = default);
    Task HandleCallbackAsync(string callConnectionId, string eventType, object eventData, CancellationToken cancellationToken = default);
    Task<string> PrepareAudioForCallAsync(string message, string callConnectionId, CancellationToken cancellationToken = default);
}
