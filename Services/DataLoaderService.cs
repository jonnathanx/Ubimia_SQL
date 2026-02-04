using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using UbimiaCargaDatos.Configuration;
using UbimiaCargaDatos.Constants;
using UbimiaCargaDatos.Models;

namespace UbimiaCargaDatos.Services;

/// <summary>
/// Servicio para cargar datos en la base de datos
/// </summary>
public class DataLoaderService
{
    private readonly DatabaseSettings _databaseSettings;
    private readonly AppSettings _appSettings;
    private readonly ILogger<DataLoaderService> _logger;
    private readonly string _insertClientesSql;
    private readonly string _insertTransaccionesSql;

    public DataLoaderService(
        DatabaseSettings databaseSettings,
        AppSettings appSettings,
        ILogger<DataLoaderService> logger)
    {
        _databaseSettings = databaseSettings;
        _appSettings = appSettings;
        _logger = logger;

        _insertClientesSql = LeerScript(ScriptNames.InsertClientes);
        _insertTransaccionesSql = LeerScript(ScriptNames.InsertTransacciones);
    }

    public async Task<int> InsertarClientesAsync(List<Cliente> clientes)
    {
        try
        {
            MarcarDuplicados(clientes);

            var insertados = await InsertarEntidadesAsync(
                clientes,
                _insertClientesSql,
                "clientes");

            var duplicados = clientes.Count(c => c.FlagDuplicado);
            if (duplicados > 0)
            {
                _logger.LogWarning("{Duplicados} registros marcados como duplicados", duplicados);
            }

            return insertados;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al insertar clientes");
            throw;
        }
    }

    public async Task<int> InsertarTransaccionesAsync(List<Transaccion> transacciones)
    {
        try
        {
            var insertados = await InsertarEntidadesAsync(
                transacciones,
                _insertTransaccionesSql,
                "transacciones");

            var conFechaFutura = transacciones.Count(t => t.FlagFechaFutura);
            if (conFechaFutura > 0)
            {
                _logger.LogWarning("{FutureCount} registros con fecha futura", conFechaFutura);
            }

            return insertados;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al insertar transacciones");
            throw;
        }
    }

    private async Task<int> InsertarEntidadesAsync<T>(
        List<T> entidades,
        string sql,
        string nombreEntidad)
    {
        await using var connection = new SqlConnection(_databaseSettings.Ubimia);
        await connection.OpenAsync();

        int insertados = 0;
        foreach (var entidad in entidades)
        {
            await connection.ExecuteAsync(sql, entidad);
            insertados++;
        }

        _logger.LogInformation("{Count} {EntityName} insertados", insertados, nombreEntidad);
        return insertados;
    }

    /// <summary>
    /// Marca los clientes duplicados (mismos IdCliente) estableciendo FlagDuplicado = true
    /// </summary>
    private void MarcarDuplicados(List<Cliente> clientes)
    {
        var duplicadosIds = clientes
            .GroupBy(c => c.IdCliente)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToHashSet();

        foreach (var cliente in clientes)
        {
            if (duplicadosIds.Contains(cliente.IdCliente))
            {
                cliente.FlagDuplicado = true;
            }
        }
    }

    /// <summary>
    /// Lee un archivo de script SQL desde la carpeta de Scripts
    /// </summary>
    private string LeerScript(string fileName)
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, _appSettings.ScriptsPath, fileName);
            
            if (!File.Exists(path))
            {
                throw new FileNotFoundException($"No se encontró el script '{fileName}' en: {path}");
            }

            return File.ReadAllText(path);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al leer el script '{FileName}'", fileName);
            throw;
        }
    }
}
