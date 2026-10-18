-- ===================================================================
-- Курсовой проект по ПМ.11 «Разработка, администрирование и защита баз данных»
-- Студент: Корж Сергей Андреевич, группа 4ИСИП-523
-- Руководитель: Мальков Л.Д.
-- Тема: Проектирование и разработка базы данных для платформы
--       по проведению опросов и голосований
-- База данных: DB_Korzh_Polls (MS SQL Server, 3НФ, 17 таблиц)
-- ===================================================================

USE master;
GO

IF DB_ID('DB_Korzh_Polls') IS NOT NULL
BEGIN
    ALTER DATABASE DB_Korzh_Polls SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE DB_Korzh_Polls;
END
GO

CREATE DATABASE DB_Korzh_Polls COLLATE Cyrillic_General_CI_AS;
GO

USE DB_Korzh_Polls;
GO

-- ===================================================================
-- 1. СОЗДАНИЕ ТАБЛИЦ (17 ТАБЛИЦ В 3НФ) И ОГРАНИЧЕНИЙ ЦЕЛОСТНОСТИ
-- ===================================================================

-- 1.1. Справочник ролей пользователей (role)
CREATE TABLE [role] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [role_name] nvarchar(50) NOT NULL UNIQUE -- Admin, Moderator, User
);
GO

-- 1.2. Справочник учебных/рабочих групп (user_group)
CREATE TABLE [user_group] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [group_name] nvarchar(100) NOT NULL UNIQUE,
    [description] nvarchar(255) NULL,
    [created_at] datetime NOT NULL DEFAULT GETDATE()
);
GO

-- 1.3. Учетные записи пользователей (user_account)
CREATE TABLE [user_account] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [login] nvarchar(100) NOT NULL UNIQUE,
    [password_hash] nvarchar(255) NOT NULL,
    [role_id] int NOT NULL,
    [group_id] int NULL,
    [full_name] nvarchar(255) NOT NULL,
    [email] nvarchar(255) NULL,
    [phone] nvarchar(50) NULL,
    [photo] nvarchar(max) NULL,
    [is_active] bit NOT NULL DEFAULT 1,
    [created_at] datetime NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_UserAccount_Role FOREIGN KEY ([role_id]) REFERENCES [role] ([id]) ON DELETE NO ACTION,
    CONSTRAINT FK_UserAccount_Group FOREIGN KEY ([group_id]) REFERENCES [user_group] ([id]) ON DELETE NO ACTION
);
GO

-- 1.4. Справочник категорий опросов (category)
CREATE TABLE [category] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [category_name] nvarchar(255) NOT NULL UNIQUE,
    [description] nvarchar(500) NULL
);
GO

-- 1.5. Справочник статусов опроса (poll_status)
CREATE TABLE [poll_status] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [status_name] nvarchar(50) NOT NULL UNIQUE -- Черновик, Активен, Завершен, Архив
);
GO

-- 1.6. Опросы и голосования (poll)
CREATE TABLE [poll] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [user_id] int NOT NULL,
    [category_id] int NOT NULL,
    [status_id] int NOT NULL,
    [title] nvarchar(255) NOT NULL,
    [description] nvarchar(max) NULL,
    [created_at] datetime NOT NULL DEFAULT GETDATE(),
    [end_date] datetime NULL,
    [is_anonymous] bit NOT NULL DEFAULT 0,
    [max_responses] int NULL,
    CONSTRAINT CK_Poll_Dates CHECK ([end_date] IS NULL OR [end_date] >= [created_at]),
    CONSTRAINT CK_Poll_MaxResponses CHECK ([max_responses] IS NULL OR [max_responses] > 0),
    CONSTRAINT FK_Poll_User FOREIGN KEY ([user_id]) REFERENCES [user_account] ([id]) ON DELETE CASCADE,
    CONSTRAINT FK_Poll_Category FOREIGN KEY ([category_id]) REFERENCES [category] ([id]) ON DELETE CASCADE,
    CONSTRAINT FK_Poll_Status FOREIGN KEY ([status_id]) REFERENCES [poll_status] ([id]) ON DELETE NO ACTION
);
GO

-- 1.7. Целевые группы опроса (poll_target_group, связь M:N)
CREATE TABLE [poll_target_group] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [poll_id] int NOT NULL,
    [group_id] int NOT NULL,
    CONSTRAINT UQ_PollTargetGroup UNIQUE ([poll_id], [group_id]),
    CONSTRAINT FK_PollTargetGroup_Poll FOREIGN KEY ([poll_id]) REFERENCES [poll] ([id]) ON DELETE CASCADE,
    CONSTRAINT FK_PollTargetGroup_Group FOREIGN KEY ([group_id]) REFERENCES [user_group] ([id]) ON DELETE CASCADE
);
GO

