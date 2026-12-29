-- The customer database: three tables, all data invented. Safe to run again.

IF DB_ID(N'InsuranceDb') IS NULL
    CREATE DATABASE InsuranceDb;
GO
USE InsuranceDb;
GO

IF OBJECT_ID(N'dbo.Customers') IS NULL
    CREATE TABLE dbo.Customers
    (
        CustomerNumber varchar(10)   NOT NULL CONSTRAINT PK_Customers PRIMARY KEY,   -- CUS-1001
        FullName       nvarchar(100) NOT NULL,
        City           nvarchar(50)  NOT NULL,
        Email          varchar(100)  NOT NULL,
        Phone          varchar(20)   NOT NULL,
        DateOfBirth    date          NOT NULL    -- the read-only login can't read this column
    );
GO

IF OBJECT_ID(N'dbo.Policies') IS NULL
    CREATE TABLE dbo.Policies
    (
        PolicyNumber   varchar(10)   NOT NULL CONSTRAINT PK_Policies PRIMARY KEY,    -- POL-1001
        CustomerNumber varchar(10)   NOT NULL CONSTRAINT FK_Policies_Customers REFERENCES dbo.Customers,
        PolicyType     varchar(10)   NOT NULL CONSTRAINT CK_Policies_Type CHECK (PolicyType IN ('Home', 'Auto', 'Travel')),
        StartDate      date          NOT NULL,
        EndDate        date          NOT NULL,
        CancelledOn    date          NULL,
        AnnualPremium  decimal(10,2) NOT NULL,   -- pounds
        CoverLimit     decimal(12,2) NOT NULL,   -- pounds

        -- Calculated whenever it is read, so a policy expires without anyone changing it.
        Status AS CAST(CASE
            WHEN CancelledOn IS NOT NULL THEN 'Cancelled'
            WHEN EndDate < CAST(GETDATE() AS date) THEN 'Expired'
            ELSE 'Active' END AS varchar(10))
    );
GO

IF OBJECT_ID(N'dbo.Claims') IS NULL
    CREATE TABLE dbo.Claims
    (
        ClaimNumber    varchar(10)   NOT NULL CONSTRAINT PK_Claims PRIMARY KEY,      -- CLM-1001
        PolicyNumber   varchar(10)   NOT NULL CONSTRAINT FK_Claims_Policies REFERENCES dbo.Policies,
        ClaimDate      date          NOT NULL,
        Description    nvarchar(200) NOT NULL,
        Status         varchar(10)   NOT NULL CONSTRAINT CK_Claims_Status CHECK (Status IN ('Submitted', 'In review', 'Approved', 'Rejected', 'Paid')),
        ClaimedAmount  decimal(10,2) NOT NULL,   -- pounds
        PaidAmount     decimal(10,2) NULL,       -- pounds, only for paid claims
        CONSTRAINT CK_Claims_Paid CHECK ((Status = 'Paid' AND PaidAmount IS NOT NULL) OR (Status <> 'Paid' AND PaidAmount IS NULL))
    );
GO
