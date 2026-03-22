-- Script para agregar la columna FechaBloqueo a la tabla Usuarios
USE [DBPRUEBATECNICA]
GO

ALTER TABLE dbo.Usuarios
ADD FechaBloqueo DATETIME NULL;
GO

-- Verificar que se agregó correctamente
SELECT TOP 1 * FROM dbo.Usuarios;
GO
