using FluentValidation;
using SpartanGym.Domain.Entities;

namespace SpartanGym.Application.Features.Users.Commands.UpdateMyProfile;

public class UpdateMyProfileCommandValidator : AbstractValidator<UpdateMyProfileCommand>
{
    public UpdateMyProfileCommandValidator()
    {
        // [0-9] y no \d: \d acepta dígitos Unicode
        RuleFor(x => x.Dni)
            .Cascade(CascadeMode.Stop)
            .Matches(@"^[0-9]{7,8}\z").WithMessage("El DNI debe tener 7 u 8 dígitos.")
            .When(x => x.Dni is not null);

        RuleFor(x => x.Phone)
            .Cascade(CascadeMode.Stop)
            .Matches(@"^[0-9 +\-()]+\z").WithMessage("El teléfono solo puede tener números, espacios, +, - y paréntesis.")
            .Must(phone => phone!.Count(char.IsAsciiDigit) is >= 6 and <= 15)
                .WithMessage("El teléfono debe tener entre 6 y 15 dígitos.")
            .MaximumLength(UserEntity.PhoneMaxLength).WithMessage("El teléfono no puede superar los 30 caracteres.")
            .When(x => x.Phone is not null);
    }
}
