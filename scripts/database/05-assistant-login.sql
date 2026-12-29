-- The login of the API for the chat database. It can't read the customer database. Safe to run again.
-- sqlcmd takes $(SQL_APP_PASSWORD) from its environment, so the password is in no file or command.

USE master;
GO
IF SUSER_ID(N'rag_app') IS NULL
    CREATE LOGIN rag_app WITH PASSWORD = N'$(SQL_APP_PASSWORD)', DEFAULT_DATABASE = AssistantDb;
ELSE
    ALTER LOGIN rag_app WITH PASSWORD = N'$(SQL_APP_PASSWORD)';
GO
USE AssistantDb;
GO
IF USER_ID(N'rag_app') IS NULL
    CREATE USER rag_app FOR LOGIN rag_app;
GO
-- Only what the API needs. It can't change a user's role, and can't delete anything.
GRANT SELECT ON dbo.Users TO rag_app;
GRANT SELECT, INSERT, UPDATE ON dbo.Preferences TO rag_app;
GRANT SELECT, INSERT, UPDATE ON dbo.Chats TO rag_app;
GRANT SELECT, INSERT ON dbo.Messages TO rag_app;
GO
