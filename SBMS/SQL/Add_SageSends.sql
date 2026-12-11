/*
    Send to Sage in the background (Sales Order: Update Sage SO and Create Sage Tax Invoice)
    One row per send. FinishedAt stays NULL while it runs; Ok/Message say how it ended.
    Seen = 1 once the person who started it has had the pop-up.
    Raw SQL table, outside the EF model: no Update Model needed.

    Support query:
      SELECT TOP 50 * FROM dbo.SageSends ORDER BY SendID DESC;

    Safe to re-run.
*/
IF OBJECT_ID(N'dbo.SageSends', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SageSends (
        SendID      int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SageSends PRIMARY KEY,
        CompanyID   bigint            NOT NULL,
        DocID       bigint            NOT NULL,
        DocNumber   nvarchar(50)      NULL,
        DocGUID     uniqueidentifier  NULL,      -- for the pop-up's Open order link
        Job         varchar(10)       NOT NULL,  -- 'Update' or 'Invoice'
        UserGUID    uniqueidentifier  NOT NULL,  -- who started it: gets the pop-up
        StartedAt   datetime          NOT NULL,  -- web server clock
        FinishedAt  datetime          NULL,
        Ok          bit               NULL,
        Message     nvarchar(1000)    NULL,
        Seen        bit               NOT NULL CONSTRAINT DF_SageSends_Seen DEFAULT 0
    );
    CREATE INDEX IX_SageSends_Doc ON dbo.SageSends (CompanyID, DocID, SendID DESC);
    CREATE INDEX IX_SageSends_Unseen ON dbo.SageSends (UserGUID) INCLUDE (FinishedAt, StartedAt) WHERE Seen = 0;
END
GO
