/*
    Log a ticket (Help screen)
    Every ticket a Data Fusion user logs is saved here first, then sent to the NestErp
    helpdesk (HD Ticket, Platform = Data Fusion). NestTicket stays NULL until Nest accepts
    it; unsent rows are retried by the app (SupportTickets.RetryUnsentSoon).
    Raw SQL table, outside the EF model: no Update Model needed.

    Support query:
      SELECT * FROM dbo.SupportTickets WHERE NestTicket IS NULL ORDER BY TicketID;

    Safe to re-run.
*/
IF OBJECT_ID(N'dbo.SupportTickets', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.SupportTickets (
        TicketID     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_SupportTickets PRIMARY KEY,
        CoID         bigint          NOT NULL,  -- Sage company ID (UserDetails.CoID)
        LoggedBy     nvarchar(100)   NOT NULL,  -- Data Fusion login name
        ReplyTo      nvarchar(140)   NOT NULL,  -- raised_by on Nest: replies go here
        TicketType   nvarchar(20)    NOT NULL,
        Priority     nvarchar(10)    NOT NULL,
        Subject      nvarchar(140)   NOT NULL,
        Description  nvarchar(max)   NOT NULL,  -- HTML exactly as sent to Nest
        CreatedAt    datetime        NOT NULL CONSTRAINT DF_SupportTickets_CreatedAt DEFAULT GETDATE(),
        NestTicket   nvarchar(20)    NULL,      -- Nest HD Ticket number once accepted
        SentAt       datetime        NULL,
        Attempts     int             NOT NULL CONSTRAINT DF_SupportTickets_Attempts DEFAULT 0,
        LastTry      datetime        NULL,
        LastError    nvarchar(500)   NULL
    );
    CREATE INDEX IX_SupportTickets_CoID ON dbo.SupportTickets (CoID, TicketID DESC);
END
GO
