INSERT INTO Transacciones (id_cliente, fecha_transaccion, valor_transaccion, cantidad_productos, flag_fecha_futura)
VALUES (@IdCliente, @FechaTransaccion, @ValorTransaccion, @CantidadProductos, @FlagFechaFutura);
