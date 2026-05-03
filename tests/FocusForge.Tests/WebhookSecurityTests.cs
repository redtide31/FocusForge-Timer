#nullable enable

using FocusForge.App.Security;
using FocusForge.App.Webhooks;

namespace FocusForge.Tests;

public class WebhookSecurityTests
{
    [Fact]
    public void ValidateUrl_RejectsHttp()
    {
        var result = WebhookUrlValidator.ValidateUrl("http://example.com/hook");

        Assert.False(result.IsValid);
        Assert.Contains("HTTPS", result.ErrorMessage);
    }

    [Fact]
    public void ValidateUrl_RejectsLocalhostByDefault()
    {
        var result = WebhookUrlValidator.ValidateUrl("https://localhost/hook");

        Assert.False(result.IsValid);
        Assert.Contains("localhost", result.ErrorMessage);
    }

    [Fact]
    public void ComputeHmacSha256_ReturnsKnownSignature()
    {
        var signature = WebhookService.ComputeHmacSha256("secret", "123.{\"event\":\"timer.completed\"}");

        Assert.Equal("d912d4ffdf9fe31f523f081429cfdf68d06fed5b618330b1e4f0d07d054532fa", signature);
    }
}
