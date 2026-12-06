using FluentValidation;

namespace WishlistBackend.Application.Products;

public sealed class ProductInputValidator : AbstractValidator<ProductInput>
{
    public ProductInputValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ImageUrl).NotEmpty().MaximumLength(2048);
        RuleFor(x => x.Url).NotEmpty().MaximumLength(2048);
        RuleFor(x => x.Code)
            .NotEmpty().MaximumLength(32)
            .Must(BeAlphanumeric).WithMessage("Code must be alphanumeric.");
    }

    private static bool BeAlphanumeric(string value) =>
        value.All(c => char.IsLetterOrDigit(c));
}