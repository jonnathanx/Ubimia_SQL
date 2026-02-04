namespace UbimiaCargaDatos.Models;

public class Cliente
{
    public int IdCliente { get; set; }
    public decimal? IngresosMensuales { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public bool FlagDuplicado { get; set; }
}
