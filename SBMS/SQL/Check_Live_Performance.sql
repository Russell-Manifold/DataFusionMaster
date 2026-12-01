-- ---------------------------------------------------------------------
-- READ-ONLY live performance check. Changes nothing. Run in SSMS on the
-- live server while users say it is slow. Takes about 35 seconds (it
-- samples waits for 30 seconds). Each result grid is numbered 1-10.
-- ---------------------------------------------------------------------
USE MyDataFusion;
SET NOCOUNT ON;

-- 1. Server: edition, memory, uptime ------------------------------------
--    Express caps the buffer pool at ~1.4 GB and a database at 10 GB.
SELECT '1 Server' AS [Check],
       CAST(SERVERPROPERTY('Edition') AS varchar(60))        AS Edition,
       CAST(SERVERPROPERTY('ProductVersion') AS varchar(20)) AS Version,
       (SELECT sqlserver_start_time FROM sys.dm_os_sys_info)  AS SqlStarted,
       (SELECT physical_memory_in_use_kb / 1024 FROM sys.dm_os_process_memory)  AS SqlMemoryMB,
       (SELECT total_physical_memory_kb / 1024 FROM sys.dm_os_sys_memory)       AS ServerMemoryMB,
       (SELECT available_physical_memory_kb / 1024 FROM sys.dm_os_sys_memory)   AS ServerFreeMB,
       (SELECT system_memory_state_desc FROM sys.dm_os_sys_memory)              AS MemoryState,
       (SELECT cntr_value FROM sys.dm_os_performance_counters
         WHERE counter_name = 'Page life expectancy' AND object_name LIKE '%Buffer Manager%') AS PageLifeSec;   -- low (< 300) = memory pressure

-- 2. CPU, last 30 minutes (one row a minute) ----------------------------
--    SqlCpu high = SQL is the load; OtherCpu high = IIS / something else on the VM.
DECLARE @ts_now bigint = (SELECT cpu_ticks / (cpu_ticks / ms_ticks) FROM sys.dm_os_sys_info);
SELECT TOP 30 '2 CPU' AS [Check],
       DATEADD(ms, -1 * (@ts_now - [timestamp]), GETDATE()) AS [At],
       SqlCpu, 100 - SqlCpu - Idle AS OtherCpu, Idle
FROM (SELECT [timestamp],
             r.value('(./Record/SchedulerMonitorEvent/SystemHealth/ProcessUtilization)[1]', 'int') AS SqlCpu,
             r.value('(./Record/SchedulerMonitorEvent/SystemHealth/SystemIdle)[1]', 'int')          AS Idle
      FROM (SELECT [timestamp], CONVERT(xml, record) AS r
            FROM sys.dm_os_ring_buffers
            WHERE ring_buffer_type = N'RING_BUFFER_SCHEDULER_MONITOR' AND record LIKE N'%<SystemHealth>%') x) y
ORDER BY [At] DESC;

-- 3. Running right now, and who is blocking whom ------------------------
SELECT '3 Running now' AS [Check],
       r.session_id, r.blocking_session_id AS BlockedBy, r.status, r.command,
       r.wait_type, r.wait_time AS WaitMs, r.total_elapsed_time AS ElapsedMs,
       r.cpu_time AS CpuMs, r.logical_reads, DB_NAME(r.database_id) AS Db,
       s.host_name, s.program_name,
       SUBSTRING(t.text, r.statement_start_offset / 2 + 1,
                 (CASE WHEN r.statement_end_offset = -1 THEN DATALENGTH(t.text) ELSE r.statement_end_offset END
                  - r.statement_start_offset) / 2 + 1) AS RunningSql
FROM sys.dm_exec_requests r
JOIN sys.dm_exec_sessions s ON s.session_id = r.session_id
CROSS APPLY sys.dm_exec_sql_text(r.sql_handle) t
WHERE s.is_user_process = 1 AND r.session_id <> @@SPID
ORDER BY r.total_elapsed_time DESC;

-- 4. Connections by app (a leak shows as hundreds of sleeping sessions) --
SELECT '4 Connections' AS [Check], DB_NAME(database_id) AS Db, program_name, host_name,
       COUNT(*) AS Sessions,
       SUM(CASE WHEN status = 'sleeping' THEN 1 ELSE 0 END) AS Sleeping,
       MIN(last_request_start_time) AS OldestRequest
FROM sys.dm_exec_sessions
WHERE is_user_process = 1
GROUP BY DB_NAME(database_id), program_name, host_name
ORDER BY Sessions DESC;

-- 5. What SQL waited on during a 30-second sample ------------------------
--    PAGEIOLATCH = disk reads; LCK_M = blocking; SOS_SCHEDULER_YIELD / CXPACKET = CPU;
--    RESOURCE_SEMAPHORE = memory grants; WRITELOG = log disk; ASYNC_NETWORK_IO = app slow to read results.
SELECT wait_type, waiting_tasks_count, wait_time_ms
INTO #w1 FROM sys.dm_os_wait_stats;
WAITFOR DELAY '00:00:30';
SELECT TOP 12 '5 Waits (30s)' AS [Check], w2.wait_type,
       w2.wait_time_ms - w1.wait_time_ms               AS WaitMs,
       w2.waiting_tasks_count - w1.waiting_tasks_count AS Waits
