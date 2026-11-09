using CatCafe.Server.Application.Cats.DTOs;
using FluentValidation;

namespace CatCafe.Server.Application.Cats.Validators;

public sealed class UpdateCatMovementRequestValidator : AbstractValidator<UpdateCatMovementRequest>
{
    public UpdateCatMovementRequestValidator()
    {
        RuleFor(x => x.MovementVersion)
            .GreaterThan(0);

        RuleFor(x => x.Action)
            .IsInEnum();

        RuleFor(x => x.Speed)
            .GreaterThanOrEqualTo(0);
    }
}
