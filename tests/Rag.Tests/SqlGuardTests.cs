using Rag.Core.StructuredData;

namespace Rag.Tests;

public class SqlGuardTests
{
    [Theory]
    [InlineData("SELECT ClaimNumber FROM Claims WHERE Status = 'In review'")]
    [InlineData("SELECT TOP (5) c.FullName, SUM(k.ClaimedAmount) AS Total FROM dbo.Customers AS c JOIN dbo.Policies p ON p.CustomerNumber = c.CustomerNumber LEFT JOIN [Claims] k ON k.PolicyNumber = p.PolicyNumber GROUP BY c.FullName HAVING COUNT(*) > 1 ORDER BY Total DESC;")]
    [InlineData("WITH Totals AS (SELECT PolicyNumber, SUM(ClaimedAmount) AS Total FROM Claims GROUP BY PolicyNumber) SELECT * FROM Totals WHERE Total > 5000")]
    [InlineData("SELECT * FROM (SELECT PolicyType, AVG(AnnualPremium) AS P FROM Policies GROUP BY PolicyType) AS x WHERE EXISTS (SELECT 1 FROM Claims)")]
    [InlineData("SELECT ClaimNumber FROM Claims WHERE Description LIKE '%DELETE; DROP TABLE%' -- a comment")]
    [InlineData("SELECT PolicyNumber FROM Policies WHERE EndDate < DATEADD(day, 30, CAST(GETDATE() AS date)) UNION SELECT PolicyNumber FROM Claims")]
    [InlineData("SELECT CASE WHEN COALESCE(PaidAmount, 0) > 0 THEN 'yes' ELSE LEFT(Status, 2) END AS Paid, ROW_NUMBER() OVER (ORDER BY ClaimDate) AS n FROM Claims")]
    public void A_question_in_SQL_is_allowed(string sql) => Assert.Null(SqlGuard.Check(sql));

    [Theory]
    [InlineData("UPDATE Claims SET Status = 'Paid'")]
    [InlineData("DELETE FROM Claims")]
    [InlineData("DROP TABLE Claims")]
    [InlineData("EXEC sp_who")]
    [InlineData("WAITFOR DELAY '00:01'")]
    [InlineData("WITH x AS (SELECT * FROM Claims) DELETE FROM x")]
    [InlineData("SELECT 1; DELETE FROM Claims")]
    [InlineData("SELECT 1 DELETE FROM Claims")]                                    // no semicolon needed
    [InlineData("SELECT 1 /* harmless */; /**/ DROP TABLE Claims -- end")]
    [InlineData("SELECT ClaimNumber FROM Claims\nGO\nDROP TABLE Claims")]
    [InlineData("SELECT * FROM Claims; SELECT * FROM Policies")]
    [InlineData("")]
    [InlineData("I can't answer that")]
    public void Anything_but_one_SELECT_is_refused(string sql) => Assert.NotNull(SqlGuard.Check(sql));

    [Theory]
    [InlineData("SELECT * INTO Copy FROM Claims", "INTO")]
    [InlineData("SELECT name FROM sys.sql_logins", "sql_logins")]
    [InlineData("SELECT * FROM INFORMATION_SCHEMA.TABLES", "TABLES")]
    [InlineData("SELECT * FROM AssistantDb.dbo.Claims", "Claims")]                 // another database
    [InlineData("SELECT * FROM master..Claims", "Claims")]
    [InlineData("SELECT * FROM Server2.InsuranceDb.dbo.Claims", "Claims")]
    [InlineData("SELECT * FROM other.Claims", "Claims")]
    [InlineData("SELECT ClaimNumber FROM Claims WHERE EXISTS (SELECT 1 FROM sys.objects)", "objects")]
    [InlineData("SELECT (SELECT TOP 1 name FROM sys.databases) AS n FROM Claims", "databases")]
    [InlineData("WITH x AS (SELECT name FROM sys.tables) SELECT * FROM x", "tables")]
    [InlineData("WITH Claims AS (SELECT 1 AS a) SELECT * FROM Claims", "another name")]
    [InlineData("SELECT * FROM Claims WITH (TABLOCKX)", "Hints")]
    [InlineData("SELECT * FROM Claims OPTION (MAXRECURSION 0)", "OPTION")]
    [InlineData("SELECT * FROM OPENROWSET(BULK '/etc/passwd', SINGLE_CLOB) AS f", "FROM")]
    [InlineData("SELECT * FROM OPENQUERY(Other, 'SELECT 1')", "FROM")]
    [InlineData("SELECT * FROM fn_my_permissions(NULL, 'SERVER')", "FROM")]
    [InlineData("SELECT * FROM STRING_SPLIT('a,b', ',')", "FROM")]
    [InlineData("SELECT SUSER_NAME() AS n", "SUSER_NAME")]
    [InlineData("SELECT dbo.Anything() AS n", "Anything")]
    [InlineData("SELECT CURRENT_USER AS n", "CURRENT_TIMESTAMP")]
    [InlineData("SELECT @@VERSION AS n", "@@VERSION")]
    [InlineData("SELECT ClaimNumber FROM Claims WHERE ClaimNumber = @number", "Variables")]
    public void A_SELECT_can_be_refused_too(string sql, string reason) => Assert.Contains(reason, SqlGuard.Check(sql));
}