FROM sys.dm_os_wait_stats w2
JOIN #w1 w1 ON w1.wait_type = w2.wait_type
WHERE w2.wait_time_ms - w1.wait_time_ms > 0
  AND w2.wait_type NOT IN ('SLEEP_TASK','LAZYWRITER_SLEEP','SQLTRACE_INCREMENTAL_FLUSH_SLEEP','REQUEST_FOR_DEADLOCK_SEARCH',
      'XE_TIMER_EVENT','XE_DISPATCHER_WAIT','LOGMGR_QUEUE','CHECKPOINT_QUEUE','BROKER_TO_FLUSH','BROKER_TASK_STOP',
      'BROKER_EVENTHANDLER','BROKER_RECEIVE_WAITFOR','FT_IFTS_SCHEDULER_IDLE_WAIT','DIRTY_PAGE_POLL','HADR_FILESTREAM_IOMGR_IOCOMPLETION',
      'SP_SERVER_DIAGNOSTICS_SLEEP','WAITFOR','SLEEP_BPOOL_FLUSH','QDS_PERSIST_TASK_MAIN_LOOP_SLEEP','QDS_CLEANUP_STALE_QUERIES_TASK_MAIN_LOOP_SLEEP',
      'SQLTRACE_BUFFER_FLUSH','CLR_AUTO_EVENT','CLR_MANUAL_EVENT','ONDEMAND_TASK_QUEUE','PREEMPTIVE_XE_DISPATCHER','XE_LIVE_TARGET_TVF',
      'SOS_WORK_DISPATCHER','PARALLEL_REDO_WORKER_WAIT_WORK','HADR_WORK_QUEUE','SLEEP_SYSTEMTASK','SLEEP_DBSTARTUP','SLEEP_DCOMSTARTUP','SLEEP_MASTERDBREADY')
ORDER BY WaitMs DESC;
DROP TABLE #w1;

-- 6. Heaviest queries run today (from the plan cache) ---------------------
SELECT TOP 15 '6 Heavy queries today' AS [Check],
       qs.execution_count AS Runs,
       qs.total_worker_time / 1000 / qs.execution_count     AS AvgCpuMs,
       qs.total_elapsed_time / 1000 / qs.execution_count    AS AvgElapsedMs,
       qs.total_logical_reads / qs.execution_count          AS AvgReads,
       qs.total_worker_time / 1000                          AS TotalCpuMs,
       qs.last_execution_time,
       OBJECT_NAME(t.objectid, t.dbid) AS ProcName,
       SUBSTRING(t.text, qs.statement_start_offset / 2 + 1,
                 (CASE WHEN qs.statement_end_offset = -1 THEN DATALENGTH(t.text) ELSE qs.statement_end_offset END
                  - qs.statement_start_offset) / 2 + 1) AS QuerySql
FROM sys.dm_exec_query_stats qs
CROSS APPLY sys.dm_exec_sql_text(qs.sql_handle) t
WHERE qs.last_execution_time >= CAST(GETDATE() AS date)
ORDER BY qs.total_worker_time DESC;

-- 7. Disk speed per database file (since SQL started) ---------------------
--    Avg read/write over ~20 ms on data files, or ~5 ms on the log, is slow disk.
SELECT '7 Disk' AS [Check], DB_NAME(f.database_id) AS Db, mf.name AS FileName, mf.type_desc,
       f.size_on_disk_bytes / 1048576 AS SizeMB,
       CASE WHEN f.num_of_reads  = 0 THEN 0 ELSE f.io_stall_read_ms  / f.num_of_reads  END AS AvgReadMs,
       CASE WHEN f.num_of_writes = 0 THEN 0 ELSE f.io_stall_write_ms / f.num_of_writes END AS AvgWriteMs,
       mf.physical_name
FROM sys.dm_io_virtual_file_stats(NULL, NULL) f
JOIN sys.master_files mf ON mf.database_id = f.database_id AND mf.file_id = f.file_id
ORDER BY (f.io_stall_read_ms + f.io_stall_write_ms) DESC;

-- 8. Backups today (a backup during the day slows everything) ------------
SELECT '8 Backups today' AS [Check], database_name, type AS BackupType,
       backup_start_date, backup_finish_date,
       DATEDIFF(second, backup_start_date, backup_finish_date) AS Seconds
FROM msdb.dbo.backupset
WHERE backup_start_date >= CAST(GETDATE() AS date)
ORDER BY backup_start_date DESC;

-- 9. Busiest tables: size and when their statistics were last updated -----
--    Stale stats on a big, busy table give bad plans (slow lists and reports).
SELECT TOP 15 '9 Tables' AS [Check], OBJECT_NAME(p.object_id) AS TableName,
       SUM(p.row_count) AS RowsCount,
       (SELECT MIN(STATS_DATE(s.object_id, s.stats_id)) FROM sys.stats s WHERE s.object_id = p.object_id) AS OldestStats,
       (SELECT MAX(STATS_DATE(s.object_id, s.stats_id)) FROM sys.stats s WHERE s.object_id = p.object_id) AS NewestStats
FROM sys.dm_db_partition_stats p
JOIN sys.objects o ON o.object_id = p.object_id AND o.type = 'U'
WHERE p.index_id IN (0, 1)
GROUP BY p.object_id
ORDER BY SUM(p.row_count) DESC;

-- 10. Indexes SQL Server says it is missing (since it started) ------------
SELECT TOP 10 '10 Missing indexes' AS [Check],
       OBJECT_NAME(d.object_id, d.database_id) AS TableName,
       CAST(gs.avg_user_impact AS int) AS ImpactPct, gs.user_seeks + gs.user_scans AS TimesWanted,
       d.equality_columns, d.inequality_columns, d.included_columns
FROM sys.dm_db_missing_index_group_stats gs
JOIN sys.dm_db_missing_index_groups g ON g.index_group_handle = gs.group_handle
JOIN sys.dm_db_missing_index_details d ON d.index_handle = g.index_handle
WHERE d.database_id = DB_ID()
ORDER BY gs.avg_user_impact * (gs.user_seeks + gs.user_scans) DESC;
