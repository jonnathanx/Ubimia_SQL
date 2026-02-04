CREATE TABLE Transacciones (
    id_transaccion_sk   BIGINT IDENTITY(1,1),
    id_cliente          INT NOT NULL,
    fecha_transaccion   DATE NULL,  
    valor_transaccion   DECIMAL(18,2) NULL,
    cantidad_productos  INT NULL,

    flag_fecha_futura       BIT DEFAULT 0, --llenar en el insert compara con hoy
    flag_valor_negativo     AS (CASE WHEN valor_transaccion < 0 THEN 1 ELSE 0 END) PERSISTED,
    flag_cantidad_negativa  AS (CASE WHEN cantidad_productos < 0 THEN 1 ELSE 0 END) PERSISTED, 
    flag_outlier_venta      AS (CASE WHEN valor_transaccion > 100000000 THEN 1 ELSE 0 END) PERSISTED, -- valor muy alto respcto a otros

    es_valido_analitica AS (
        CASE 
            WHEN flag_fecha_futura = 1 THEN 0
            WHEN cantidad_productos < 0 THEN 0 
            WHEN valor_transaccion < 0 THEN 0
            ELSE 1 
        END
    ),

    motivo_revision AS (
        STUFF(
            CONCAT(
                CASE WHEN flag_fecha_futura = 1 THEN ', Fecha Futura' ELSE '' END,
                CASE WHEN valor_transaccion < 0 THEN ', Valor Negativo' ELSE '' END,
                CASE WHEN cantidad_productos < 0 THEN ', Cantidad Negativa' ELSE '' END,
                CASE WHEN valor_transaccion > 100000000 THEN ', Monto Alto' ELSE '' END
            ), 1, 2, ''
        )
    ),

    /************/
    creation_time        DATETIME DEFAULT GETDATE(),
    creator_user        VARCHAR(50) DEFAULT SYSTEM_USER,

    CONSTRAINT pk_transacciones PRIMARY KEY (id_transaccion_sk)
);

CREATE INDEX IX_Transacciones_Cliente ON Transacciones(id_cliente);
CREATE INDEX IX_Transacciones_Fecha ON Transacciones(fecha_transaccion);
