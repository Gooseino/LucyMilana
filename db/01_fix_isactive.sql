-- Выполнить ПОСЛЕ основного скрипта создания БД Store.
-- Колонка Users.IsActive в исходном скрипте допускает NULL; для флага активности делаем её обязательной.
USE Store;
GO
UPDATE Users SET IsActive = 1 WHERE IsActive IS NULL;
GO
ALTER TABLE Users ALTER COLUMN IsActive BIT NOT NULL;
GO
ALTER TABLE Users ADD CONSTRAINT DF_Users_IsActive DEFAULT 1 FOR IsActive;
GO
