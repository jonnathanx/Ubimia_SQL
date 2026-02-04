using FluentValidation;
using UbimiaCargaDatos.Models;

namespace UbimiaCargaDatos.Validators;

public class ClienteValidator : AbstractValidator<Cliente>
{
    public ClienteValidator()
    {
    }
}