-- 1.8. Справочник тегов опросов (tag)
CREATE TABLE [tag] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [tag_name] nvarchar(100) NOT NULL UNIQUE
);
GO

-- 1.9. Теги опросов (poll_tag, связь M:N)
CREATE TABLE [poll_tag] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [poll_id] int NOT NULL,
    [tag_id] int NOT NULL,
    CONSTRAINT UQ_PollTag UNIQUE ([poll_id], [tag_id]),
    CONSTRAINT FK_PollTag_Poll FOREIGN KEY ([poll_id]) REFERENCES [poll] ([id]) ON DELETE CASCADE,
    CONSTRAINT FK_PollTag_Tag FOREIGN KEY ([tag_id]) REFERENCES [tag] ([id]) ON DELETE CASCADE
);
GO

-- 1.10. Справочник типов вопросов (question_type)
CREATE TABLE [question_type] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [type_name] nvarchar(100) NOT NULL UNIQUE, -- Одиночный выбор, Множественный выбор, Текстовый ответ, Шкала оценки
    [allows_multiple] bit NOT NULL DEFAULT 0,
    [requires_options] bit NOT NULL DEFAULT 1
);
GO

-- 1.11. Вопросы опросов (question)
CREATE TABLE [question] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [poll_id] int NOT NULL,
    [question_type_id] int NOT NULL,
    [question_text] nvarchar(max) NOT NULL,
    [order_number] int NOT NULL DEFAULT 1,
    [is_required] bit NOT NULL DEFAULT 1,
    CONSTRAINT CK_Question_Order CHECK ([order_number] > 0),
    CONSTRAINT FK_Question_Poll FOREIGN KEY ([poll_id]) REFERENCES [poll] ([id]) ON DELETE CASCADE,
    CONSTRAINT FK_Question_Type FOREIGN KEY ([question_type_id]) REFERENCES [question_type] ([id]) ON DELETE NO ACTION
);
GO

-- 1.12. Варианты ответа к вопросу (question_option)
CREATE TABLE [question_option] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [question_id] int NOT NULL,
    [option_text] nvarchar(255) NOT NULL,
    [order_number] int NOT NULL DEFAULT 1,
    CONSTRAINT CK_QuestionOption_Order CHECK ([order_number] > 0),
    CONSTRAINT FK_QuestionOption_Question FOREIGN KEY ([question_id]) REFERENCES [question] ([id]) ON DELETE CASCADE
);
GO

-- 1.13. Сессии прохождения опросов (response)
CREATE TABLE [response] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [poll_id] int NOT NULL,
    [user_id] int NOT NULL,
    [started_at] datetime NOT NULL DEFAULT GETDATE(),
    [submitted_at] datetime NOT NULL DEFAULT GETDATE(),
    CONSTRAINT UQ_Response_PollUser UNIQUE ([poll_id], [user_id]),
    CONSTRAINT CK_Response_Dates CHECK ([submitted_at] >= [started_at]),
    CONSTRAINT FK_Response_Poll FOREIGN KEY ([poll_id]) REFERENCES [poll] ([id]) ON DELETE NO ACTION,
    CONSTRAINT FK_Response_User FOREIGN KEY ([user_id]) REFERENCES [user_account] ([id]) ON DELETE CASCADE
);
GO

-- 1.14. Конкретные ответы пользователей (answer)
CREATE TABLE [answer] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [response_id] int NOT NULL,
    [question_id] int NOT NULL,
    [option_id] int NULL,
    [text_answer] nvarchar(max) NULL,
    CONSTRAINT CK_Answer_Content CHECK ([option_id] IS NOT NULL OR [text_answer] IS NOT NULL),
    CONSTRAINT FK_Answer_Response FOREIGN KEY ([response_id]) REFERENCES [response] ([id]) ON DELETE CASCADE,
    CONSTRAINT FK_Answer_Question FOREIGN KEY ([question_id]) REFERENCES [question] ([id]) ON DELETE NO ACTION,
    CONSTRAINT FK_Answer_Option FOREIGN KEY ([option_id]) REFERENCES [question_option] ([id]) ON DELETE NO ACTION
);
GO

