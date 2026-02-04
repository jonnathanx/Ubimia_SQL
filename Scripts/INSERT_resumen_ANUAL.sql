WITH cliente_canonico AS (
    SELECT 
    	   id_cliente,
           ingresos_mensuales,
           ROW_NUMBER() OVER (
               PARTITION BY id_cliente
               ORDER BY id_cliente_sk DESC
           ) AS rn
    FROM clientes
)

INSERT INTO resumen_anual (
    id_cliente,
    anio,
    ingresos_cliente,
    total_transacciones,
    monto_total_transacciones
)
SELECT
    c.id_cliente,
    YEAR(t.fecha_transaccion) AS anio,
    c.ingresos_mensuales,
    COUNT(*) AS total_transacciones,
    ISNULL(SUM(t.valor_transaccion), 0) AS monto_total_transacciones
FROM cliente_canonico c
JOIN transacciones t
    ON c.id_cliente = t.id_cliente
WHERE
    c.rn = 1
    AND t.es_valido_analitica = 1
GROUP BY
    c.id_cliente,
    YEAR(t.fecha_transaccion),
    c.ingresos_mensuales;
