SET NOCOUNT ON;
SET XACT_ABORT OFF;
DECLARE @department uniqueidentifier = NEWID(), @category uniqueidentifier = NEWID(), @employee uniqueidentifier = NEWID(), @asset uniqueidentifier = NEWID(), @now datetimeoffset = SYSUTCDATETIME();
INSERT Departments (Id, Name, IsActive, CreatedAt, UpdatedAt) VALUES (@department, N'TI', 1, @now, @now);
INSERT Categories (Id, Name, IsActive, CreatedAt, UpdatedAt) VALUES (@category, N'Notebook', 1, @now, @now);
INSERT Employees (Id, Name, Email, Registration, JobTitle, DepartmentId, IsActive, CreatedAt, UpdatedAt)
VALUES (@employee, N'Pessoa', N'pessoa@empresa.test', N'001', N'Analista', @department, 1, @now, @now);
INSERT Assets (Id, Name, Code, SerialNumber, Manufacturer, Model, AcquiredOn, AcquisitionCost, CategoryId, DepartmentId, Status, CreatedAt, UpdatedAt)
VALUES (@asset, N'Notebook', N'PAT-01', N'SERIAL-01', N'Dell', N'Latitude', CAST(@now AS date), 100, @category, @department, 0, @now, @now);

BEGIN TRY
    INSERT Assets (Id, Name, Code, Manufacturer, Model, AcquiredOn, AcquisitionCost, CategoryId, DepartmentId, Status, CreatedAt, UpdatedAt)
    VALUES (NEWID(), N'Duplicate', N'PAT-01', N'Dell', N'Latitude', CAST(@now AS date), 1, @category, @department, 0, @now, @now);
    THROW 51001, 'Duplicate asset code accepted', 1;
END TRY BEGIN CATCH IF ERROR_NUMBER() NOT IN (2601, 2627) THROW; END CATCH;
BEGIN TRY
    INSERT Assets (Id, Name, Code, SerialNumber, Manufacturer, Model, AcquiredOn, AcquisitionCost, CategoryId, DepartmentId, Status, CreatedAt, UpdatedAt)
    VALUES (NEWID(), N'Duplicate serial', N'PAT-02', N'SERIAL-01', N'Dell', N'Latitude', CAST(@now AS date), 1, @category, @department, 0, @now, @now);
    THROW 51002, 'Duplicate serial accepted', 1;
END TRY BEGIN CATCH IF ERROR_NUMBER() NOT IN (2601, 2627) THROW; END CATCH;
BEGIN TRY
    UPDATE Assets SET AcquisitionCost = -1 WHERE Id = @asset;
    THROW 51003, 'Negative asset value accepted', 1;
END TRY BEGIN CATCH IF ERROR_NUMBER() != 547 THROW; END CATCH;

INSERT Assignments (Id, AssetId, EmployeeId, CreatedAt, UpdatedAt) VALUES (NEWID(), @asset, @employee, @now, @now);
BEGIN TRY
    INSERT Assignments (Id, AssetId, EmployeeId, CreatedAt, UpdatedAt) VALUES (NEWID(), @asset, @employee, @now, @now);
    THROW 51004, 'Second active assignment accepted', 1;
END TRY BEGIN CATCH IF ERROR_NUMBER() NOT IN (2601, 2627) THROW; END CATCH;
UPDATE Assignments SET ReturnedAt = @now WHERE AssetId = @asset;
INSERT Assignments (Id, AssetId, EmployeeId, CreatedAt, UpdatedAt) VALUES (NEWID(), @asset, @employee, @now, @now);

INSERT Maintenances (Id, AssetId, Problem, Technician, Type, Status, Cost, CreatedAt, UpdatedAt)
VALUES (NEWID(), @asset, N'Defeito', N'Técnico', 0, 0, 0, @now, @now);
BEGIN TRY
    INSERT Maintenances (Id, AssetId, Problem, Technician, Type, Status, Cost, CreatedAt, UpdatedAt)
    VALUES (NEWID(), @asset, N'Outro defeito', N'Técnico', 0, 0, 0, @now, @now);
    THROW 51005, 'Second open maintenance accepted', 1;
END TRY BEGIN CATCH IF ERROR_NUMBER() NOT IN (2601, 2627) THROW; END CATCH;
BEGIN TRY
    UPDATE Maintenances SET Status = 1, FinishedAt = DATEADD(day, -1, CreatedAt) WHERE AssetId = @asset;
    THROW 51006, 'Invalid completion date accepted', 1;
END TRY BEGIN CATCH IF ERROR_NUMBER() != 547 THROW; END CATCH;
BEGIN TRY
    UPDATE Maintenances SET Status = 1, FinishedAt = NULL WHERE AssetId = @asset;
    THROW 51007, 'Missing completion date accepted', 1;
END TRY BEGIN CATCH IF ERROR_NUMBER() != 547 THROW; END CATCH;
BEGIN TRY
    UPDATE Maintenances SET Cost = -1 WHERE AssetId = @asset;
    THROW 51008, 'Negative maintenance cost accepted', 1;
END TRY BEGIN CATCH IF ERROR_NUMBER() != 547 THROW; END CATCH;
BEGIN TRY
    DELETE Departments WHERE Id = @department;
    THROW 51009, 'Related department deleted', 1;
END TRY BEGIN CATCH IF ERROR_NUMBER() != 547 THROW; END CATCH;
DECLARE @version binary(8) = (SELECT Version FROM Assets WHERE Id = @asset);
UPDATE Assets SET Name = N'Updated' WHERE Id = @asset AND Version = @version;
IF @@ROWCOUNT != 1 THROW 51010, 'Expected update failed', 1;
UPDATE Assets SET Name = N'Lost update' WHERE Id = @asset AND Version = @version;
IF @@ROWCOUNT != 0 THROW 51011, 'Stale rowversion accepted', 1;
PRINT 'PASS: unique code/serial, active assignment/open maintenance, money/date checks, restrictive relationships, rowversion.';
