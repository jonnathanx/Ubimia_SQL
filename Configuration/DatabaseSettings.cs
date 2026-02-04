namespace UbimiaCargaDatos.Configuration;

/// <summary>
/// Configuración de cadenas de conexión a bases de datos
/// </summary>
public class DatabaseSettings
{
    public string Master { get; set; } = string.Empty;

    public string Ubimia { get; set; } = string.Empty;
}
