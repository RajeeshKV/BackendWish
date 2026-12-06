using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WishlistBackend.Domain.Abstractions;

namespace WishlistBackend.Infrastructure.Email;

/// <summary>Sends OTP emails through the Brevo transactional email HTTP API.</summary>
public sealed class BrevoEmailSender : IEmailSender
{
    private const string Endpoint = "https://api.brevo.com/v3/smtp/email";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly BrevoOptions _options;

    public BrevoEmailSender(IHttpClientFactory httpClientFactory, IOptions<BrevoOptions> options)
    {
        _httpClientFactory = httpClientFactory;
        _options = options.Value;
    }

    public async Task SendOtpAsync(string toEmail, string code, CancellationToken ct = default)
    {
        var payload = new
        {
            sender = new { email = _options.SenderEmail, name = _options.SenderName },
            to = new[] { new { email = toEmail } },
            subject = "Your Wishlist Admin password reset code",
            htmlContent =
                $"<p>Your password reset code is <strong>{code}</strong>. "
                + "It expires in 10 minutes and can be used once.</p>",
        };

        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        request.Headers.Add("api-key", _options.ApiKey);
        request.Content = new StringContent(JsonSerializer.Serialize(payload, Json), Encoding.UTF8, "application/json");

        using var client = _httpClientFactory.CreateClient("brevo");
        using var response = await client.SendAsync(request, ct);
        if (response.StatusCode is not HttpStatusCode.OK and not HttpStatusCode.Created)
        {
            var body = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Brevo send failed ({(int)response.StatusCode}): {body}");
        }
    }
}