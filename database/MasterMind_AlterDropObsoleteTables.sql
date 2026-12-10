USE [MasterMind]
GO

-- Elimina tablas obsoletas. Ejecutar solo después de respaldar la base.
-- Las configuraciones de tiempo e intentos ya no existen: la dificultad de la
-- sala define ambos valores. GameInvitation fue reemplazada por el envío de
-- invitaciones por correo y nunca se escribía desde la aplicación.

IF OBJECT_ID('dbo.TimeTrialConfig', 'U') IS NOT NULL
BEGIN
    DROP TABLE [dbo].[TimeTrialConfig]
END
GO

IF OBJECT_ID('dbo.TriesConfig', 'U') IS NOT NULL
BEGIN
    DROP TABLE [dbo].[TriesConfig]
END
GO

IF OBJECT_ID('dbo.GameInvitation', 'U') IS NOT NULL
BEGIN
    DROP TABLE [dbo].[GameInvitation]
END
GO
