using Microsoft.Extensions.Logging;
using OfficeOpenXml;
using UbimiaCargaDatos.Configuration;
using UbimiaCargaDatos.Models;

namespace UbimiaCargaDatos.Services;

/// <summary>
/// Servicio para leer datos desde archivos Excel
/// </summary>
public class ExcelReaderService
{
    private readonly ExcelSettings _excelSettings;
    private readonly ILogger<ExcelReaderService> _logger;
    private readonly string _excelPath;

    public ExcelReaderService(ExcelSettings excelSettings, ILogger<ExcelReaderService> logger)
    {
        _excelSettings = excelSettings;
        _logger = logger;
        _excelPath = Path.Combine(AppContext.BaseDirectory, _excelSettings.FilePath);
        
        ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

        // fail-fast
        if (!File.Exists(_excelPath))
        {
            throw new FileNotFoundException($"No se encontró el archivo Excel en: {_excelPath}");
        }
    }

    /// <summary>
    /// Lee los datos de clientes desde la hoja
    /// </summary>
    public async Task<List<Cliente>> LeerClientesAsync()
    {
        try
        {
            var clientes = new List<Cliente>();

            using var package = new ExcelPackage(new FileInfo(_excelPath));
            var worksheet = package.Workbook.Worksheets[_excelSettings.HojaClientes];

            if (worksheet == null)
            {
                throw new InvalidOperationException($"No se encontró la hoja '{_excelSettings.HojaClientes}' en el archivo Excel");
            }

            int rowCount = worksheet.Dimension?.Rows ?? 0;

            await Task.Run(() =>
            {
                for (int row = 2; row <= rowCount; row++)
                {
                    var cliente = new Cliente
                    {
                        IdCliente = ParseInt(worksheet.Cells[row, 1].Value),
                        IngresosMensuales = ParseDecimal(worksheet.Cells[row, 2].Value),
                        FechaNacimiento = ParseDateTime(worksheet.Cells[row, 3].Value),
                        FlagDuplicado = false
                    };

                    clientes.Add(cliente);
                }
            });

            _logger.LogInformation("{Count} clientes leídos de la hoja '{SheetName}'", clientes.Count, _excelSettings.HojaClientes);
            return clientes;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al leer clientes del archivo Excel");
            throw;
        }
    }

    /// <summary>
    /// Lee los datos de transacciones desde la hoja
    /// </summary>
    public async Task<List<Transaccion>> LeerTransaccionesAsync()
    {
        try
        {
            var transacciones = new List<Transaccion>();

            using var package = new ExcelPackage(new FileInfo(_excelPath));
            var worksheet = package.Workbook.Worksheets[_excelSettings.HojaTransacciones];

            if (worksheet == null)
            {
                throw new InvalidOperationException($"No se encontró la hoja '{_excelSettings.HojaTransacciones}' en el archivo Excel");
            }

            int rowCount = worksheet.Dimension?.Rows ?? 0;

            await Task.Run(() =>
            {
                for (int row = 2; row <= rowCount; row++)
                {
                    var fechaTransaccion = ParseDateTime(worksheet.Cells[row, 3].Value);

                    var transaccion = new Transaccion
                    {
                        IdCliente = ParseInt(worksheet.Cells[row, 1].Value),
                        ValorTransaccion = ParseDecimal(worksheet.Cells[row, 2].Value),
                        FechaTransaccion = fechaTransaccion,
                        CantidadProductos = ParseIntNullable(worksheet.Cells[row, 4].Value),
                        FlagFechaFutura = fechaTransaccion.HasValue && fechaTransaccion.Value > DateTime.Today
                    };

                    transacciones.Add(transaccion);
                }
            });

            _logger.LogInformation("{Count} transacciones leídas de la hoja '{SheetName}'", transacciones.Count, _excelSettings.HojaTransacciones);
            return transacciones;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al leer transacciones del archivo Excel");
            throw;
        }
    }

    private static int ParseInt(object? value)
    {
        if (value == null) return 0;
        if (int.TryParse(value.ToString(), out int result))
            return result;
        if (double.TryParse(value.ToString(), out double dResult))
            return (int)dResult;
        return 0;
    }

    private static int? ParseIntNullable(object? value)
    {
        if (value == null) return null;
        if (int.TryParse(value.ToString(), out int result))
            return result;
        if (double.TryParse(value.ToString(), out double dResult))
            return (int)dResult;
        return null;
    }


    private static decimal? ParseDecimal(object? value)
    {
        if (value == null) return null;
        if (decimal.TryParse(value.ToString(), out decimal result))
            return result;
        return null;
    }

 
    private DateTime? ParseDateTime(object? value)
    {
        if (value == null) return null;
        if (value is DateTime dt)
            return dt;
        if (DateTime.TryParse(value.ToString(), out DateTime result))
            return result;
        if (double.TryParse(value.ToString(), out double oaDate))
        {
            try
            {
                if (oaDate >= -657435.0 && oaDate <= 2958465.0)
                    return DateTime.FromOADate(oaDate);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Fecha inválida en Excel. Valor: {Value}. Se usará NULL", value);
            }
        }
        return null;
    }
}
