using FluentValidation;
using GameRules.Api.DTOs.Auth;
using GameRules.Api.DTOs.Games;
using GameRules.Api.Models;

namespace GameRules.Api.Validators;

public class GameWriteDtoValidator : AbstractValidator<GameWriteDto>
{
    public GameWriteDtoValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(1000);
        RuleFor(x => x.QuickSetup).MaximumLength(4000);
        RuleFor(x => x.PlayerRules).MaximumLength(4000);
        RuleFor(x => x.MinPlayers).GreaterThan(0).When(x => x.MinPlayers.HasValue);
        RuleFor(x => x.MaxPlayers).GreaterThanOrEqualTo(x => x.MinPlayers ?? 1)
            .When(x => x.MaxPlayers.HasValue);
        RuleForEach(x => x.Sections).SetValidator(new SectionWriteDtoValidator());
    }
}

public class SectionWriteDtoValidator : AbstractValidator<SectionWriteDto>
{
    public SectionWriteDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Type)
            .Must(t => t is null || SectionTypes.All.Contains(t))
            .WithMessage("Ongeldig sectietype.");
        RuleForEach(x => x.Items).SetValidator(new ItemWriteDtoValidator());
    }
}

public class ItemWriteDtoValidator : AbstractValidator<ItemWriteDto>
{
    public ItemWriteDtoValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
    }
}

public class RegisterDtoValidator : AbstractValidator<RegisterDto>
{
    public RegisterDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty().MinimumLength(8);
        RuleFor(x => x.DisplayName).NotEmpty().MaximumLength(100);
    }
}

public class LoginDtoValidator : AbstractValidator<LoginDto>
{
    public LoginDtoValidator()
    {
        RuleFor(x => x.Email).NotEmpty().EmailAddress();
        RuleFor(x => x.Password).NotEmpty();
    }
}
