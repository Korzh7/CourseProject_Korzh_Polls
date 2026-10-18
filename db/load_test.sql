-- ===================================================================
-- Нагрузочное тестирование базы данных DB_Korzh_Polls
-- Цель: проверка производительности аналитических представлений и
--       хранимых процедур при большом объеме данных (5 000+ записей)
-- ===================================================================

USE DB_Korzh_Polls;
GO

SET NOCOUNT ON;

DECLARE @tStart datetime2, @tEnd datetime2;
DECLARE @i int = 1;

-- 1. Генерация 2 000 синтетических пользователей и 5 000 откликов/ответов в транзакции
BEGIN TRAN;

PRINT N'=== Генерация тестовой нагрузки ===';
SET @tStart = SYSDATETIME();

-- Отключаем триггер аудита на время массовой вставки синтетики, чтобы замерить чистую нагрузку
DISABLE TRIGGER [dbo].[tr_UserAccount_Audit] ON [dbo].[user_account];
DISABLE TRIGGER [dbo].[tr_Response_PreventClosedPoll] ON [dbo].[response];

;WITH Nums AS (
    SELECT TOP (2000) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) AS n
    FROM sys.all_objects a CROSS JOIN sys.all_objects b
)
INSERT INTO [user_account] ([login], [password_hash], [role_id], [group_id], [full_name], [is_active])
SELECT
    N'load_user_' + CAST(n AS nvarchar(10)),
    N'E606E38B0D8C19B24CF0EE3808183162EA7CD63FF7912DBB22B5CAE803E890B8',
    3,
    ((n - 1) % 4) + 1,
    N'Тестовый Пользователь ' + CAST(n AS nvarchar(10)),
    1
FROM Nums;

;WITH LoadUsers AS (
    SELECT [id], ROW_NUMBER() OVER (ORDER BY [id]) AS rn
    FROM [user_account]
    WHERE [login] LIKE N'load_user_%'
)
INSERT INTO [response] ([poll_id], [user_id], [started_at], [submitted_at])
SELECT
    ((rn - 1) % 3) + 1,
    [id],
    DATEADD(MINUTE, -rn, GETDATE()),
    GETDATE()
FROM LoadUsers;

INSERT INTO [answer] ([response_id], [question_id], [option_id])
SELECT
    r.[id],
    CASE r.[poll_id] WHEN 1 THEN 1 WHEN 2 THEN 3 ELSE 4 END,
    CASE r.[poll_id] WHEN 1 THEN 1 WHEN 2 THEN 7 ELSE 10 END
FROM [response] r
INNER JOIN [user_account] u ON u.[id] = r.[user_id]
WHERE u.[login] LIKE N'load_user_%';

SET @tEnd = SYSDATETIME();
PRINT N'Время вставки 2000 пользователей, 2000 откликов и 2000 ответов (мс): ' + CAST(DATEDIFF(MILLISECOND, @tStart, @tEnd) AS nvarchar(20));

-- 2. Замер времени выполнения ключевых запросов и процедур
SET @tStart = SYSDATETIME();
SELECT * FROM dbo.vw_PollSummary;
SET @tEnd = SYSDATETIME();
PRINT N'Представление vw_PollSummary (мс): ' + CAST(DATEDIFF(MILLISECOND, @tStart, @tEnd) AS nvarchar(20));

SET @tStart = SYSDATETIME();
EXEC dbo.sp_GetPollsReportByPeriod '20260101', '20261231';
SET @tEnd = SYSDATETIME();
PRINT N'Хранимая процедура sp_GetPollsReportByPeriod (мс): ' + CAST(DATEDIFF(MILLISECOND, @tStart, @tEnd) AS nvarchar(20));

SET @tStart = SYSDATETIME();
EXEC dbo.sp_GetPollDetailedResults @PollId = 1;
SET @tEnd = SYSDATETIME();
PRINT N'Хранимая процедура sp_GetPollDetailedResults (мс): ' + CAST(DATEDIFF(MILLISECOND, @tStart, @tEnd) AS nvarchar(20));

SET @tStart = SYSDATETIME();
SELECT * FROM dbo.vw_UserActivity;
SET @tEnd = SYSDATETIME();
PRINT N'Представление vw_UserActivity (мс): ' + CAST(DATEDIFF(MILLISECOND, @tStart, @tEnd) AS nvarchar(20));

ENABLE TRIGGER [dbo].[tr_UserAccount_Audit] ON [dbo].[user_account];
ENABLE TRIGGER [dbo].[tr_Response_PreventClosedPoll] ON [dbo].[response];

-- Откатываем синтетические данные, чтобы база осталась чистой
ROLLBACK TRAN;
PRINT N'=== Нагрузочное тестирование завершено, тестовые данные откачены ===';
GO
