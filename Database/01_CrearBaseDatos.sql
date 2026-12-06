/* ============================================================================
   NEXUS - Script 01: crear la base de datos
   Ejecutar PRIMERO (conectado a la base "master" o a cualquier base del servidor).
   Es seguro ejecutarlo varias veces: no borra nada si la base ya existe.
   ============================================================================ */
IF DB_ID(N'NexusDB') IS NULL
BEGIN
    CREATE DATABASE NexusDB;
    PRINT 'Base de datos NexusDB creada.';
END
ELSE
    PRINT 'La base de datos NexusDB ya existe.';
GO
