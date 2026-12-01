-- READ ONLY. Rimex multi-line works order: why only the last line drew its components.
-- Set @WONum to a works order that went wrong (26 = the one Jurie sent).
DECLARE @WONum int = 26;
DECLARE @LinkedDoc varchar(50) = 'RASO0000161';

DECLARE @WOID bigint, @Co bigint;
SELECT TOP 1 @WOID = ID, @Co = CompanyID
FROM dbo.WorksOrderHeader
WHERE WONum = @WONum AND LinkedDocumentNum = @LinkedDoc
ORDER BY ID DESC;

-- 1. Header
SELECT ID, CompanyID, WONum, Status, Active, LinkedDocumentNum, WOrderDate, WOrderCloseOffDate
FROM dbo.WorksOrderHeader WHERE ID = @WOID;

-- 2. Finished-good lines
SELECT LineID, ItemCode, Quantity, ToStoreID, Complete, Active
FROM dbo.WorksOrderLines WHERE CompanyID = @Co AND WOID = @WOID ORDER BY LineID;

-- 3. Component lines - Physical NULL/0 hides the store box and the line is never drawn
SELECT LineID, LinkedWOLineID, ItemCode, Quantity, UseQty, ScrapQty, StoreCodeFrom, Physical, UnitCost
FROM dbo.WorksOrderRMLines WHERE CompanyID = @Co AND WOID = @WOID ORDER BY LinkedWOLineID, LineID;

-- 4. What the manufacture claimed (H = finished good, use/scrap = component draws)
SELECT AdjKey, PostedAt
FROM dbo.ManfPostedAdjustments WHERE CompanyID = @Co AND WOID = @WOID ORDER BY ID;

-- 5. Stock movements actually written (MANF = finished good, DRAW = component)
SELECT TransactionDate, TransactionType, ItemCode, Qty, PriceExclusive, TransactionReference
FROM dbo.ItemTransaction
WHERE CompanyID = @Co AND TransactionReference LIKE '%: WO' + CAST(@WONum AS varchar(10)) + ' -%'
ORDER BY TransactionDate;

-- 6. This company's recent works orders, to pick another one that went wrong
SELECT TOP 15 h.WONum, h.Status, h.LinkedDocumentNum, h.WOrderDate,
       (SELECT COUNT(*) FROM dbo.WorksOrderLines l WHERE l.CompanyID = h.CompanyID AND l.WOID = h.ID) AS FGLines,
       (SELECT COUNT(*) FROM dbo.WorksOrderRMLines r WHERE r.CompanyID = h.CompanyID AND r.WOID = h.ID AND r.Physical IS NULL) AS RMPhysicalNull
FROM dbo.WorksOrderHeader h
WHERE h.CompanyID = @Co
ORDER BY h.ID DESC;
