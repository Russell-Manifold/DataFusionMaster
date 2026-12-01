-- ---------------------------------------------------------------------
-- dbo.SOInvoiceLines: the Sage invoice lines that came from a sales order
-- (invoice FromDocument = SO number). Sales Order Tracking reads its
-- "qty invoiced" and invoice drill-down from here instead of DITransactionsTbl.
--
-- Run on each database (demo for testing, then live) BEFORE the code that
-- uses it goes there. Pick the database in SSMS first. Safe to re-run.
-- ---------------------------------------------------------------------

IF OBJECT_ID('dbo.SOInvoiceLines') IS NULL
BEGIN
    CREATE TABLE dbo.SOInvoiceLines
    (
        ID          bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_SOInvoiceLines PRIMARY KEY,
        CoID        bigint        NOT NULL,
        InvNumber   nvarchar(50)  NOT NULL,
        InvDate     date          NULL,
        SONumber    nvarchar(50)  NOT NULL,
        ItemCode    nvarchar(100) NULL,
        Description nvarchar(max) NULL,
        Quantity    decimal(18,4) NULL
    );
    CREATE NONCLUSTERED INDEX IX_SOInvoiceLines_Co_SO  ON dbo.SOInvoiceLines (CoID, SONumber) INCLUDE (InvNumber, InvDate, ItemCode, Quantity);
    CREATE NONCLUSTERED INDEX IX_SOInvoiceLines_Co_Inv ON dbo.SOInvoiceLines (CoID, InvNumber);
    PRINT 'Created dbo.SOInvoiceLines.';
END
GO

-- Copy the invoice lines already synced into DITransactionsTbl, so open SOs keep their
-- invoiced qty. Only invoices not already in the new table are copied, so it can be run
-- now and again straight after the deploy (to catch invoices the old code synced meanwhile).
INSERT INTO dbo.SOInvoiceLines (CoID, InvNumber, InvDate, SONumber, ItemCode, Description, Quantity)
SELECT TRY_CAST(d.CoID AS bigint), LEFT(d.Number, 50), TRY_CAST(d.[Date] AS date), LEFT(d.From_Document, 50),
       LEFT(d.Item, 100), d.Description, TRY_CAST(d.Quantity AS decimal(18,4))
FROM dbo.DITransactionsTbl d
WHERE d.[Type] = 'Tax_Invoice'
  AND ISNULL(d.From_Document, '') <> ''
  AND d.Number IS NOT NULL
  AND TRY_CAST(d.CoID AS bigint) IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM dbo.SOInvoiceLines s
                  WHERE s.CoID = TRY_CAST(d.CoID AS bigint) AND s.InvNumber = LEFT(d.Number, 50));
PRINT CAST(@@ROWCOUNT AS varchar(20)) + ' invoice lines copied from DITransactionsTbl.';
GO

-- Read-only: anything else in this database that still reads DITransactionsTbl
-- (should list nothing once the code is deployed - then the table can go).
SELECT OBJECT_SCHEMA_NAME(object_id) + '.' + OBJECT_NAME(object_id) AS StillUsesDITransactionsTbl
FROM sys.sql_modules
WHERE definition LIKE '%DITransactionsTbl%';
