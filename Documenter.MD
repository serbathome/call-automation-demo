# Project Documentation

## Technical Stack
- **Backend:** .NET 8 Web API
- **Cloud Services:**
  - Azure Communication Services (call automation)
  - Azure Cognitive Services Speech (text-to-speech)
  - Azure Blob Storage (audio file storage)
- **API Documentation:** Swagger (OpenAPI)
- **Logging:** Console and Debug logging via Microsoft.Extensions.Logging

## Business Logic
- Exposes a REST API endpoint (`/makecall`) to initiate outbound phone calls.
- Converts provided text messages to speech using Azure Cognitive Services.
- Plays the generated audio during the call, leveraging Azure Communication Services for call setup and management.
- Handles call automation events via webhooks for real-time call flow control.
- Stores generated audio files in Azure Blob Storage for later retrieval or playback.

## Summary
This project is a .NET 8-based web service that automates outbound phone calls, converting text to speech and managing call flows using Azure's cloud communication and storage services. The business logic is centered around a single API endpoint that orchestrates text-to-speech conversion, call initiation, event handling, and audio storage.
