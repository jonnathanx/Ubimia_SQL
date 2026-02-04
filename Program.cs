using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using UbimiaCargaDatos.Configuration;
using UbimiaCargaDatos.Services;
using UbimiaCargaDatos.Validators;

namespace UbimiaCargaDatos;

class Program
{
    static async Task Main(string[] args)
    {
        // Configuración de Serilog ANTES de cualquier operación
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Console(
                outputTemplate: "{Timestamp:HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .WriteTo.File(
                path: "logs/ubimia-carga-.log",
                rollingInterval: RollingInterval.Day,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        try
        {
            Log.Information("          UBIMIA - Carga de Datos desde Excel                 ");
            Log.Information("");

            // Configuración
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
                .Build();

            // Configuración de servicios con DI
            var services = new ServiceCollection();

            // Registrar configuraciones tipadas
            var databaseSettings = configuration.GetSection("ConnectionStrings").Get<DatabaseSettings>()
                ?? throw new InvalidOperationException("No se encontró la configuración de ConnectionStrings");
            var excelSettings = configuration.GetSection("ExcelSettings").Get<ExcelSettings>()
                ?? throw new InvalidOperationException("No se encontró la configuración de ExcelSettings");
            var appSettings = new AppSettings
            {
                ScriptsPath = configuration["ScriptsPath"]
                    ?? throw new InvalidOperationException("No se encontró la configuración de ScriptsPath")
            };

            services.AddSingleton(databaseSettings);
            services.AddSingleton(excelSettings);
            services.AddSingleton(appSettings);

            // Registrar Serilog como proveedor de logging
            services.AddLogging(builder =>
            {
                builder.ClearProviders();
                builder.AddSerilog(dispose: true);
            });

            // Registrar servicios
            services.AddTransient<DatabaseService>();
            services.AddTransient<ExcelReaderService>();
            services.AddTransient<DataLoaderService>();

            // Construir el contenedor de DI
            var serviceProvider = services.BuildServiceProvider();

            // Validación fail-fast: verificar que el archivo Excel existe
            var excelPath = Path.Combine(AppContext.BaseDirectory, excelSettings.FilePath);
            if (!File.Exists(excelPath))
            {
                throw new FileNotFoundException($"No se encontró el archivo Excel en: {excelPath}");
            }

            // ═════════════════════════════════════════════════════════════
            // PASO 1: Configuración de Base de Datos
            // ═════════════════════════════════════════════════════════════
            Log.Information("PASO 1: Configuración de Base de Datos");

            var dbService = serviceProvider.GetRequiredService<DatabaseService>();
            await dbService.CrearBaseDeDatosAsync();
            await dbService.CrearTablasAsync();
            await dbService.LimpiarTablasAsync();

            // ═════════════════════════════════════════════════════════════
            // PASO 2: Lectura de Excel
            // ═════════════════════════════════════════════════════════════
            Log.Information("");
            Log.Information("PASO 2: Lectura de Excel");

            var excelReader = serviceProvider.GetRequiredService<ExcelReaderService>();
            Log.Information("Leyendo hoja: {HojaClientes}", excelSettings.HojaClientes);
            var clientes = await excelReader.LeerClientesAsync();

            Log.Information("Leyendo hoja: {HojaTransacciones}", excelSettings.HojaTransacciones);
            var transacciones = await excelReader.LeerTransaccionesAsync();

            // ═════════════════════════════════════════════════════════════
            // PASO 3: Validación de Transacciones
            // ═════════════════════════════════════════════════════════════
            Log.Information("");
            Log.Information("PASO 3: Validación de Transacciones");

            var transaccionValidator = new TransaccionValidator();
            var transaccionesValidas = new List<UbimiaCargaDatos.Models.Transaccion>();
            var erroresValidacion = 0;

            foreach (var transaccion in transacciones)
            {
                var result = transaccionValidator.Validate(transaccion);
                if (result.IsValid)
                {
                    transaccionesValidas.Add(transaccion);
                }
                else
                {
                    erroresValidacion++;
                    if (erroresValidacion <= 5)
                    {
                        Log.Warning(" Transacción inválida (id_cliente={IdCliente}): {Errors}",
                            transaccion.IdCliente,
                            string.Join(", ", result.Errors.Select(e => e.ErrorMessage)));
                    }
                }
            }

            Log.Information(" Transacciones válidas: {Count}", transaccionesValidas.Count);
            if (erroresValidacion > 0)
            {
                Log.Warning("Transacciones con errores de validación: {ErrorCount}", erroresValidacion);
            }

            // ═════════════════════════════════════════════════════════════
            // PASO 4: Carga de Datos en SQL Server
            // ═════════════════════════════════════════════════════════════
            Log.Information("");
            Log.Information("PASO 4: Carga de Datos en SQL Server");

            var dataLoader = serviceProvider.GetRequiredService<DataLoaderService>();
            await dataLoader.InsertarClientesAsync(clientes);
            await dataLoader.InsertarTransaccionesAsync(transaccionesValidas);

            // ═════════════════════════════════════════════════════════════
            // PASO 5: Generación de Resumen Anual
            // ═════════════════════════════════════════════════════════════
            Log.Information("");
            Log.Information("PASO 5: Generación de Resumen Anual");

            await dbService.EjecutarResumenAnualAsync();

            // ═════════════════════════════════════════════════════════════
            // PROCESO COMPLETADO
            // ═════════════════════════════════════════════════════════════
            Log.Information("");
            Log.Information("              PROCESO COMPLETADO EXITOSAMENTE                 ");
        }
        catch (FileNotFoundException ex)
        {
            Log.Error("");
            Log.Error("                   ERROR DE CONFIGURACIÓN                     ");
            Log.Error("Archivo no encontrado: {Message}", ex.Message);
            Log.Error("Por favor, verifique la configuración y que todos los archivos necesarios existan.");
        }
        catch (InvalidOperationException ex)
        {
            Log.Error("");
            Log.Error("                   ERROR DE CONFIGURACIÓN                     ");
            Log.Error("Configuración inválida: {Message}", ex.Message);
            Log.Error("Por favor, verifique el archivo appsettings.json.");
        }
        catch (Microsoft.Data.SqlClient.SqlException ex)
        {
            Log.Error("");
            Log.Error("                   ERROR DE BASE DE DATOS                     ");
            Log.Error("Error SQL: {Message}", ex.Message);
            Log.Error("Detalle técnico: {Detail}", ex.ToString());
        }
        catch (Exception ex)
        {
            Log.Error("");
            Log.Error("                         ERROR GENERAL                        ");
            Log.Error(ex, "Mensaje: {Message}", ex.Message);
        }
        finally
        {
            Log.Information("");
            Log.Information("Presione cualquier tecla para salir...");
            Console.ReadKey();
            
            // Cerrar y liberar recursos de Serilog
            await Log.CloseAndFlushAsync();
        }
    }
}
