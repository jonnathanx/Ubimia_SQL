CREATE TABLE clientes (
    id_cliente_sk       BIGINT IDENTITY(1,1),
    id_cliente          INT NOT NULL,
    ingresos_mensuales  DECIMAL(18,2) NULL,
    fecha_nacimiento    DATE NULL,
    flag_duplicado      BIT DEFAULT 0,
    creation_tme        DATETIME DEFAULT GETDATE(),
    creator_user        VARCHAR(50) DEFAULT SYSTEM_USER,
    CONSTRAINT pk_clientes PRIMARY KEY (id_cliente_sk)
);
