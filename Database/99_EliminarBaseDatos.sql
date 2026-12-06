/* ============================================================================
   NEXUS - Script 99 (OPCIONAL y DESTRUCTIVO): elimina por completo NexusDB.
   Úsalo solo si quieres empezar de cero. Después vuelve a ejecutar 01, 02 y 03.
   ============================================================================ */
USE master;
GO
IF DB_ID(N'NexusDB') IS NOT NULL
BEGIN
    ALTER DATABASE NexusDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE NexusDB;
    PRINT 'NexusDB eliminada.';
END
GO
