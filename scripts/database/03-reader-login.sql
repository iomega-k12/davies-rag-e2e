-- The login that the application uses. It can read three tables, and nothing else. Safe to run again.
-- sqlcmd takes $(SQL_READER_PASSWORD) from the container's environment, so the password is in no file or command.

USE master;
GO
IF SUSER_ID(N'rag_reader') IS NULL
    CREATE LOGIN rag_reader WITH PASSWORD = N'$(SQL_READER_PASSWORD)', DEFAULT_DATABASE = InsuranceDb;
ELSE
    ALTER LOGIN rag_reader WITH PASSWORD = N'$(SQL_READER_PASSWORD)';
GO
USE InsuranceDb;
GO
IF USER_ID(N'rag_reader') IS NULL
    CREATE USER rag_reader FOR LOGIN rag_reader;
GO
-- Only the listed columns. The date of birth is missing on purpose: together with a name and an address,
-- it is enough to pass as someone else on the phone.
-- A side effect: COUNT(*) needs all columns, so it fails on this table. COUNT(CustomerNumber) works.
GRANT SELECT ON dbo.Customers (CustomerNumber, FullName, City, Email, Phone) TO rag_reader;
GRANT SELECT ON dbo.Policies TO rag_reader;
GRANT SELECT ON dbo.Claims TO rag_reader;
GO
