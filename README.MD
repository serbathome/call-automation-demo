# Azure Call Automation Demo

A .NET 8 web service that demonstrates automated phone calling capabilities using Azure Communication Services Call Automation, Azure Cognitive Services Speech, and Azure Storage.

## Table of Contents

- [Solution Overview](#solution-overview)
- [How It Works](#how-it-works)
- [Architecture](#architecture)
- [Features](#features)
- [Deployment Guide](#deployment-guide)
- [Configuration](#configuration)
- [Testing](#testing)
- [API Reference](#api-reference)
- [Troubleshooting](#troubleshooting)

## Solution Overview

This solution provides a REST API service that can:
- Initiate outbound phone calls to any phone number
- Convert text messages to speech using Azure Cognitive Services
- Play the generated audio during the call
- Handle call automation events through webhooks
- Store audio files in Azure Blob Storage

The service is built with .NET 8 and uses Azure Communication Services for call automation, Azure Cognitive Services for text-to-speech conversion, and Azure Storage for audio file management.

## How It Works

### Call Flow

1. **API Request**: Client sends a GET request to `/makecall` endpoint with phone number and message parameters
2. **Text-to-Speech**: The service converts the text message to audio using Azure Cognitive Services Speech API
3. **Audio Storage**: Generated audio file is uploaded to Azure Blob Storage
4. **Call Initiation**: Service creates an outbound call using Azure Communication Services
5. **Callback Handling**: Azure Communication Services sends webhook events to `/callback` endpoint
6. **Audio Playback**: When call connects, the service plays the generated audio file
7. **Call Completion**: Service handles call completion and cleanup

### Core Components

#### CallAutomationService
- Manages call creation and event handling
- Integrates with Azure Communication Services Call Automation SDK
- Handles call state management and audio playback

#### SpeechService
- Converts text to speech using Azure Cognitive Services
- Supports multiple audio formats and voice options
- Manages temporary file creation and cleanup

#### StorageService
- Uploads audio files to Azure Blob Storage
- Provides public URLs for audio file access
- Handles file management and cleanup

## Architecture

```
┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐
│   Client App    │    │  Call Automation │    │  Phone System   │
│                 │    │     Service      │    │                 │
└─────────┬───────┘    └─────────┬───────┘    └─────────┬───────┘
          │                      │                      │
          │ 1. /makecall         │                      │
          │    (phone, message)  │                      │
          ├─────────────────────►│                      │
          │                      │                      │
          │                      │ 2. Text-to-Speech   │
          │                      ├─────────────────────►│
          │                      │    (Azure Cognitive  │
          │                      │     Services)        │
          │                      │                      │
          │                      │ 3. Upload Audio     │
          │                      ├─────────────────────►│
          │                      │    (Azure Storage)   │
          │                      │                      │
          │                      │ 4. Create Call       │
          │                      ├─────────────────────►│
          │                      │    (Azure Comm       │
          │                      │     Services)        │
          │                      │                      │
          │                      │ 5. Callback Events   │
          │                      │◄─────────────────────┤
          │                      │                      │
          │ 6. Response          │                      │
          │◄─────────────────────┤                      │
          │                      │                      │
```

## Features

- **Outbound Call Automation**: Create calls to any phone number
- **Text-to-Speech Integration**: Convert text messages to natural-sounding speech
- **Multiple Voice Options**: Support for different voice models and languages
- **Webhook Event Handling**: Process call automation events in real-time
- **Audio File Management**: Store and serve audio files from Azure Storage
- **Health Monitoring**: Built-in health check endpoint
- **Swagger Documentation**: Interactive API documentation
- **Comprehensive Logging**: Detailed logging for monitoring and debugging
- **Error Handling**: Robust error handling and validation

## Deployment Guide

### 1. Manual Deployment of Azure Resources

#### Required Azure Services

Before deploying the application, provision the following Azure resources:

**Azure Storage Account**
- Storage account with general-purpose v2 type
- Single blob container named: `speech-files`
- Container access level: Blob (anonymous read access for blobs only)

**Azure Cognitive Services Account**
- Speech Services resource
- Standard pricing tier (S0) recommended for production
- Note the endpoint URL and access key

**Azure Communication Service**
- Communication Services resource
- Phone number resource (if outbound calling required)
- Note the connection string and acquired phone number

#### Resource Configuration

Ensure the following configurations:
- Storage account allows public blob access for audio file serving
- Cognitive Services Speech API is enabled
- Communication Services has appropriate phone number assigned
- All resources are in the same Azure region for optimal performance

### 2. Build Code

Since this is a .NET project use the following commands:

#### Prerequisites
- .NET 8 SDK installed
- Visual Studio 2022 or VS Code with C# extension

#### Build Commands

```powershell
# Navigate to the service directory
cd service

# Restore NuGet packages
dotnet restore

# Build the project
dotnet build --configuration Release

# Run the application (for local testing)
dotnet run
```

### 3. Manage Settings via Environment Variables or Configuration

#### Environment Variables

Set the following environment variables for production deployment:

```powershell
# Call Automation Settings
$env:CallAutomation__ConnectionString = "endpoint=https://your-acs.communication.azure.com/;accesskey=your-key"
$env:CallAutomation__CallbackBaseUrl = "https://your-domain.com"
$env:CallAutomation__CallerPhoneNumber = "+1234567890"

# Speech Service Settings
$env:SpeechService__Endpoint = "https://your-region.cognitiveservices.azure.com/"
$env:SpeechService__ApiKey = "your-speech-api-key"
$env:SpeechService__VoiceName = "en-US-AvaMultilingualNeural"
$env:SpeechService__OutputFormat = "Audio48Khz192KBitRateMonoMp3"

# Storage Settings
$env:Storage__ConnectionString = "DefaultEndpointsProtocol=https;AccountName=yourstorageaccount;AccountKey=your-key;EndpointSuffix=core.windows.net"
$env:Storage__ContainerName = "speech-files"
```

#### Development Configuration

For local development, update `appsettings.Development.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Information"
    }
  },
  "CallAutomation": {
    "ConnectionString": "your-acs-connection-string",
    "CallbackBaseUrl": "https://your-dev-tunnel-url",
    "CallerPhoneNumber": "your-phone-number"
  },
  "SpeechService": {
    "Endpoint": "your-speech-endpoint",
    "ApiKey": "your-speech-api-key",
    "VoiceName": "en-US-AvaMultilingualNeural",
    "OutputFormat": "Audio48Khz192KBitRateMonoMp3"
  },
  "Storage": {
    "ConnectionString": "your-storage-connection-string",
    "ContainerName": "speech-files"
  }
}
```

### 4. Expose Service Using DevTunnel

#### Install and Configure DevTunnel

```powershell
# Install devtunnel (if not already installed)
winget install Microsoft.DevTunnel

# Login to devtunnel
devtunnel user login

# Create a tunnel
devtunnel create --allow-anonymous

# Start the tunnel (replace 8080 with your service port)
devtunnel port create -p 8080

# Start hosting
devtunnel host
```

#### Update Configuration

Update your `CallbackBaseUrl` setting with the tunnel URL:

```json
{
  "CallAutomation": {
    "CallbackBaseUrl": "https://your-tunnel-id.devtunnels.ms"
  }
}
```

### 5. Test Service by Querying Endpoints

#### Health Check

```powershell
# Test health endpoint
Invoke-RestMethod -Uri "https://your-tunnel-url/health" -Method GET
```

Expected response:
```json
{
  "status": "Healthy",
  "timestamp": "2025-01-18T10:30:00.000Z"
}
```

#### Make a Call

```powershell
# Test make call endpoint
$phoneNumber = "+1234567890"
$message = "Hello, this is a test call from Azure Call Automation service."

Invoke-RestMethod -Uri "https://your-tunnel-url/makecall?phone=$phoneNumber&message=$message" -Method GET
```

Expected response:
```json
{
  "callConnectionId": "unique-call-id",
  "phoneNumber": "+1234567890",
  "audioUrl": "https://yourstorageaccount.blob.core.windows.net/speech-files/speech_output_20250118_103000.mp3"
}
```

#### Swagger UI Testing

1. Navigate to `https://your-tunnel-url/swagger` in your browser
2. Use the interactive Swagger UI to test endpoints
3. Expand the `/makecall` endpoint
4. Click "Try it out"
5. Enter phone number and message parameters
6. Execute the request

## Configuration

### Configuration Sections

#### CallAutomation
- `ConnectionString`: Azure Communication Services connection string
- `CallbackBaseUrl`: Public URL where Azure Communication Services can send callbacks
- `CallerPhoneNumber`: The phone number to use as caller ID

#### SpeechService
- `Endpoint`: Azure Cognitive Services Speech endpoint
- `ApiKey`: Access key for Speech service
- `VoiceName`: Voice model to use (e.g., "en-US-AvaMultilingualNeural")
- `OutputFormat`: Audio output format

#### Storage
- `ConnectionString`: Azure Storage account connection string
- `ContainerName`: Blob container name for audio files

### Supported Voice Names

- `en-US-AvaMultilingualNeural`
- `en-US-JennyNeural`
- `en-US-GuyNeural`
- `en-GB-LibbyNeural`
- `en-GB-RyanNeural`

### Supported Audio Formats

- `Audio48Khz192KBitRateMonoMp3`
- `Audio24Khz160KBitRateMonoMp3`
- `Audio16Khz128KBitRateMonoMp3`

## API Reference

### GET /makecall

Initiates a phone call with text-to-speech message.

#### Parameters
- `phone` (required): Target phone number in E.164 format (e.g., +1234567890)
- `message` (required): Text message to convert to speech and play during call

#### Response
```json
{
  "callConnectionId": "string",
  "phoneNumber": "string",
  "audioUrl": "string"
}
```

### POST /callback

Handles Azure Communication Services webhook events.

#### Request Body
Array of CloudEvent objects from Azure Communication Services.

#### Response
HTTP 200 OK on successful processing.

### GET /health

Returns service health status.

#### Response
```json
{
  "status": "Healthy",
  "timestamp": "2025-01-18T10:30:00.000Z"
}
```

## Troubleshooting

### Common Issues

#### Call Creation Fails
- Verify Azure Communication Services connection string
- Check if phone number is in correct E.164 format
- Ensure callback URL is publicly accessible
- Verify phone number is allowed for outbound calls

#### Audio Not Playing
- Check Azure Storage connection and container permissions
- Verify Speech service endpoint and API key
- Ensure audio file was uploaded successfully
- Check blob container allows public read access

#### Callback Events Not Received
- Verify callback URL is publicly accessible via HTTPS
- Check devtunnel is running and configured correctly
- Ensure firewall/network allows inbound HTTPS traffic
- Verify webhook endpoint is responding with HTTP 200

#### Authentication Errors
- Verify all connection strings and API keys are correct
- Check Azure resource access permissions
- Ensure services are in the same region where possible

### Logging

The service provides comprehensive logging. Check logs for:
- Call creation attempts
- Text-to-speech conversion status
- File upload operations
- Callback event processing
- Error details and stack traces

### Debug Mode

Enable detailed logging by setting log level to Debug:

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  }
}
```
