using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Microsoft.Extensions.Options;
using service.Models;
using service.Services;

namespace service.Services;

public class StorageService : IStorageService
{
    private readonly StorageOptions _options;
    private readonly ILogger<StorageService> _logger;
    private readonly BlobServiceClient _blobServiceClient;

    public StorageService(
        IOptions<StorageOptions> options,
        ILogger<StorageService> logger)
    {
        _options = options.Value ?? throw new ArgumentNullException(nameof(options));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        
        ValidateConfiguration();
        
        _blobServiceClient = new BlobServiceClient(_options.ConnectionString);
    }

    public async Task<string> UploadFileAsync(string filePath, string fileName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            throw new ArgumentException("File path cannot be null or empty", nameof(filePath));
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name cannot be null or empty", nameof(fileName));
        }

        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException($"File not found: {filePath}");
        }

        try
        {
            _logger.LogInformation("Starting file upload: {FileName}", fileName);

            var containerClient = _blobServiceClient.GetBlobContainerClient(_options.ContainerName);
            
            // Ensure container exists
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.BlobContainer, cancellationToken: cancellationToken);
            
            var blobClient = containerClient.GetBlobClient(fileName);
            
            var fileInfo = new FileInfo(filePath);
            _logger.LogDebug("Uploading file: {FileName}, Size: {FileSize} bytes", fileName, fileInfo.Length);

            using var fileStream = File.OpenRead(filePath);
            
            var response = await blobClient.UploadAsync(fileStream, overwrite: true, cancellationToken);
            
            if (response.GetRawResponse().Status == 201)
            {
                _logger.LogInformation("File uploaded successfully: {BlobUrl}", blobClient.Uri);
                return blobClient.Uri.ToString();
            }
            else
            {
                var error = $"Upload failed with status: {response.GetRawResponse().Status}";
                _logger.LogError(error);
                throw new InvalidOperationException(error);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file to Azure Blob Storage: {FileName}", fileName);
            throw;
        }
    }

    public async Task DeleteFileAsync(string fileName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new ArgumentException("File name cannot be null or empty", nameof(fileName));
        }

        try
        {
            _logger.LogInformation("Deleting file: {FileName}", fileName);

            var containerClient = _blobServiceClient.GetBlobContainerClient(_options.ContainerName);
            var blobClient = containerClient.GetBlobClient(fileName);
            
            var response = await blobClient.DeleteIfExistsAsync(cancellationToken: cancellationToken);
            
            if (response.Value)
            {
                _logger.LogInformation("File deleted successfully: {FileName}", fileName);
            }
            else
            {
                _logger.LogWarning("File not found or already deleted: {FileName}", fileName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file from Azure Blob Storage: {FileName}", fileName);
            throw;
        }
    }

    private static string GetContentType(string fileName)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();
        return extension switch
        {
            ".mp3" => "audio/mpeg",
            ".wav" => "audio/wav",
            ".mp4" => "audio/mp4",
            ".ogg" => "audio/ogg",
            _ => "application/octet-stream"
        };
    }

    private void ValidateConfiguration()
    {
        if (string.IsNullOrWhiteSpace(_options.ConnectionString))
        {
            throw new InvalidOperationException("Storage connection string is not configured");
        }

        if (string.IsNullOrWhiteSpace(_options.ContainerName))
        {
            throw new InvalidOperationException("Storage container name is not configured");
        }
    }
}
