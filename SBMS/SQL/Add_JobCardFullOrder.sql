-- =====================================================================
-- Job cards from full (multi-line) Sales Orders (2026-11-23)
--
-- Company switch: off = today's rule (the order has ONE line, a Service
-- item, which is the job itself). On = a job card can be raised from an
-- order with many lines; at Create Job Card the user picks which of the
-- order's Service lines is the job card header line. Every other order
-- line comes across as a normal job card line.
--
-- JobCardsMaster.HeaderSBCALineID = the Sage line id of the chosen header
-- line. NULL = old job cards: the first Sage line is the header, as before.
--
-- Deliberately OUTSIDE the EF model (raw SQL only) - do NOT touch the EDMX.
-- Idempotent. Run on EVERY tenant database.
-- =====================================================================

IF COL_LENGTH('dbo.CompanyMaster', 'JCFullOrder') IS NULL
BEGIN
    ALTER TABLE dbo.CompanyMaster
        ADD JCFullOrder bit NOT NULL CONSTRAINT DF_CompanyMaster_JCFullOrder DEFAULT (0);
END
GO

IF COL_LENGTH('dbo.JobCardsMaster', 'HeaderSBCALineID') IS NULL
BEGIN
    ALTER TABLE dbo.JobCardsMaster
        ADD HeaderSBCALineID bigint NULL;
END
GO
