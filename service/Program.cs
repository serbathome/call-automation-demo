using Azure.Communication;
using Azure.Communication.CallAutomation;
using Azure.Messaging;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using service.Extensions;
using service.Services;
using service.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Add configuration validation
builder.Services.AddConfigurationValidation();

// Add call automation services
builder.Services.AddCallAutomationServices(builder.Configuration);

// Add enhanced logging
builder.Services.AddLogging(loggingBuilder =>
{
    loggingBuilder.AddConsole();
    loggingBuilder.AddDebug();
});

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

// Add static file serving for audio files
app.UseStaticFiles();

// Add exception handling middleware
app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (Exception ex)
    {
        app.Logger.LogError(ex, "Unhandled exception occurred");
        context.Response.StatusCode = 500;
        await context.Response.WriteAsync("An error occurred while processing your request.");
    }
});

app.MapGet("/makecall", async (
    string phone, 
    string message, 
    ICallAutomationService callAutomationService,
    ISpeechService speechService,
    IOptions<CallAutomationOptions> options,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    logger.LogInformation("Make call request received for phone: {Phone}", phone);
    
    // Validate phone number parameter
    if (string.IsNullOrWhiteSpace(phone))
    {
        logger.LogError("Phone number parameter is required");
        return Results.BadRequest("Phone number parameter is required");
    }
    
    // Validate message parameter
    if (string.IsNullOrWhiteSpace(message))
    {
        logger.LogError("Message parameter is required");
        return Results.BadRequest("Message parameter is required");
    }

    try
    {
        // Create callback URL
        var callbackUrl = $"{options.Value.CallbackBaseUrl}/callback";
        
        // Create the call
        var callConnectionId = await callAutomationService.CreateCallAsync(phone, callbackUrl, cancellationToken);
        
        // Prepare audio for the call
        var audioUrl = await callAutomationService.PrepareAudioForCallAsync(message, callConnectionId, cancellationToken);

        logger.LogInformation("Call created successfully. Connection ID: {CallConnectionId}", callConnectionId);

        return Results.Ok(new
        {
            CallConnectionId = callConnectionId,
            PhoneNumber = phone,
            AudioUrl = audioUrl
        });
    }
    catch (ArgumentException ex)
    {
        logger.LogError(ex, "Invalid argument provided");
        return Results.BadRequest(ex.Message);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error creating call for phone: {Phone}", phone);
        return Results.Problem($"Failed to create call: {ex.Message}");
    }
})
.WithName("MakeCall")
.WithOpenApi()
.WithSummary("Initiates a phone call with a text-to-speech message")
.WithDescription("Creates a call to the specified phone number and plays the provided message using text-to-speech");

app.MapPost("/callback", async (
    [FromBody] CloudEvent[] events,
    ICallAutomationService callAutomationService,
    ILogger<Program> logger,
    CancellationToken cancellationToken) =>
{
    logger.LogInformation("Callback received with {EventCount} events", events.Length);
    
    if (events == null || events.Length == 0)
    {
        logger.LogWarning("No events received in callback");
        return Results.BadRequest("No events received");
    }

    try
    {
        var callBackEvent = CallAutomationEventParser.Parse(events.FirstOrDefault());
        
        if (callBackEvent == null)
        {
            logger.LogWarning("Unable to parse callback event");
            return Results.BadRequest("Unable to parse event");
        }

        var eventType = callBackEvent.GetType().Name;
        var callConnectionId = callBackEvent.CallConnectionId;
        
        logger.LogInformation("Processing event: {EventType} for connection: {CallConnectionId}", eventType, callConnectionId);

        switch (callBackEvent)
        {
            case CallConnected ev:
                logger.LogInformation("Call connected for connection: {CallConnectionId}", ev.CallConnectionId);
                await callAutomationService.HandleCallbackAsync(ev.CallConnectionId, "callconnected", ev, cancellationToken);
                break;
                
            case PlayCompleted ev:
                logger.LogInformation("Audio playback completed for connection: {CallConnectionId}", ev.CallConnectionId);
                await callAutomationService.HandleCallbackAsync(ev.CallConnectionId, "playcompleted", ev, cancellationToken);
                break;
                
            case PlayFailed ev:
                logger.LogError("Audio playback failed for connection: {CallConnectionId}, Reason: {Reason}", 
                    ev.CallConnectionId, ev.ResultInformation?.Message);
                await callAutomationService.HandleCallbackAsync(ev.CallConnectionId, "playfailed", ev, cancellationToken);
                break;
                
            default:
                logger.LogInformation("Received unhandled event type: {EventType} for connection: {CallConnectionId}", 
                    eventType, callConnectionId);
                break;
        }

        return Results.Ok();
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error processing callback events");
        return Results.Problem("Error processing callback events");
    }
})
.WithName("Callback")
.WithOpenApi()
.WithSummary("Handles call automation events")
.WithDescription("Processes callbacks from Azure Communication Services Call Automation");

// Health check endpoint
app.MapGet("/health", () =>
{
    return Results.Ok(new { Status = "Healthy", Timestamp = DateTime.UtcNow });
})
.WithName("HealthCheck")
.WithOpenApi()
.WithSummary("Health check endpoint")
.WithDescription("Returns the health status of the service");

app.Run();


