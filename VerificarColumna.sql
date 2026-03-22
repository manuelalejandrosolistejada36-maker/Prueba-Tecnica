-- Verificar si la columna FechaBloqueo existe en la base de datos PruebaTecnica
USE [PruebaTecnica]
GO

SELECT COLUMN_NAME, DATA_TYPE, IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'Usuarios';
GO

-- Si la columna no existe, crearla:
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.COLUMNS 
               WHERE TABLE_NAME = 'Usuarios' AND COLUMN_NAME = 'FechaBloqueo')
BEGIN
    ALTER TABLE dbo.Usuarios ADD FechaBloqueo DATETIME NULL;
    PRINT 'Columna FechaBloqueo agregada correctamente';
END
ELSE
BEGIN
    PRINT 'La columna FechaBloqueo ya existe';
END
GO

-- Ver los datos actuales
SELECT * FROM dbo.Usuarios;
GO
