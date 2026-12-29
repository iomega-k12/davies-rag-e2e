-- The chat database of the API: users, preferences, chats and messages. Safe to run again: nothing that exists is changed.

USE master;
GO
IF DB_ID(N'AssistantDb') IS NULL
    CREATE DATABASE AssistantDb;
GO
USE AssistantDb;
GO
IF OBJECT_ID(N'dbo.Users') IS NULL
CREATE TABLE dbo.Users
(
    UserId      nvarchar(50)  NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    DisplayName nvarchar(100) NOT NULL,
    -- These two decide what the user may see. No screen and no endpoint can change them.
    Role        varchar(20)   NOT NULL CONSTRAINT CK_Users_Role CHECK (Role IN ('business_user', 'executive')),
    Region      varchar(10)   NOT NULL CONSTRAINT CK_Users_Region CHECK (Region IN ('US', 'EU', 'All'))
);
GO
IF OBJECT_ID(N'dbo.Preferences') IS NULL
CREATE TABLE dbo.Preferences
(
    UserId          nvarchar(50)  NOT NULL CONSTRAINT PK_Preferences PRIMARY KEY CONSTRAINT FK_Preferences_Users REFERENCES dbo.Users,
    DisplayName     nvarchar(50)  NULL,
    HomeCity        nvarchar(50)  NULL,
    TemperatureUnit char(1)       NULL CONSTRAINT CK_Preferences_Unit CHECK (TemperatureUnit IN ('C', 'F')),
    ResponseStyle   varchar(10)   NULL CONSTRAINT CK_Preferences_Style CHECK (ResponseStyle IN ('brief', 'detailed')),
    Languages       nvarchar(100) NULL,
    Food            nvarchar(100) NULL,
    Travel          nvarchar(100) NULL,
    Stay            nvarchar(100) NULL
);
GO
IF OBJECT_ID(N'dbo.Chats') IS NULL
CREATE TABLE dbo.Chats
(
    -- The caller creates the ID.
    ChatId      uniqueidentifier NOT NULL CONSTRAINT PK_Chats PRIMARY KEY,
    UserId      nvarchar(50)     NOT NULL CONSTRAINT FK_Chats_Users REFERENCES dbo.Users,
    Title       nvarchar(60)     NOT NULL,
    CreatedAt   datetime2(3)     NOT NULL,
    UpdatedAt   datetime2(3)     NOT NULL,
    -- What the model remembers of the chat.
    SessionJson nvarchar(max)    NULL CONSTRAINT CK_Chats_Session CHECK (ISJSON(SessionJson) = 1),
    INDEX IX_Chats_User (UserId, UpdatedAt DESC)
);
GO
IF OBJECT_ID(N'dbo.Messages') IS NULL
CREATE TABLE dbo.Messages
(
    MessageId   bigint           NOT NULL IDENTITY CONSTRAINT PK_Messages PRIMARY KEY,
    ChatId      uniqueidentifier NOT NULL CONSTRAINT FK_Messages_Chats REFERENCES dbo.Chats,
    Role        varchar(10)      NOT NULL CONSTRAINT CK_Messages_Role CHECK (Role IN ('user', 'assistant')),
    Text        nvarchar(max)    NOT NULL,
    -- Sources, cards and steps, exactly as the user saw them.
    DetailsJson nvarchar(max)    NULL CONSTRAINT CK_Messages_Details CHECK (ISJSON(DetailsJson) = 1),
    CreatedAt   datetime2(3)     NOT NULL,
    INDEX IX_Messages_Chat (ChatId, MessageId)
);
GO
-- The three demo users. All names are invented.
INSERT dbo.Users (UserId, DisplayName, Role, Region)
SELECT new.UserId, new.DisplayName, new.Role, new.Region
FROM (VALUES
    (N'maria.lopez', N'Maria Lopez', 'business_user', 'US'),
    (N'lukas.weber', N'Lukas Weber', 'business_user', 'EU'),
    (N'ananya.rao',  N'Ananya Rao',  'executive',     'All')) AS new (UserId, DisplayName, Role, Region)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Users AS known WHERE known.UserId = new.UserId);
GO
