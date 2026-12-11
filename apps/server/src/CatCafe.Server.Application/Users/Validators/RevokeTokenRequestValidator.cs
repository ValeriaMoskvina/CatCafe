using CatCafe.Server.Application.Users.DTOs;
using FluentValidation;

namespace CatCafe.Server.Application.Users.Validators;

public sealed class RevokeTokenRequestValidator : AbstractValidator<RevokeTokenRequest>
{
    public RevokeTokenRequestValidator()
    {
        RuleFor(x => x.RefreshToken)
            .NotEmpty();
    }
}
