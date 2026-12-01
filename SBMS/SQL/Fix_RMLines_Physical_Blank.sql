-- Works order component lines saved with a blank Physical flag -> YES.
-- Blank hid the store box on Manufacture, so the line was never drawn (Rimex WO 26).
-- Lines whose item is itself marked non-stock (services) are left alone.

-- Preview
SELECT r.CompanyID, COUNT(*) AS BlankLines
FROM dbo.WorksOrderRMLines r
LEFT JOIN dbo.ItemsMaster i ON i.CompanyID = r.CompanyID AND i.ID = r.SelectionId
WHERE r.Physical IS NULL AND ISNULL(i.Physical, 1) = 1
GROUP BY r.CompanyID;

-- Fix
UPDATE r SET r.Physical = 1
FROM dbo.WorksOrderRMLines r
LEFT JOIN dbo.ItemsMaster i ON i.CompanyID = r.CompanyID AND i.ID = r.SelectionId
WHERE r.Physical IS NULL AND ISNULL(i.Physical, 1) = 1;