-- 1.15. Комментарии к опросам (poll_comment)
CREATE TABLE [poll_comment] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [poll_id] int NOT NULL,
    [user_id] int NOT NULL,
    [comment_text] nvarchar(1000) NOT NULL,
    [created_at] datetime NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_PollComment_Poll FOREIGN KEY ([poll_id]) REFERENCES [poll] ([id]) ON DELETE CASCADE,
    CONSTRAINT FK_PollComment_User FOREIGN KEY ([user_id]) REFERENCES [user_account] ([id]) ON DELETE NO ACTION
);
GO

-- 1.16. Справочник типов событий аудита (audit_action_type)
CREATE TABLE [audit_action_type] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [action_name] nvarchar(100) NOT NULL UNIQUE
);
GO

-- 1.17. Журнал аудита безопасности и действий (audit_log)
CREATE TABLE [audit_log] (
    [id] int IDENTITY(1,1) NOT NULL PRIMARY KEY,
    [user_id] int NULL,
    [action_type_id] int NOT NULL,
    [table_name] nvarchar(100) NULL,
    [record_id] int NULL,
    [details] nvarchar(max) NULL,
    [created_at] datetime NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_AuditLog_User FOREIGN KEY ([user_id]) REFERENCES [user_account] ([id]) ON DELETE SET NULL,
    CONSTRAINT FK_AuditLog_ActionType FOREIGN KEY ([action_type_id]) REFERENCES [audit_action_type] ([id]) ON DELETE NO ACTION
);
GO

-- ===================================================================
-- 2. НЕКЛАСТЕРНЫЕ ИНДЕКСЫ ДЛЯ УСКОРЕНИЯ ЗАПРОСОВ
-- ===================================================================

CREATE NONCLUSTERED INDEX IX_UserAccount_RoleId ON [user_account] ([role_id]);
CREATE NONCLUSTERED INDEX IX_UserAccount_GroupId ON [user_account] ([group_id]);
CREATE NONCLUSTERED INDEX IX_Poll_Status_CreatedAt ON [poll] ([status_id], [created_at] DESC);
CREATE NONCLUSTERED INDEX IX_Poll_CategoryId ON [poll] ([category_id]);
CREATE NONCLUSTERED INDEX IX_Poll_UserId ON [poll] ([user_id]);
CREATE NONCLUSTERED INDEX IX_Question_PollId ON [question] ([poll_id], [order_number]);
CREATE NONCLUSTERED INDEX IX_Response_PollId_SubmittedAt ON [response] ([poll_id], [submitted_at]);
CREATE NONCLUSTERED INDEX IX_Response_UserId ON [response] ([user_id]);
CREATE NONCLUSTERED INDEX IX_Answer_ResponseId ON [answer] ([response_id]);
CREATE NONCLUSTERED INDEX IX_Answer_QuestionId ON [answer] ([question_id]);
CREATE NONCLUSTERED INDEX IX_Answer_OptionId ON [answer] ([option_id]);
CREATE NONCLUSTERED INDEX IX_AuditLog_CreatedAt ON [audit_log] ([created_at] DESC);
CREATE NONCLUSTERED INDEX IX_AuditLog_ActionTypeId ON [audit_log] ([action_type_id]);
GO

-- ===================================================================
-- 3. ПРЕДСТАВЛЕНИЯ (VIEWS)
-- ===================================================================

-- 3.1. Сводка по опросам
CREATE VIEW [dbo].[vw_PollSummary]
AS
SELECT
    p.[id] AS [PollId],
    p.[title] AS [Title],
    c.[category_name] AS [CategoryName],
    u.[full_name] AS [AuthorName],
    ps.[status_name] AS [StatusName],
    p.[is_anonymous] AS [IsAnonymous],
    p.[created_at] AS [CreatedAt],
    p.[end_date] AS [EndDate],
    (SELECT COUNT(*) FROM [question] q WHERE q.[poll_id] = p.[id]) AS [QuestionsCount],
    (SELECT COUNT(*) FROM [response] r WHERE r.[poll_id] = p.[id]) AS [ResponsesCount],
    (SELECT COUNT(*) FROM [poll_comment] pc WHERE pc.[poll_id] = p.[id]) AS [CommentsCount]
FROM [poll] p
INNER JOIN [category] c ON c.[id] = p.[category_id]
INNER JOIN [user_account] u ON u.[id] = p.[user_id]
INNER JOIN [poll_status] ps ON ps.[id] = p.[status_id];
GO

-- 3.2. Статистика голосов по вариантам ответа
CREATE VIEW [dbo].[vw_QuestionOptionStats]
AS
SELECT
    p.[id] AS [PollId],
    p.[title] AS [PollTitle],
    q.[id] AS [QuestionId],
    q.[question_text] AS [QuestionText],
    qt.[type_name] AS [QuestionType],
    qo.[id] AS [OptionId],
    qo.[option_text] AS [OptionText],
    COUNT(a.[id]) AS [VotesCount]
