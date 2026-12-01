-- ---------------------------------------------------------------------
-- Speeds up the per-document deletes in the Sage document sync (ApiUrlCall):
--   DELETE FROM DITransactionsTbl WHERE Number = '...' AND CoID = '...'
-- Live check 2026-11-18: each one scanned the whole table (~33,000 reads, ~150 ms).
-- Adds nothing if a (CoID, Number) index already exists. Safe to re-run.
-- Express builds indexes offline: the table is locked while it builds.
-- ---------------------------------------------------------------------
USE MyDataFusion;

IF EXISTS (SELECT 1 FROM sys.indexes i
           WHERE i.object_id = OBJECT_ID('dbo.DITransactionsTbl')
             AND (SELECT COUNT(*) FROM sys.index_columns ic
                  JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND c.name = CASE ic.key_ordinal WHEN 1 THEN 'CoID' WHEN 2 THEN 'Number' END) = 2)
    PRINT 'Already indexed on (CoID, Number) - nothing to do.';
ELSE IF EXISTS (SELECT 1 FROM sys.columns
                WHERE object_id = OBJECT_ID('dbo.DITransactionsTbl') AND name IN ('CoID', 'Number') AND max_length = -1)
    PRINT 'CoID or Number is a MAX-length column and cannot be indexed - send me the table definition.';
ELSE
BEGIN
    CREATE NONCLUSTERED INDEX IX_DITransactionsTbl_CoID_Number ON dbo.DITransactionsTbl (CoID, Number);
    PRINT 'Created IX_DITransactionsTbl_CoID_Number.';
END
GO

-- ---------------------------------------------------------------------
-- Second missing index from the same check: works-order raw-material lines looked up
-- by (CompanyID, LinkedWOLineID) - 1,700 runs today, wanted 36,673 times, 88% impact.
-- ---------------------------------------------------------------------
IF EXISTS (SELECT 1 FROM sys.indexes i
           WHERE i.object_id = OBJECT_ID('dbo.WorksOrderRMLines')
             AND (SELECT COUNT(*) FROM sys.index_columns ic
                  JOIN sys.columns c ON c.object_id = ic.object_id AND c.column_id = ic.column_id
                  WHERE ic.object_id = i.object_id AND ic.index_id = i.index_id
                    AND c.name = CASE ic.key_ordinal WHEN 1 THEN 'CompanyID' WHEN 2 THEN 'LinkedWOLineID' END) = 2)
    PRINT 'WorksOrderRMLines already indexed on (CompanyID, LinkedWOLineID) - nothing to do.';
ELSE
BEGIN
    CREATE NONCLUSTERED INDEX IX_WorksOrderRMLines_Company_LinkedWOLine ON dbo.WorksOrderRMLines (CompanyID, LinkedWOLineID);
    PRINT 'Created IX_WorksOrderRMLines_Company_LinkedWOLine.';
END
