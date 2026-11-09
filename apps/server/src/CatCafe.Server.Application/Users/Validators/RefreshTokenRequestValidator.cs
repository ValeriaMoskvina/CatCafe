using CatCafe.Server.Application.Users.DTOs;
using FluentValidation;

namespace CatCafe.Server.Application.Users.Validators;

public sealed class RefreshTokenRequestValidator : AbstractValidator<RefreshTokenRequest>
{
    public RefreshTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty();
    }
}
