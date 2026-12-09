CREATE TABLE [AspNetRoles] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [AuditLogs] (
    [Id] uniqueidentifier NOT NULL,
    [ActorId] nvarchar(450) NOT NULL,
    [Operation] nvarchar(80) NOT NULL,
    [Entity] nvarchar(80) NOT NULL,
    [RecordId] nvarchar(450) NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Categories] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(160) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [UpdatedAt] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [Departments] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(160) NOT NULL,
    [Description] nvarchar(2000) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [UpdatedAt] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_Departments] PRIMARY KEY ([Id])
);
GO


CREATE TABLE [AspNetRoleClaims] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Assets] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(160) NOT NULL,
    [Code] nvarchar(60) NOT NULL,
    [SerialNumber] nvarchar(100) NULL,
    [Description] nvarchar(2000) NULL,
    [Manufacturer] nvarchar(100) NOT NULL,
    [Model] nvarchar(100) NOT NULL,
    [AcquiredOn] date NOT NULL,
    [AcquisitionCost] decimal(18,2) NOT NULL,
    [CategoryId] uniqueidentifier NOT NULL,
    [DepartmentId] uniqueidentifier NOT NULL,
    [Status] int NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [UpdatedAt] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_Assets] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Assets_Cost] CHECK ([AcquisitionCost] >= 0),
    CONSTRAINT [CK_Assets_Status] CHECK ([Status] IN (0,1,2,3)),
    CONSTRAINT [FK_Assets_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Assets_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Employees] (
    [Id] uniqueidentifier NOT NULL,
    [Name] nvarchar(160) NOT NULL,
    [Email] nvarchar(254) NOT NULL,
    [Registration] nvarchar(50) NOT NULL,
    [JobTitle] nvarchar(160) NOT NULL,
    [DepartmentId] uniqueidentifier NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [UpdatedAt] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_Employees] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Employees_Departments_DepartmentId] FOREIGN KEY ([DepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Maintenances] (
    [Id] uniqueidentifier NOT NULL,
    [AssetId] uniqueidentifier NOT NULL,
    [Problem] nvarchar(2000) NOT NULL,
    [Technician] nvarchar(160) NOT NULL,
    [Type] int NOT NULL,
    [Status] int NOT NULL,
    [FinishedAt] datetimeoffset NULL,
    [Cost] decimal(18,2) NOT NULL,
    [Notes] nvarchar(2000) NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [UpdatedAt] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_Maintenances] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Maintenances_Cost] CHECK ([Cost] >= 0),
    CONSTRAINT [CK_Maintenances_Dates] CHECK (([Status] = 0 AND [FinishedAt] IS NULL) OR ([Status] IN (1,2) AND [FinishedAt] IS NOT NULL AND [FinishedAt] >= [CreatedAt])),
    CONSTRAINT [CK_Maintenances_Type] CHECK ([Type] IN (0,1)),
    CONSTRAINT [FK_Maintenances_Assets_AssetId] FOREIGN KEY ([AssetId]) REFERENCES [Assets] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AspNetUsers] (
    [Id] nvarchar(450) NOT NULL,
    [Name] nvarchar(160) NOT NULL,
    [IsActive] bit NOT NULL,
    [EmployeeId] uniqueidentifier NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUsers_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Assignments] (
    [Id] uniqueidentifier NOT NULL,
    [AssetId] uniqueidentifier NOT NULL,
    [EmployeeId] uniqueidentifier NOT NULL,
    [ReturnedAt] datetimeoffset NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    [UpdatedAt] datetimeoffset NOT NULL,
    [Version] rowversion NOT NULL,
    CONSTRAINT [PK_Assignments] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_Assignments_Dates] CHECK ([ReturnedAt] IS NULL OR [ReturnedAt] >= [CreatedAt]),
    CONSTRAINT [FK_Assignments_Assets_AssetId] FOREIGN KEY ([AssetId]) REFERENCES [Assets] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Assignments_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AspNetUserClaims] (
    [Id] int NOT NULL IDENTITY,
    [UserId] nvarchar(450) NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AspNetUserLogins] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AspNetUserRoles] (
    [UserId] nvarchar(450) NOT NULL,
    [RoleId] nvarchar(450) NOT NULL,
    CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [AspNetUserTokens] (
    [UserId] nvarchar(450) NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION
);
GO


CREATE TABLE [Movements] (
    [Id] uniqueidentifier NOT NULL,
    [AssetId] uniqueidentifier NOT NULL,
    [Type] int NOT NULL,
    [ActorId] nvarchar(450) NOT NULL,
    [Notes] nvarchar(2000) NULL,
    [EmployeeId] uniqueidentifier NULL,
    [FromDepartmentId] uniqueidentifier NULL,
    [ToDepartmentId] uniqueidentifier NOT NULL,
    [CreatedAt] datetimeoffset NOT NULL,
    CONSTRAINT [PK_Movements] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Movements_AspNetUsers_ActorId] FOREIGN KEY ([ActorId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Movements_Assets_AssetId] FOREIGN KEY ([AssetId]) REFERENCES [Assets] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Movements_Departments_FromDepartmentId] FOREIGN KEY ([FromDepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Movements_Departments_ToDepartmentId] FOREIGN KEY ([ToDepartmentId]) REFERENCES [Departments] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Movements_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION
);
GO


CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
GO


CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
GO


CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
GO


CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
GO


CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
GO


CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
GO


CREATE UNIQUE INDEX [IX_AspNetUsers_Email] ON [AspNetUsers] ([Email]) WHERE [Email] IS NOT NULL;
GO


CREATE UNIQUE INDEX [IX_AspNetUsers_EmployeeId] ON [AspNetUsers] ([EmployeeId]) WHERE [EmployeeId] IS NOT NULL;
GO


CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
GO


CREATE INDEX [IX_Assets_CategoryId] ON [Assets] ([CategoryId]);
GO


CREATE UNIQUE INDEX [IX_Assets_Code] ON [Assets] ([Code]);
GO


CREATE INDEX [IX_Assets_DepartmentId] ON [Assets] ([DepartmentId]);
GO


CREATE UNIQUE INDEX [IX_Assets_SerialNumber] ON [Assets] ([SerialNumber]) WHERE [SerialNumber] IS NOT NULL;
GO


CREATE INDEX [IX_Assets_Status_CategoryId_DepartmentId] ON [Assets] ([Status], [CategoryId], [DepartmentId]);
GO


CREATE UNIQUE INDEX [IX_Assignments_AssetId] ON [Assignments] ([AssetId]) WHERE [ReturnedAt] IS NULL;
GO


CREATE INDEX [IX_Assignments_EmployeeId] ON [Assignments] ([EmployeeId]);
GO


CREATE INDEX [IX_AuditLogs_CreatedAt_Id] ON [AuditLogs] ([CreatedAt], [Id]);
GO


CREATE UNIQUE INDEX [IX_Categories_Name] ON [Categories] ([Name]);
GO


CREATE UNIQUE INDEX [IX_Departments_Name] ON [Departments] ([Name]);
GO


CREATE INDEX [IX_Employees_DepartmentId] ON [Employees] ([DepartmentId]);
GO


CREATE UNIQUE INDEX [IX_Employees_Email] ON [Employees] ([Email]);
GO


CREATE UNIQUE INDEX [IX_Employees_Registration] ON [Employees] ([Registration]);
GO


CREATE UNIQUE INDEX [IX_Maintenances_AssetId] ON [Maintenances] ([AssetId]) WHERE [Status] = 0;
GO


CREATE INDEX [IX_Movements_ActorId] ON [Movements] ([ActorId]);
GO


CREATE INDEX [IX_Movements_AssetId] ON [Movements] ([AssetId]);
GO


CREATE INDEX [IX_Movements_CreatedAt_Id] ON [Movements] ([CreatedAt], [Id]);
GO


CREATE INDEX [IX_Movements_EmployeeId] ON [Movements] ([EmployeeId]);
GO


CREATE INDEX [IX_Movements_FromDepartmentId] ON [Movements] ([FromDepartmentId]);
GO


CREATE INDEX [IX_Movements_ToDepartmentId] ON [Movements] ([ToDepartmentId]);
GO