FROM [question] q
INNER JOIN [poll] p ON p.[id] = q.[poll_id]
INNER JOIN [question_type] qt ON qt.[id] = q.[question_type_id]
INNER JOIN [question_option] qo ON qo.[question_id] = q.[id]
LEFT JOIN [answer] a ON a.[option_id] = qo.[id]
GROUP BY p.[id], p.[title], q.[id], q.[question_text], qt.[type_name], qo.[id], qo.[option_text];
GO

-- 3.3. Активность пользователей
CREATE VIEW [dbo].[vw_UserActivity]
AS
SELECT
    u.[id] AS [UserId],
    u.[login] AS [Login],
    u.[full_name] AS [FullName],
    r.[role_name] AS [RoleName],
    ISNULL(ug.[group_name], N'Без группы') AS [GroupName],
    (SELECT COUNT(*) FROM [poll] p WHERE p.[user_id] = u.[id]) AS [PollsCreated],
    (SELECT COUNT(*) FROM [response] res WHERE res.[user_id] = u.[id]) AS [PollsParticipated],
    (SELECT COUNT(*) FROM [poll_comment] pc WHERE pc.[user_id] = u.[id]) AS [CommentsCount]
FROM [user_account] u
INNER JOIN [role] r ON r.[id] = u.[role_id]
LEFT JOIN [user_group] ug ON ug.[id] = u.[group_id];
GO

-- 3.4. Журнал аудита безопасности
CREATE VIEW [dbo].[vw_AuditSecurityOverview]
AS
SELECT
    al.[id] AS [AuditId],
    al.[created_at] AS [CreatedAt],
    ISNULL(u.[login], N'Система') AS [UserLogin],
    ISNULL(u.[full_name], N'Системное событие') AS [UserFullName],
    aat.[action_name] AS [ActionName],
    al.[table_name] AS [TableName],
    al.[record_id] AS [RecordId],
    al.[details] AS [Details]
FROM [audit_log] al
INNER JOIN [audit_action_type] aat ON aat.[id] = al.[action_type_id]
LEFT JOIN [user_account] u ON u.[id] = al.[user_id];
GO

-- ===================================================================
-- 4. ХРАНИМЫЕ ПРОЦЕДУРЫ (STORED PROCEDURES)
-- ===================================================================

-- 4.1. Отчет по опросам и откликам за выбранный период
CREATE PROCEDURE [dbo].[sp_GetPollsReportByPeriod]
    @DateFrom datetime,
    @DateTo datetime
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.[id] AS [PollId],
        p.[title] AS [Title],
        c.[category_name] AS [CategoryName],
        u.[full_name] AS [AuthorName],
        ps.[status_name] AS [StatusName],
        p.[created_at] AS [CreatedAt],
        COUNT(DISTINCT r.[id]) AS [ResponsesInPeriod],
        COUNT(a.[id]) AS [AnswersInPeriod]
    FROM [poll] p
    INNER JOIN [category] c ON c.[id] = p.[category_id]
    INNER JOIN [user_account] u ON u.[id] = p.[user_id]
    INNER JOIN [poll_status] ps ON ps.[id] = p.[status_id]
    LEFT JOIN [response] r ON r.[poll_id] = p.[id]
        AND r.[submitted_at] >= @DateFrom
        AND r.[submitted_at] <= @DateTo
    LEFT JOIN [answer] a ON a.[response_id] = r.[id]
    WHERE p.[created_at] <= @DateTo
    GROUP BY p.[id], p.[title], c.[category_name], u.[full_name], ps.[status_name], p.[created_at]
    ORDER BY [ResponsesInPeriod] DESC, p.[created_at] DESC;
END;
GO

-- 4.2. Детальные результаты конкретного опроса
CREATE PROCEDURE [dbo].[sp_GetPollDetailedResults]
    @PollId int
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        q.[order_number] AS [QuestionOrder],
        q.[id] AS [QuestionId],
        q.[question_text] AS [QuestionText],
        qt.[type_name] AS [QuestionType],
        qo.[id] AS [OptionId],
        qo.[option_text] AS [OptionText],
        COUNT(a.[id]) AS [VotesCount]
    FROM [question] q
    INNER JOIN [question_type] qt ON qt.[id] = q.[question_type_id]
    LEFT JOIN [question_option] qo ON qo.[question_id] = q.[id]
    LEFT JOIN [answer] a ON a.[option_id] = qo.[id]
    WHERE q.[poll_id] = @PollId
    GROUP BY q.[order_number], q.[id], q.[question_text], qt.[type_name], qo.[id], qo.[option_text], qo.[order_number]
    ORDER BY q.[order_number], qo.[order_number];
