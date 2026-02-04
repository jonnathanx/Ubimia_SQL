using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using UbimiaCargaDatos.Configuration;
using UbimiaCargaDatos.Constants;

namespace UbimiaCargaDatos.Services;

public class DatabaseService
{
    private readonly DatabaseSettings _databaseSettings;
    private readonly AppSettings _appSettings;
    private readonly ILogger<DatabaseService> _logger;

    public DatabaseService(
        DatabaseSettings databaseSettings,
        AppSettings appSettings,
        ILogger<DatabaseService> logger)
    {
        _databaseSettings = databaseSettings;
        _appSettings = appSettings;
        _logger = logger;
    }

    // cRea la base de datos si no existe
    public async Task CrearBaseDeDatosAsync()
    {
        try
        {
            var scriptPath = Path.Combine(AppContext.BaseDirectory, _appSettings.ScriptsPath, ScriptNames.CreateDatabase);
            
            if (!File.Exists(scriptPath))
            {
                throw new FileNotFoundException($"No se encontró el script de creación de base de datos en: {scriptPath}");
            }

            var script = await File.ReadAllTextAsync(scriptPath);

            var builder = new SqlConnectionStringBuilder(_databaseSettings.Ubimia);
            var dbName = builder.InitialCatalog;


            if (!string.IsNullOrEmpty(dbName))
            {
                script = script.Replace("Ubimia", dbName);
                _logger.LogInformation("Configurando creación de base de datos: '{DbName}'", dbName);
            }

            await using var connection = new SqlConnection(_databaseSettings.Master);
            await connection.OpenAsync();

            await using var command = new SqlCommand(script, connection);
            await command.ExecuteNonQueryAsync();

            _logger.LogInformation("Base de datos creada exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear la base de datos");
            throw;
        }
    }

    /// <summary>
    /// Crea las tablas necesarias en la base de datos Ubimia
    /// </summary>
    public async Task CrearTablasAsync()
    {
        try
        {
            await using var connection = new SqlConnection(_databaseSettings.Ubimia);
            await connection.OpenAsync();

            await EjecutarScriptSiTablaNoExisteAsync(connection, DbConstants.TableClientes, ScriptNames.CreateTableClientes);
            await EjecutarScriptSiTablaNoExisteAsync(connection, DbConstants.TableTransacciones, ScriptNames.CreateTableTransacciones);
            await EjecutarScriptSiTablaNoExisteAsync(connection, DbConstants.TableResumenAnual, ScriptNames.CreateTableResumenAnual);

            _logger.LogInformation("Tablas verificadas/creadas exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear las tablas");
            throw;
        }
    }

    /// <summary>
    /// Ejecuta un script SQL solo si la tabla especificada no existe
    /// </summary>
    private async Task EjecutarScriptSiTablaNoExisteAsync(SqlConnection connection, string tableName, string scriptFileName)
    {
        try
        {
            var checkTableSql = $"SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = '{tableName}'";
            await using var checkCommand = new SqlCommand(checkTableSql, connection);
            var exists = (int)(await checkCommand.ExecuteScalarAsync() ?? 0) > 0;

            if (!exists)
            {
                var scriptPath = Path.Combine(AppContext.BaseDirectory, _appSettings.ScriptsPath, scriptFileName);
                
                if (!File.Exists(scriptPath))
                {
                    throw new FileNotFoundException($"No se encontró el script '{scriptFileName}' en: {scriptPath}");
                }

                var script = await File.ReadAllTextAsync(scriptPath);

                var batches = script.Split(new[] { "GO" }, StringSplitOptions.RemoveEmptyEntries);
                foreach (var batch in batches)
                {
                    if (!string.IsNullOrWhiteSpace(batch))
                    {
                        await using var command = new SqlCommand(batch, connection);
                        await command.ExecuteNonQueryAsync();
                    }
                }

                _logger.LogInformation(" Tabla '{TableName}' creada", tableName);
            }
            else
            {
                _logger.LogInformation(" Tabla '{TableName}' ya existe", tableName);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al verificar/crear la tabla '{TableName}'", tableName);
            throw;
        }
    }

    /// <summary>
    /// Limpia (borra todos los datos) de las tablas principales
    /// </summary>
    public async Task LimpiarTablasAsync()
    {
        try
        {
            await using var connection = new SqlConnection(_databaseSettings.Ubimia);
            await connection.OpenAsync();

            var tables = new[] { DbConstants.TableResumenAnual, DbConstants.TableTransacciones, DbConstants.TableClientes };
            foreach (var table in tables)
            {
                await using var command = new SqlCommand($"DELETE FROM {table}", connection);
                await command.ExecuteNonQueryAsync();
            }

            _logger.LogInformation("Tablas limpiadas exitosamente");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al limpiar las tablas");
            throw;
        }
    }

    /// <summary>
    /// Ejecuta el script para generar el resumen anual
    /// </summary>
    public async Task EjecutarResumenAnualAsync()
    {
        try
        {
            var scriptPath = Path.Combine(AppContext.BaseDirectory, _appSettings.ScriptsPath, ScriptNames.InsertResumenAnual);
            
            if (!File.Exists(scriptPath))
            {
                throw new FileNotFoundException($"No se encontró el script '{ScriptNames.InsertResumenAnual}' en: {scriptPath}");
            }

            var script = await File.ReadAllTextAsync(scriptPath);

            await using var connection = new SqlConnection(_databaseSettings.Ubimia);
            await connection.OpenAsync();

            await using var command = new SqlCommand(script, connection);
            var rowsAffected = await command.ExecuteNonQueryAsync();

            _logger.LogInformation("Resumen anual generado: {RowsAffected} registros insertados", rowsAffected);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al ejecutar el resumen anual");
            throw;
        }
    }
}
