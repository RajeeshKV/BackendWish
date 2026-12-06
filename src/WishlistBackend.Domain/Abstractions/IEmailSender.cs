namespace WishlistBackend.Domain.Abstractions;

/// <summary>Delivers transactional email (Brevo).</summary>
public interface IEmailSender
{
    Task SendOtpAsync(string toEmail, string code, CancellationToken ct = default);
}