END;
GO

-- 4.3. Регистрация события безопасности в журнале аудита
CREATE PROCEDURE [dbo].[sp_LogSecurityEvent]
    @UserId int = NULL,
    @ActionName nvarchar(100),
    @TableName nvarchar(100) = NULL,
    @RecordId int = NULL,
    @Details nvarchar(max) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ActionTypeId int;
    SELECT @ActionTypeId = [id] FROM [audit_action_type] WHERE [action_name] = @ActionName;

    IF @ActionTypeId IS NULL
    BEGIN
        INSERT INTO [audit_action_type] ([action_name]) VALUES (@ActionName);
        SET @ActionTypeId = SCOPE_IDENTITY();
    END

    INSERT INTO [audit_log] ([user_id], [action_type_id], [table_name], [record_id], [details])
    VALUES (@UserId, @ActionTypeId, @TableName, @RecordId, @Details);
END;
GO

-- 4.4. Автоматическое закрытие просроченных опросов
CREATE PROCEDURE [dbo].[sp_CloseExpiredPolls]
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @ActiveStatusId int = (SELECT [id] FROM [poll_status] WHERE [status_name] = N'Активен');
    DECLARE @ClosedStatusId int = (SELECT [id] FROM [poll_status] WHERE [status_name] = N'Завершен');

    IF @ActiveStatusId IS NOT NULL AND @ClosedStatusId IS NOT NULL
    BEGIN
        UPDATE [poll]
        SET [status_id] = @ClosedStatusId
        WHERE [status_id] = @ActiveStatusId
          AND [end_date] IS NOT NULL
          AND [end_date] < GETDATE();
    END
END;
GO

-- ===================================================================
-- 5. ТРИГГЕРЫ (TRIGGERS)
-- ===================================================================

-- 5.1. Триггер аудита операций с опросами
CREATE TRIGGER [dbo].[tr_Poll_Audit]
ON [dbo].[poll]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        DECLARE @CreateActionId int = (SELECT [id] FROM [audit_action_type] WHERE [action_name] = N'СОЗДАНИЕ_ОПРОСА');
        INSERT INTO [audit_log] ([user_id], [action_type_id], [table_name], [record_id], [details])
        SELECT i.[user_id], @CreateActionId, N'poll', i.[id], N'Создан опрос: ' + i.[title]
        FROM inserted i;
    END
    ELSE IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        DECLARE @UpdateActionId int = (SELECT [id] FROM [audit_action_type] WHERE [action_name] = N'ИЗМЕНЕНИЕ_ОПРОСА');
        INSERT INTO [audit_log] ([user_id], [action_type_id], [table_name], [record_id], [details])
        SELECT i.[user_id], @UpdateActionId, N'poll', i.[id],
               N'Опрос «' + i.[title] + N'» обновлён. Статус: ' + ps_old.[status_name] + N' -> ' + ps_new.[status_name]
        FROM inserted i
        INNER JOIN deleted d ON d.[id] = i.[id]
        INNER JOIN [poll_status] ps_old ON ps_old.[id] = d.[status_id]
        INNER JOIN [poll_status] ps_new ON ps_new.[id] = i.[status_id];
    END
    ELSE IF EXISTS (SELECT 1 FROM deleted) AND NOT EXISTS (SELECT 1 FROM inserted)
    BEGIN
        DECLARE @DeleteActionId int = (SELECT [id] FROM [audit_action_type] WHERE [action_name] = N'УДАЛЕНИЕ_ОПРОСА');
        INSERT INTO [audit_log] ([user_id], [action_type_id], [table_name], [record_id], [details])
        SELECT NULL, @DeleteActionId, N'poll', d.[id], N'Удалён опрос: ' + d.[title]
        FROM deleted d;
    END
END;
GO

