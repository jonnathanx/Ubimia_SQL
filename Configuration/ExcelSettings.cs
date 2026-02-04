namespace UbimiaCargaDatos.Configuration;

public class ExcelSettings
{
    // ruta del Excel
    public string FilePath { get; set; } = string.Empty;

    //Hoja de clientes 
    public string HojaClientes { get; set; } = string.Empty;

    // Hoja de transacciones
    public string HojaTransacciones { get; set; } = string.Empty;
}
