namespace UbimiaCargaDatos.Models;

public class Transaccion
{
    public int IdCliente { get; set; }
    public DateTime? FechaTransaccion { get; set; }
    public decimal? ValorTransaccion { get; set; }
    public int? CantidadProductos { get; set; }
    public bool FlagFechaFutura { get; set; }
}
