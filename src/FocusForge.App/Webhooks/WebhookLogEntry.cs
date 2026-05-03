#nullable enable

using System;

namespace FocusForge.App.Webhooks;

/// <summary>
/// An immutable record of a webhook delivery attempt. Never contains secrets.
/// </summary>
public sealed record WebhookLogEntry(
    DateTime Timestamp,
    string EventType,
    bool Success,
    string? ErrorMessage);