-- 5.2. Триггер аудита создания и изменения учетных записей
CREATE TRIGGER [dbo].[tr_UserAccount_Audit]
ON [dbo].[user_account]
AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1 FROM inserted) AND NOT EXISTS (SELECT 1 FROM deleted)
    BEGIN
        DECLARE @RegActionId int = (SELECT [id] FROM [audit_action_type] WHERE [action_name] = N'РЕГИСТРАЦИЯ_ПОЛЬЗОВАТЕЛЯ');
        INSERT INTO [audit_log] ([user_id], [action_type_id], [table_name], [record_id], [details])
        SELECT i.[id], @RegActionId, N'user_account', i.[id],
               N'Создана учетная запись: ' + i.[login] + N' (роль: ' + r.[role_name] + N')'
        FROM inserted i
        INNER JOIN [role] r ON r.[id] = i.[role_id];
    END
    ELSE IF EXISTS (SELECT 1 FROM inserted) AND EXISTS (SELECT 1 FROM deleted)
    BEGIN
        DECLARE @UpdActionId int = (SELECT [id] FROM [audit_action_type] WHERE [action_name] = N'ИЗМЕНЕНИЕ_ПРОФИЛЯ');
        INSERT INTO [audit_log] ([user_id], [action_type_id], [table_name], [record_id], [details])
        SELECT i.[id], @UpdActionId, N'user_account', i.[id],
               CASE
                   WHEN i.[password_hash] <> d.[password_hash] THEN N'Изменен пароль учетной записи: ' + i.[login]
                   WHEN i.[role_id] <> d.[role_id] THEN N'Изменена роль: ' + r_old.[role_name] + N' -> ' + r_new.[role_name]
                   ELSE N'Обновлены данные профиля: ' + i.[login]
               END
        FROM inserted i
        INNER JOIN deleted d ON d.[id] = i.[id]
        INNER JOIN [role] r_old ON r_old.[id] = d.[role_id]
        INNER JOIN [role] r_new ON r_new.[id] = i.[role_id];
    END
END;
GO

-- 5.3. Триггер контроля целостности: запрет голосования в неактивном опросе
CREATE TRIGGER [dbo].[tr_Response_PreventClosedPoll]
ON [dbo].[response]
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (
        SELECT 1
        FROM inserted i
        INNER JOIN [poll] p ON p.[id] = i.[poll_id]
        INNER JOIN [poll_status] ps ON ps.[id] = p.[status_id]
        WHERE ps.[status_name] <> N'Активен'
           OR (p.[end_date] IS NOT NULL AND p.[end_date] < GETDATE())
    )
    BEGIN
        RAISERROR(N'Голосование невозможно: опрос неактивен или срок его проведения истек.', 16, 1);
        ROLLBACK TRANSACTION;
    END
END;
GO

-- ===================================================================
-- 6. РАЗГРАНИЧЕНИЕ ПРАВ ДОСТУПА НА УРОВНЕ БД (РОЛИ MS SQL SERVER)
-- ===================================================================

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'db_poll_admin' AND type = 'R')
    CREATE ROLE [db_poll_admin];
GO

IF NOT EXISTS (SELECT 1 FROM sys.database_principals WHERE name = N'db_poll_user' AND type = 'R')
    CREATE ROLE [db_poll_user];
GO

GRANT CONTROL ON SCHEMA::[dbo] TO [db_poll_admin];
GRANT SELECT ON [dbo].[vw_PollSummary] TO [db_poll_user];
GRANT SELECT ON [dbo].[vw_QuestionOptionStats] TO [db_poll_user];
GRANT SELECT ON [dbo].[poll] TO [db_poll_user];
GRANT SELECT ON [dbo].[poll_status] TO [db_poll_user];
GRANT SELECT ON [dbo].[category] TO [db_poll_user];
GRANT SELECT ON [dbo].[question] TO [db_poll_user];
GRANT SELECT ON [dbo].[question_type] TO [db_poll_user];
GRANT SELECT ON [dbo].[question_option] TO [db_poll_user];
GRANT SELECT, INSERT ON [dbo].[response] TO [db_poll_user];
GRANT SELECT, INSERT ON [dbo].[answer] TO [db_poll_user];
GRANT SELECT, INSERT ON [dbo].[poll_comment] TO [db_poll_user];
GRANT EXECUTE ON [dbo].[sp_GetPollDetailedResults] TO [db_poll_user];
GRANT EXECUTE ON [dbo].[sp_LogSecurityEvent] TO [db_poll_user];
GO

-- ===================================================================
-- 7. НАПОЛНЕНИЕ СПРАВОЧНИКОВ И ТЕСТОВЫМИ ДАННЫМИ
-- ===================================================================

-- 7.1. Справочник ролей
INSERT INTO [role] ([role_name])
VALUES (N'Admin'), (N'Moderator'), (N'User');
GO

-- 7.2. Справочник статусов опроса
INSERT INTO [poll_status] ([status_name])
VALUES (N'Черновик'), (N'Активен'), (N'Завершен'), (N'Архив');
GO

