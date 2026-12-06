namespace WishlistBackend.Infrastructure.Email;

/// <summary>Validated Brevo (Transactional Email) configuration.</summary>
public sealed class BrevoOptions
{
    public const string SectionName = "Brevo";

    public required string ApiKey { get; set; }
    public required string SenderEmail { get; set; }
    public required string SenderName { get; set; }
}