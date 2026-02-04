CREATE TABLE resumen_anual (
    id_cliente                INT NOT NULL,
    anio                      INT NOT NULL,
    ingresos_cliente          DECIMAL(18,2) NULL,
    total_transacciones       INT NOT NULL,
    monto_total_transacciones DECIMAL(18,2) NOT NULL,
    CONSTRAINT pk_resumen_anual 
        PRIMARY KEY (id_cliente, anio)
);