-- 7.3. Справочник типов вопросов
INSERT INTO [question_type] ([type_name], [allows_multiple], [requires_options])
VALUES
(N'Одиночный выбор', 0, 1),
(N'Множественный выбор', 1, 1),
(N'Текстовый ответ', 0, 0),
(N'Шкала оценки (1-5)', 0, 1);
GO

-- 7.4. Справочник типов событий аудита
INSERT INTO [audit_action_type] ([action_name])
VALUES
(N'УСПЕШНЫЙ_ВХОД'),
(N'НЕУДАЧНЫЙ_ВХОД'),
(N'РЕГИСТРАЦИЯ_ПОЛЬЗОВАТЕЛЯ'),
(N'ИЗМЕНЕНИЕ_ПРОФИЛЯ'),
(N'СОЗДАНИЕ_ОПРОСА'),
(N'ИЗМЕНЕНИЕ_ОПРОСА'),
(N'УДАЛЕНИЕ_ОПРОСА'),
(N'ПРОХОЖДЕНИЕ_ОПРОСА');
GO

-- 7.5. Группы пользователей
INSERT INTO [user_group] ([group_name], [description])
VALUES
(N'4ИСИП-523', N'Студенческая группа специальности 09.02.07'),
(N'4ИСИП-522', N'Студенческая группа специальности 09.02.07'),
(N'Преподаватели', N'Преподавательский состав ПЦК ИСиП'),
(N'Администрация', N'Руководство колледжа и кураторы');
GO

-- 7.6. Пользователи (SHA-256 хеши паролей: admin123 / user123)
INSERT INTO [user_account] ([login], [password_hash], [role_id], [group_id], [full_name], [email], [phone], [photo], [is_active])
VALUES
(N'admin', CONVERT(nvarchar(64), HASHBYTES('SHA2_256', 'admin123'), 2), 1, 1, N'Корж Сергей Андреевич', N'korzh@edu.fa.ru', N'+7 (999) 111-22-33', N'/res/admin.png', 1),
(N'ivanov', CONVERT(nvarchar(64), HASHBYTES('SHA2_256', 'user123'), 2), 3, 1, N'Иванов Иван Иванович', N'ivanov@fa.ru', N'+7 (999) 222-33-44', N'/res/user1.png', 1),
(N'smirnova', CONVERT(nvarchar(64), HASHBYTES('SHA2_256', 'user123'), 2), 3, 2, N'Смирнова Анна Павловна', N'smirnova@fa.ru', N'+7 (999) 333-44-55', N'/res/user2.png', 1),
(N'kuznetsov', CONVERT(nvarchar(64), HASHBYTES('SHA2_256', 'user123'), 2), 3, 2, N'Кузнецов Артем Дмитриевич', N'kuznetsov@fa.ru', N'+7 (999) 444-55-66', NULL, 1),
(N'malkov', CONVERT(nvarchar(64), HASHBYTES('SHA2_256', 'user123'), 2), 2, 3, N'Мальков Лев Денисович', N'malkov@fa.ru', N'+7 (999) 555-66-77', NULL, 1);
GO

-- 7.7. Категории
INSERT INTO [category] ([category_name], [description])
VALUES
(N'Студенческая жизнь и колледж', N'Вопросы организации учебного процесса и досуга'),
(N'Информационные технологии', N'Технологические опросы и выбор стека разработки'),
(N'Спорт и здоровый образ жизни', N'Спортивные секции и мероприятия'),
(N'Культура и мероприятия', N'Праздники, конкурсы и внеучебная деятельность'),
(N'Оценка качества сервисов', N'Мониторинг качества цифровых и бытовых сервисов');
GO

-- 7.8. Теги
INSERT INTO [tag] ([tag_name])
VALUES (N'Учебный процесс'), (N'IT'), (N'Колледж'), (N'Спорт'), (N'Анонимно'), (N'Важное');
GO

