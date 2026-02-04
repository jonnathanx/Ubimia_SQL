using FluentValidation;
using UbimiaCargaDatos.Models;

namespace UbimiaCargaDatos.Validators;

public class TransaccionValidator : AbstractValidator<Transaccion>
{
    public TransaccionValidator()
    {
        RuleFor(x => x.IdCliente)
            .GreaterThan(0)
            .WithMessage("El id_cliente debe ser mayor a 0");
    }
}
