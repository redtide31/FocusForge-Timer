#nullable enable

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

using FocusForge.App.Models;
using FocusForge.App.Security;

namespace FocusForge.App.Webhooks;

/// <summary>
/// Delivers <see cref="WebhookEvent"/> payloads to a configured HTTPS endpoint
/// with optional HMAC-SHA256 signing, automatic retries, and an in-memory
/// delivery log.
/// </summary>
public sealed class WebhookService
{
    private static readonly HttpClient SharedHttpClient = CreateHttpClient();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly string _webhookUrl;
    private readonly string? _secret;
    private readonly bool _allowPrivateIps;
    private readonly List<WebhookLogEntry> _log = new();
    private readonly object _logLock = new();

    private const int MaxRetries = 3;
    private static readonly int[] BackoffSeconds = { 1, 2, 4 };

    /// <summary>
    /// Creates a new <see cref="WebhookService"/>.
    /// </summary>
    /// <param name="webhookUrl">The HTTPS endpoint to deliver events to.</param>
    /// <param name="secret">
    /// An optional plain-text secret used to compute an HMAC-SHA256 signature.
    /// Pass <c>null</c> to skip signing.
    /// </param>
    /// <param name="allowPrivateIps">
    /// When <c>true</c>, private IP addresses are allowed (development only).
    /// </param>
    public WebhookService(string webhookUrl, string? secret = null, bool allowPrivateIps = false)
    {
        _webhookUrl = webhookUrl ?? throw new ArgumentNullException(nameof(webhookUrl));
        _secret = secret;
        _allowPrivateIps = allowPrivateIps;
    }

    /// <summary>
    /// A read-only snapshot of the delivery log. Never contains secrets.
    /// </summary>
    public IReadOnlyList<WebhookLogEntry> Log
    {
        get
        {
            lock (_logLock)
            {
                return _log.ToArray();
            }
        }
    }

    /// <summary>
    /// Serializes and delivers a <see cref="WebhookEvent"/> to the configured
    /// endpoint. Retries up to 3 times with exponential back-off on transient
    /// failures.
    /// </summary>
    public async Task<(bool Success, string? Error)> SendAsync(WebhookEvent webhookEvent)
    {
        if (webhookEvent is null)
            return Fail(webhookEvent, "WebhookEvent must not be null.");

        // --- URL validation (runs on every send so a DNS change is caught) ---
        var (urlValid, urlError) = WebhookUrlValidator.ValidateUrl(_webhookUrl, _allowPrivateIps);
        if (!urlValid)
            return Fail(webhookEvent, $"URL validation failed: {urlError}");

        // --- Serialize payload ---
        string body;
        try
        {
            body = JsonSerializer.Serialize(webhookEvent, JsonOptions);
        }
        catch (Exception ex)
        {
            return Fail(webhookEvent, $"Serialization failed: {ex.Message}");
        }

        // --- Build signing headers (if secret is configured) ---
        string? signature = null;
        string? timestamp = null;

        if (!string.IsNullOrEmpty(_secret))
        {
            timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
            string signPayload = $"{timestamp}.{body}";
            signature = ComputeHmacSha256(_secret!, signPayload);
        }

        // --- Send with retries ---
        string? lastError = null;

        for (int attempt = 0; attempt < MaxRetries; attempt++)
        {
            if (attempt > 0)
            {
                int backoffIndex = Math.Min(attempt - 1, BackoffSeconds.Length - 1);
                await Task.Delay(TimeSpan.FromSeconds(BackoffSeconds[backoffIndex])).ConfigureAwait(false);
            }

            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, _webhookUrl);
                request.Content = new StringContent(body, Encoding.UTF8, "application/json");

                if (signature is not null && timestamp is not null)
                {
                    request.Headers.TryAddWithoutValidation("X-FocusForge-Signature", $"sha256={signature}");
                    request.Headers.TryAddWithoutValidation("X-FocusForge-Timestamp", timestamp);
                }

                using HttpResponseMessage response = await SharedHttpClient
                    .SendAsync(request)
                    .ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    AddLog(webhookEvent, success: true, errorMessage: null);
                    return (true, null);
                }

                lastError = $"HTTP {(int)response.StatusCode} {response.ReasonPhrase}";
            }
            catch (TaskCanceledException)
            {
                lastError = "Request timed out.";
            }
            catch (HttpRequestException ex)
            {
                lastError = $"HTTP request error: {ex.Message}";
            }
            catch (Exception ex)
            {
                lastError = $"Unexpected error: {ex.Message}";
            }

            Debug.WriteLine($"[WebhookService] Attempt {attempt + 1}/{MaxRetries} failed: {lastError}");
        }

        return Fail(webhookEvent, $"All {MaxRetries} attempts failed. Last error: {lastError}");
    }

    // -----------------------------------------------------------------------
    // Private helpers
    // -----------------------------------------------------------------------

    private (bool Success, string? Error) Fail(WebhookEvent? webhookEvent, string error)
    {
        AddLog(webhookEvent, success: false, error);
        return (false, error);
    }

    private void AddLog(WebhookEvent? webhookEvent, bool success, string? errorMessage)
    {
        var entry = new WebhookLogEntry(
            Timestamp: DateTime.UtcNow,
            EventType: webhookEvent?.Event ?? "unknown",
            Success: success,
            ErrorMessage: errorMessage);

        lock (_logLock)
        {
            _log.Add(entry);
        }
    }

    /// <summary>Visible to test project via InternalsVisibleTo.</summary>
    internal static string ComputeHmacSha256(string secret, string payload)
    {
        byte[] keyBytes = Encoding.UTF8.GetBytes(secret);
        byte[] payloadBytes = Encoding.UTF8.GetBytes(payload);

        using var hmac = new HMACSHA256(keyBytes);
        byte[] hash = hmac.ComputeHash(payloadBytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(5)
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("FocusForge/1.0");
        return client;
    }
}