-- 7.9. Опросы (status_id: 2 = Активен, 3 = Завершен)
INSERT INTO [poll] ([user_id], [category_id], [status_id], [title], [description], [created_at], [end_date], [is_anonymous], [max_responses])
VALUES
(1, 1, 2, N'Оценка организации учебной практики', N'Опрос направлен на выявление пожеланий студентов по проведению УП.', '2026-10-01T10:00:00', '2026-12-31T23:59:59', 0, 200),
(1, 2, 2, N'Выбор стека веб-разработки 2026', N'Голосование за приоритетные технологии для изучения.', '2026-10-03T12:30:00', '2026-12-31T23:59:59', 0, NULL),
(2, 3, 2, N'Спортивные секции колледжа', N'Какие виды спорта вы хотите видеть в расписании?', '2026-10-05T14:15:00', '2026-12-31T23:59:59', 0, NULL),
(2, 1, 2, N'Качество питания в столовой', N'Мониторинг качества обслуживания.', '2026-10-06T11:00:00', '2026-12-31T23:59:59', 1, NULL),
(3, 4, 3, N'Тематика новогоднего студенческого вечера', N'Выбираем концепцию праздника.', '2026-10-08T16:20:00', '2026-11-25T23:59:59', 0, NULL),
(3, 5, 2, N'Удобство личного кабинета студента', N'Оценка обновленного интерфейса портала.', '2026-10-10T09:40:00', '2026-12-31T23:59:59', 0, NULL);
GO

-- 7.10. Целевые группы опросов
INSERT INTO [poll_target_group] ([poll_id], [group_id])
VALUES (1, 1), (1, 2), (2, 1), (2, 3), (6, 1), (6, 2);
GO

-- 7.11. Теги опросов
INSERT INTO [poll_tag] ([poll_id], [tag_id])
VALUES (1, 1), (1, 3), (2, 2), (3, 4), (4, 5), (6, 2), (6, 6);
GO

-- 7.12. Вопросы (question_type_id: 1=Одиночный, 2=Множественный, 3=Текстовый)
INSERT INTO [question] ([poll_id], [question_type_id], [question_text], [order_number], [is_required])
VALUES
(1, 1, N'Насколько понятны требования методических рекомендаций?', 1, 1),
(1, 2, N'Какие разделы вызывают наибольшие трудности?', 2, 0),
(2, 1, N'Какой фреймворк вы предпочитаете для Frontend?', 1, 1),
(3, 1, N'Какую секцию вы бы посещали регулярнее?', 1, 1),
(4, 1, N'Оцените ассортимент и свежесть блюд в столовой', 1, 1),
(6, 3, N'Что стоит улучшить в личном кабинете студента?', 1, 1);
GO

-- 7.13. Варианты ответов
INSERT INTO [question_option] ([question_id], [option_text], [order_number])
VALUES
(1, N'Полностью понятны', 1),
(1, N'Есть некоторые вопросы', 2),
(1, N'Требуется подробная консультация', 3),
(2, N'Проектирование ER-диаграммы', 1),
(2, N'Написание триггеров и процедур', 2),
(2, N'Оформление по ГОСТ', 3),
(3, N'React / Next.js', 1),
(3, N'Vue.js / Nuxt', 2),
(3, N'WPF / Desktop C#', 3),
(4, N'Волейбол', 1),
(4, N'Баскетбол', 2),
(4, N'Настольный теннис', 3),
(5, N'Отлично', 1),
(5, N'Хорошо', 2),
(5, N'Удовлетворительно', 3);
GO

-- 7.14. Отклики
INSERT INTO [response] ([poll_id], [user_id], [started_at], [submitted_at])
VALUES
(1, 2, '2026-10-02T10:58:00', '2026-10-02T11:00:00'),
(1, 3, '2026-10-02T11:57:00', '2026-10-02T12:00:00'),
(2, 2, '2026-10-04T15:28:00', '2026-10-04T15:30:00'),
(2, 3, '2026-10-04T16:43:00', '2026-10-04T16:45:00'),
(3, 3, '2026-10-07T10:08:00', '2026-10-07T10:10:00'),
(4, 4, '2026-10-08T13:18:00', '2026-10-08T13:20:00'),
(6, 2, '2026-10-12T10:02:00', '2026-10-12T10:05:00');
GO

-- 7.15. Ответы
INSERT INTO [answer] ([response_id], [question_id], [option_id], [text_answer])
VALUES
(1, 1, 1, NULL),
(2, 1, 2, NULL),
(3, 3, 9, NULL),
(4, 3, 7, NULL),
(5, 4, 10, NULL),
(6, 5, 13, NULL),
(7, 6, NULL, N'Добавить темную тему и быстрый просмотр расписания');
GO

-- 7.16. Комментарии к опросам
INSERT INTO [poll_comment] ([poll_id], [user_id], [comment_text], [created_at])
VALUES
(1, 2, N'Очень полезный опрос, хотелось бы больше примеров оформления.', '2026-10-02T11:05:00'),
(2, 3, N'Было бы здорово рассмотреть и ASP.NET Core.', '2026-10-04T16:50:00');
GO
