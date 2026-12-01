-- Rimex: opening balance for RA-2519.50-WH-EM-5-02 landed on the OLD (inactive) item row left behind
-- when Sage renumbered the item, so Import Opening Balances said "1 updated" but the screen still shows 0.
-- Moves those rows onto the active item row with the same code. Nothing is deleted.
DECLARE @Co bigint = 955468;
DECLARE @Code varchar(50) = 'RA-2519.50-WH-EM-5-02';

DECLARE @OldID bigint, @NewID bigint;
SELECT @OldID = MAX(ID) FROM dbo.ItemsMaster WHERE CompanyID = @Co AND Code = @Code AND ISNULL(Active, 0) = 0;
SELECT @NewID = MAX(ID) FROM dbo.ItemsMaster WHERE CompanyID = @Co AND Code = @Code AND Active = 1;

-- Preview
SELECT ID, Code, Active, Physical, QuantityOnHand, IsLotTracked FROM dbo.ItemsMaster WHERE CompanyID = @Co AND Code = @Code;
SELECT ItemID, TransactionType, ToID, Qty, TransactionDate, TransactionReference
FROM dbo.ItemTransaction WHERE CompanyID = @Co AND ItemID IN (@OldID, @NewID) ORDER BY TransactionDate;

-- Fix (only when both rows were found)
IF @OldID IS NOT NULL AND @NewID IS NOT NULL
BEGIN
    UPDATE dbo.ItemTransaction  SET ItemID = @NewID WHERE CompanyID = @Co AND ItemID = @OldID;
    UPDATE dbo.LotTrackingMaster SET ItemId = @NewID WHERE CompanyID = @Co AND ItemId = @OldID;
    UPDATE o SET o.ItemID = @NewID
    FROM dbo.ItemStoreLinkMaster o
    WHERE o.CompanyID = @Co AND o.ItemID = @OldID
      AND NOT EXISTS (SELECT 1 FROM dbo.ItemStoreLinkMaster n
                      WHERE n.CompanyID = @Co AND n.ItemID = @NewID AND n.StoreID = o.StoreID);
END
