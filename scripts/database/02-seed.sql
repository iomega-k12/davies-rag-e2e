-- 10 customers, 15 policies and 20 claims. Every person, address and amount is invented:
-- the phone numbers are from ranges reserved for films and books, and example.com belongs to nobody.
-- Dates are counted from the day of setup, so some policies are always about to expire.

USE InsuranceDb;
GO
SET NOCOUNT, XACT_ABORT ON;

IF EXISTS (SELECT 1 FROM dbo.Customers)
BEGIN
    PRINT 'The data is already there, so nothing was added.';
    RETURN;
END;

DECLARE @today date = GETDATE();

BEGIN TRANSACTION;

INSERT dbo.Customers (CustomerNumber, FullName, City, Email, Phone, DateOfBirth) VALUES
    ('CUS-1001', N'Asha Verma',      N'Leeds',      'asha.verma@example.com',      '07700 900101', '1984-03-12'),
    ('CUS-1002', N'Oliver Bennett',  N'Bristol',    'oliver.bennett@example.com',  '07700 900102', '1979-11-02'),
    ('CUS-1003', N'Grace Okafor',    N'Manchester', 'grace.okafor@example.com',    '07700 900103', '1990-07-25'),
    ('CUS-1004', N'Tomasz Nowak',    N'Leeds',      'tomasz.nowak@example.com',    '07700 900104', '1995-01-30'),
    ('CUS-1005', N'Emily Carter',    N'London',     'emily.carter@example.com',    '07700 900105', '1968-09-14'),
    ('CUS-1006', N'Daniel Hughes',   N'Cardiff',    'daniel.hughes@example.com',   '07700 900106', '1973-05-08'),
    ('CUS-1007', N'Fatima Rahman',   N'Birmingham', 'fatima.rahman@example.com',   '07700 900107', '1988-12-19'),
    ('CUS-1008', N'Callum Fraser',   N'Glasgow',    'callum.fraser@example.com',   '07700 900108', '1992-04-03'),
    ('CUS-1009', N'Sofia Rossi',     N'London',     'sofia.rossi@example.com',     '07700 900109', '1986-08-21'),
    ('CUS-1010', N'James Whitfield', N'York',       'james.whitfield@example.com', '07700 900110', '1959-02-17');

INSERT dbo.Policies (PolicyNumber, CustomerNumber, PolicyType, StartDate, EndDate, CancelledOn, AnnualPremium, CoverLimit)
SELECT Number, Customer, Type, DATEADD(day, StartsIn, @today), DATEADD(day, EndsIn, @today), DATEADD(day, CancelledIn, @today), Premium, Limit
FROM (VALUES
    ('POL-1001', 'CUS-1001', 'Home',   -200,  165, NULL, 420, 300000),
    ('POL-1002', 'CUS-1001', 'Travel', -340,   25, NULL,  95,  50000),
    ('POL-1003', 'CUS-1002', 'Auto',   -100,  265, NULL, 610,  40000),
    ('POL-1004', 'CUS-1003', 'Home',   -350,   15, NULL, 380, 250000),
    ('POL-1005', 'CUS-1003', 'Auto',    -60,  305, NULL, 720,  35000),
    ('POL-1006', 'CUS-1004', 'Travel',  -30,  335, NULL, 110,  50000),
    ('POL-1007', 'CUS-1005', 'Home',   -150,  215, NULL, 690, 500000),
    ('POL-1008', 'CUS-1005', 'Auto',   -325,   40, NULL, 840,  60000),
    ('POL-1009', 'CUS-1006', 'Home',   -500, -135, NULL, 360, 220000),
    ('POL-1010', 'CUS-1006', 'Home',   -134,  231, NULL, 375, 220000),
    ('POL-1011', 'CUS-1007', 'Auto',   -250,  115,  -20, 560,  30000),
    ('POL-1012', 'CUS-1008', 'Travel', -400,  -35, NULL,  85,  25000),
    ('POL-1013', 'CUS-1008', 'Home',    -80,  285, NULL, 410, 280000),
    ('POL-1014', 'CUS-1009', 'Travel', -345,   20, NULL, 130, 100000),
    ('POL-1015', 'CUS-1010', 'Auto',    -10,  355, NULL, 655,  45000)
) AS Policy (Number, Customer, Type, StartsIn, EndsIn, CancelledIn, Premium, Limit);

INSERT dbo.Claims (ClaimNumber, PolicyNumber, ClaimDate, Description, Status, ClaimedAmount, PaidAmount)
SELECT Number, Policy, DATEADD(day, -DaysAgo, @today), Description, Status, Claimed, Paid
FROM (VALUES
    ('CLM-1001', 'POL-1001',  12, N'Burst pipe in the kitchen',               'In review',  4200, NULL),
    ('CLM-1002', 'POL-1002',  90, N'Suitcase lost by the airline',            'Paid',        650,  600),
    ('CLM-1003', 'POL-1003',  45, N'Rear bumper damaged in a car park',       'Paid',       1180,  930),
    ('CLM-1004', 'POL-1004', 200, N'Roof damaged by a storm',                 'Paid',       7400, 6900),
    ('CLM-1005', 'POL-1004',  20, N'Bicycle stolen from the garage',          'Submitted',   900, NULL),
    ('CLM-1006', 'POL-1005',  30, N'Cracked windshield',                      'Paid',        340,  290),
    ('CLM-1007', 'POL-1006',  15, N'Trip cancelled because of illness',       'Approved',   1250, NULL),
    ('CLM-1008', 'POL-1007', 120, N'Water damage from the flat above',        'Paid',       5600, 5350),
    ('CLM-1009', 'POL-1007',  25, N'Jewelry stolen in a burglary',            'Rejected',   3800, NULL),
    ('CLM-1010', 'POL-1008',  18, N'Collision at a roundabout',               'In review',  9300, NULL),
    ('CLM-1011', 'POL-1008',   8, N'Side mirror broken by another car',       'In review',   260, NULL),
    ('CLM-1012', 'POL-1009', 300, N'Garden shed destroyed by fire',           'Paid',       2100, 1850),
    ('CLM-1013', 'POL-1010',  40, N'Freezer food spoiled by a power cut',     'Rejected',    180, NULL),
    ('CLM-1014', 'POL-1011', 100, N'Car stolen from the driveway',            'Paid',      14500, 14000),
    ('CLM-1015', 'POL-1012',  60, N'Emergency dental treatment abroad',       'Paid',        480,  430),
    ('CLM-1016', 'POL-1013',   5, N'Living room window broken',               'Submitted',   320, NULL),
    ('CLM-1017', 'POL-1014',  70, N'Phone stolen on the beach',               'Rejected',    750, NULL),
    ('CLM-1018', 'POL-1014',  10, N'Hospital stay after a fall',              'Approved',   8200, NULL),
    ('CLM-1019', 'POL-1015',   3, N'Hit a parked car',                        'In review',  2750, NULL),
    ('CLM-1020', 'POL-1003',   7, N'Hail damage to the car roof',             'Submitted',  1600, NULL)
) AS Claim (Number, Policy, DaysAgo, Description, Status, Claimed, Paid);

COMMIT;
PRINT 'Added 10 customers, 15 policies and 20 claims.';
GO
