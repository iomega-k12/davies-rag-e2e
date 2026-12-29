-- Deletes the customer database, so that the other scripts create it again with new dates.

USE master;
GO
IF DB_ID(N'InsuranceDb') IS NOT NULL
BEGIN
    ALTER DATABASE InsuranceDb SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE InsuranceDb;
END;
GO
