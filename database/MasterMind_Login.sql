
USE [master];
GO

-- 1. Crear el login si no existe
IF NOT EXISTS (
    SELECT 1
    FROM sys.server_principals
    WHERE name = N'MasterMind_Login'
)
BEGIN
    CREATE LOGIN [MasterMind_Login]
    WITH PASSWORD = N'REPLACE_FOR_PASS',
         CHECK_POLICY = OFF,
         DEFAULT_DATABASE = [MasterMind];
END
ELSE
BEGIN
    ALTER LOGIN [MasterMind_Login]
    WITH PASSWORD = N'REPLACE_FOR_PASS',
         CHECK_POLICY = OFF,
         DEFAULT_DATABASE = [MasterMind];
END;
GO

-- 2. Habilitar el login
ALTER LOGIN [MasterMind_Login] ENABLE;
GO

-- 3. Crear el usuario en MasterMind
USE [MasterMind];
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.database_principals
    WHERE name = N'MasterMind_Login'
)
BEGIN
    CREATE USER [MasterMind_Login]
    FOR LOGIN [MasterMind_Login];
END
ELSE
BEGIN
    ALTER USER [MasterMind_Login]
    WITH LOGIN = [MasterMind_Login];
END;
GO

-- 4. Asignar roles
ALTER ROLE [db_datareader]
ADD MEMBER [MasterMind_Login];

ALTER ROLE [db_datawriter]
ADD MEMBER [MasterMind_Login];
GO
