-- READ ONLY. Manufactured works orders where components were drawn short or not at all
-- (the blank-Physical skip, or any other cause). Works before or after Fix_RMLines_Physical_Blank.sql.
-- Expected = Use + Scrap captured, or the required quantity where Use was left at 0.
-- Drawn    = DRAW movements written for that works order and item (desktop and mobile).

;WITH needed AS (
    SELECT h.CompanyID, h.WONum, h.WOrderCloseOffDate, r.SelectionId,
           MAX(r.ItemCode) AS ItemCode,
           SUM(CASE WHEN ISNULL(r.UseQty, 0) + ISNULL(r.ScrapQty, 0) > 0
                    THEN ISNULL(r.UseQty, 0) + ISNULL(r.ScrapQty, 0)
                    ELSE ISNULL(r.Quantity, 0) END) AS Expected
    FROM dbo.WorksOrderRMLines r
    JOIN dbo.WorksOrderLines l  ON l.CompanyID = r.CompanyID AND l.LineID = r.LinkedWOLineID
    JOIN dbo.WorksOrderHeader h ON h.CompanyID = r.CompanyID AND h.ID = r.WOID
    LEFT JOIN dbo.ItemsMaster i ON i.CompanyID = r.CompanyID AND i.ID = r.SelectionId
    WHERE l.Complete = 1
      AND ISNULL(r.Physical, 1) = 1      -- blank counts as stock
      AND ISNULL(i.Physical, 1) = 1      -- services never draw
    GROUP BY h.CompanyID, h.WONum, h.WOrderCloseOffDate, r.SelectionId
),
draws AS (
    SELECT t.CompanyID, t.ItemID, w.WONum, -SUM(t.Qty) AS Drawn
    FROM dbo.ItemTransaction t
    CROSS APPLY (SELECT TRY_CAST(SUBSTRING(t.TransactionReference, 9,
                        CHARINDEX(' ', t.TransactionReference + ' ', 9) - 9) AS int) AS WONum) w
    WHERE t.TransactionType = 'DRAW' AND t.TransactionReference LIKE 'DRAW: WO%'
    GROUP BY t.CompanyID, t.ItemID, w.WONum
),
short AS (
    SELECT n.CompanyID, n.WONum, n.WOrderCloseOffDate, n.ItemCode,
           n.Expected, ISNULL(d.Drawn, 0) AS Drawn, n.Expected - ISNULL(d.Drawn, 0) AS Short
    FROM needed n
    LEFT JOIN draws d ON d.CompanyID = n.CompanyID AND d.ItemID = n.SelectionId AND d.WONum = n.WONum
    WHERE ISNULL(d.Drawn, 0) < n.Expected
)
SELECT * INTO #short FROM short;

-- 1. Per company
SELECT CompanyID, COUNT(DISTINCT WONum) AS WorksOrders, COUNT(*) AS ComponentsShort,
       MIN(WOrderCloseOffDate) AS Earliest, MAX(WOrderCloseOffDate) AS Latest
FROM #short GROUP BY CompanyID ORDER BY CompanyID;

-- 2. Detail
SELECT CompanyID, WONum, WOrderCloseOffDate, ItemCode, Expected, Drawn, Short
FROM #short ORDER BY CompanyID, WOrderCloseOffDate DESC, WONum, ItemCode;

DROP TABLE #short;
