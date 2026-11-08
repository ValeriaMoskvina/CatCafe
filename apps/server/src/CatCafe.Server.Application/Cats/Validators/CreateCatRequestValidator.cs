using CatCafe.Server.Application.Cats.DTOs;
using FluentValidation;

namespace CatCafe.Server.Application.Cats.Validators;

public sealed class CreateCatRequestValidator : AbstractValidator<CreateCatRequest>
{
    public CreateCatRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(64);

        RuleFor(x => x.Gender)
            .IsInEnum();

        RuleFor(x => x.Breed)
            .IsInEnum();

        RuleFor(x => x.CoatColor)
            .IsInEnum();

        RuleFor(x => x.Character)
            .IsInEnum();
    }
}
