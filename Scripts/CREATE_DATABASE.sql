IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = 'Ubimia')
BEGIN
    CREATE DATABASE Ubimia;
    PRINT 'Base de datos Ubimia creada exitosamente.';
END
ELSE
BEGIN
    PRINT 'La base de datos Ubimia ya existe.';
END
