/*
======================================================================
  CSDL_LangNghe - DATABASE SCHEMA SCRIPT (schema-only)
  Generated: 2026-11-29 07:31:16 UTC
  Database: CSDL_LangNghe   (server address redacted)
  NOTE: No data, no credentials. Structure only (tables, PK, FK,
        indexes, default constraints, check constraints).
  Generated via pymssql (mssql-scripter unavailable - PEP668).
======================================================================
*/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ===================== SCHEMAS ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'dbo')
    EXEC('CREATE SCHEMA [dbo]');
GO
IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = N'HangFire')
    EXEC('CREATE SCHEMA [HangFire]');
GO

/* ===================== TABLE [dbo].[Agg_By_IndustryGroup] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Agg_By_IndustryGroup]'))
BEGIN
CREATE TABLE [dbo].[Agg_By_IndustryGroup] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [IndustryGroupId] int NOT NULL,
    [RegionId] int NOT NULL,
    [RegionLevel] tinyint NOT NULL,
    [Period] varchar(20) NOT NULL,
    [PeriodType] tinyint NOT NULL,
    [TotalVillages] int NOT NULL,
    [TotalRevenue] decimal(18,2) NOT NULL,
    [TotalLabor] bigint NOT NULL,
    [TotalExportValue] decimal(18,2) NOT NULL,
    [LastUpdated] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Agg_By_VillageType] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Agg_By_VillageType]'))
BEGIN
CREATE TABLE [dbo].[Agg_By_VillageType] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [VillageTypeId] int NOT NULL,
    [RegionId] int NOT NULL,
    [RegionLevel] tinyint NOT NULL,
    [Period] varchar(20) NOT NULL,
    [PeriodType] tinyint NOT NULL,
    [TotalVillages] int NOT NULL,
    [TotalRevenue] decimal(18,2) NOT NULL,
    [TotalLabor] bigint NOT NULL,
    [LastUpdated] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Agg_Village_TimeSeries] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Agg_Village_TimeSeries]'))
BEGIN
CREATE TABLE [dbo].[Agg_Village_TimeSeries] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [RegionId] int NOT NULL,
    [RegionLevel] tinyint NOT NULL,
    [ParentRegionId] int NULL,
    [Period] varchar(20) NOT NULL,
    [PeriodType] tinyint NOT NULL,
    [TotalVillages] int NOT NULL,
    [TraditionalVillages] int NOT NULL,
    [NewVillages] int NOT NULL,
    [RestoredVillages] int NOT NULL,
    [OcopVillages] int NOT NULL,
    [EffectiveVillages] int NOT NULL,
    [TotalHouseholds] int NOT NULL,
    [TotalEnterprises] int NOT NULL,
    [TotalLabor] bigint NOT NULL,
    [TrainedLabor] bigint NOT NULL,
    [TotalArtisans] int NOT NULL,
    [TotalArea] decimal(18,2) NULL,
    [TotalRevenue] decimal(18,2) NOT NULL,
    [TotalExportValue] decimal(18,2) NOT NULL,
    [AvgRevenuePerVillage] decimal(18,2) NULL,
    [AvgIncome] decimal(18,2) NULL,
    [AvgGrowthRate] decimal(5,2) NULL,
    [DigitalizedVillages] int NOT NULL,
    [EnvCompliantVillages] int NOT NULL,
    [TourismVillages] int NOT NULL,
    [TotalVisitors] bigint NOT NULL,
    [LastUpdated] datetime NOT NULL,
    [CalculatedBy] nvarchar(100) NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_Artisans] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_Artisans]'))
BEGIN
CREATE TABLE [dbo].[Dim_Artisans] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [CraftVillageId] int NOT NULL,
    [FullName] nvarchar(255) NOT NULL,
    [BirthYear] int NULL,
    [Gender] nvarchar(10) NULL,
    [ArtisanLevel] nvarchar(100) NULL,
    [RecognitionYear] int NULL,
    [Specialty] nvarchar(500) NULL,
    [Phone] varchar(20) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime NOT NULL,
    [UpdatedAt] datetime NULL,
    [ImageUrl] nvarchar(500) NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_Classifications] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_Classifications]'))
BEGIN
CREATE TABLE [dbo].[Dim_Classifications] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Code] varchar(20) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [SortOrder] int NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_CraftVillages] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_CraftVillages]'))
BEGIN
CREATE TABLE [dbo].[Dim_CraftVillages] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [VillageCode] varchar(20) NOT NULL,
    [IdentifierCode] varchar(30) NULL,
    [Name] nvarchar(500) NOT NULL,
    [RegionId] int NOT NULL,
    [Address] nvarchar(500) NULL,
    [RecognitionDecision] nvarchar(500) NULL,
    [RecognitionDate] date NULL,
    [ClassificationId] int NULL,
    [VillageTypeId] int NULL,
    [IndustryGroupId] int NULL,
    [NeedRestoration] bit NOT NULL,
    [Status] tinyint NOT NULL,
    [IsPublished] bit NOT NULL,
    [PublishedAt] datetime NULL,
    [RowVersion] timestamp NOT NULL,
    [CreatedAt] datetime NOT NULL,
    [CreatedBy] int NULL,
    [UpdatedAt] datetime NULL,
    [UpdatedBy] int NULL,
    [ImageUrl] nvarchar(500) NULL,
    [Latitude] decimal(10,7) NULL,
    [Longitude] decimal(10,7) NULL,
    [GeocodedAt] datetime NULL,
    [GeocodeSource] varchar(50) NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_ExportCategories] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_ExportCategories]'))
BEGIN
CREATE TABLE [dbo].[Dim_ExportCategories] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Code] varchar(20) NOT NULL,
    [Name] nvarchar(255) NOT NULL,
    [SortOrder] int NULL,
    [IsActive] bit NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_IndustryGroups] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_IndustryGroups]'))
BEGIN
CREATE TABLE [dbo].[Dim_IndustryGroups] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Code] varchar(20) NOT NULL,
    [Name] nvarchar(500) NOT NULL,
    [Description] nvarchar(1000) NULL,
    [SortOrder] int NULL,
    [IsActive] bit NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_OutputUnits] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_OutputUnits]'))
BEGIN
CREATE TABLE [dbo].[Dim_OutputUnits] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Code] varchar(20) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [SortOrder] int NULL,
    [IsActive] bit NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_Products] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_Products]'))
BEGIN
CREATE TABLE [dbo].[Dim_Products] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [CraftVillageId] int NOT NULL,
    [ProductCode] varchar(50) NULL,
    [Name] nvarchar(500) NOT NULL,
    [Description] nvarchar(max) NULL,
    [Materials] nvarchar(1000) NULL,
    [ImageUrl] nvarchar(500) NULL,
    [HasOCOP] bit NOT NULL,
    [OcopStar] tinyint NULL,
    [OcopEvaluatedYear] int NULL,
    [MainMarket] nvarchar(500) NULL,
    [SortOrder] int NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime NOT NULL,
    [UpdatedAt] datetime NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_RegionMapping] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_RegionMapping]'))
BEGIN
CREATE TABLE [dbo].[Dim_RegionMapping] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [OldCode] varchar(20) NOT NULL,
    [NewCode] varchar(20) NOT NULL,
    [OldName] nvarchar(255) NULL,
    [NewName] nvarchar(255) NULL,
    [LevelType] tinyint NOT NULL,
    [EffectiveDate] date NOT NULL,
    [DecreeNumber] nvarchar(200) NULL,
    [Notes] nvarchar(500) NULL,
    [CreatedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_Regions] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_Regions]'))
BEGIN
CREATE TABLE [dbo].[Dim_Regions] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [RegionCode] varchar(20) NOT NULL,
    [Name] nvarchar(255) NOT NULL,
    [ShortName] nvarchar(100) NULL,
    [LevelType] tinyint NOT NULL,
    [RegionType] nvarchar(50) NULL,
    [ParentId] int NULL,
    [MergedFromCode] varchar(20) NULL,
    [SortOrder] int NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime NOT NULL,
    [UpdatedAt] datetime NULL
);
END
GO

/* ===================== TABLE [dbo].[Dim_VillageTypes] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Dim_VillageTypes]'))
BEGIN
CREATE TABLE [dbo].[Dim_VillageTypes] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Code] varchar(20) NOT NULL,
    [Name] nvarchar(255) NOT NULL,
    [IsTraditional] bit NOT NULL,
    [IsRestored] bit NOT NULL,
    [IsNew] bit NOT NULL,
    [SortOrder] int NULL,
    [IsActive] bit NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Fact_Product_OCOP_History] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Fact_Product_OCOP_History]'))
BEGIN
CREATE TABLE [dbo].[Fact_Product_OCOP_History] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [ProductId] int NOT NULL,
    [CraftVillageId] int NOT NULL,
    [EvaluatedYear] int NOT NULL,
    [OcopStar] tinyint NOT NULL,
    [YieldCapacity] nvarchar(255) NULL,
    [MainMarket] nvarchar(500) NULL,
    [EvaluatedBy] nvarchar(255) NULL,
    [Notes] nvarchar(1000) NULL,
    [ImportedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Fact_SubmissionWorkflow] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Fact_SubmissionWorkflow]'))
BEGIN
CREATE TABLE [dbo].[Fact_SubmissionWorkflow] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [CraftVillageId] int NOT NULL,
    [ReportPeriod] varchar(20) NOT NULL,
    [CurrentStatus] tinyint NOT NULL,
    [CreatedByXa] int NOT NULL,
    [CreatedAt] datetime NOT NULL,
    [SentToProvinceAt] datetime NULL,
    [ApprovedByTinh] int NULL,
    [ApprovedByTinhAt] datetime NULL,
    [PublishedByTW] int NULL,
    [PublishedAt] datetime NULL,
    [RejectedBy] int NULL,
    [RejectedAt] datetime NULL,
    [RejectionReason] nvarchar(1000) NULL,
    [Version] int NOT NULL,
    [Notes] nvarchar(1000) NULL,
    [Attachments] nvarchar(max) NULL
);
END
GO

/* ===================== TABLE [dbo].[Fact_Village_Draft] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Fact_Village_Draft]'))
BEGIN
CREATE TABLE [dbo].[Fact_Village_Draft] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [CraftVillageId] int NULL,
    [DraftVillageCode] varchar(20) NULL,
    [DraftData] nvarchar(max) NOT NULL,
    [CreatedByUserId] int NOT NULL,
    [CreatedAt] datetime NOT NULL,
    [UpdatedAt] datetime NOT NULL,
    [AutoSavedAt] datetime NULL,
    [DraftStatus] tinyint NOT NULL,
    [SubmittedAt] datetime NULL
);
END
GO

/* ===================== TABLE [dbo].[Fact_Village_Environment] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Fact_Village_Environment]'))
BEGIN
CREATE TABLE [dbo].[Fact_Village_Environment] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [CraftVillageId] int NOT NULL,
    [SurveyPeriod] varchar(20) NOT NULL,
    [PollutionLevel] tinyint NULL,
    [WasteWaterSystemStatus] tinyint NULL,
    [SolidWasteSystemStatus] tinyint NULL,
    [EmissionSystemStatus] tinyint NULL,
    [Notes] nvarchar(max) NULL,
    [ImportedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Fact_Village_PeriodicMetrics] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Fact_Village_PeriodicMetrics]'))
BEGIN
CREATE TABLE [dbo].[Fact_Village_PeriodicMetrics] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [CraftVillageId] int NOT NULL,
    [CommuneId] int NOT NULL,
    [ProvinceId] int NOT NULL,
    [ReportPeriod] varchar(20) NOT NULL,
    [PeriodType] tinyint NOT NULL,
    [ImportBatchId] uniqueidentifier NULL,
    [BrandProtection] bit NOT NULL,
    [HasOCOP3Star] bit NOT NULL,
    [ProductionProcess] nvarchar(50) NULL,
    [ExportRate] decimal(5,2) NOT NULL,
    [ExportCategoryId] int NULL,
    [ImportMaterialRate] decimal(5,2) NOT NULL,
    [HouseholdCount] int NOT NULL,
    [EnterpriseCount] int NOT NULL,
    [ProductionArea] decimal(18,2) NULL,
    [ActiveMonths] tinyint NULL,
    [Output] decimal(18,2) NULL,
    [OutputUnitId] int NULL,
    [Revenue] decimal(18,2) NOT NULL,
    [GrowthRate] decimal(5,2) NULL,
    [TotalLabor] int NOT NULL,
    [TrainedLaborRate] decimal(5,2) NULL,
    [ArtisanCount] int NOT NULL,
    [TrainingNeed] nvarchar(500) NULL,
    [AvgIncome] decimal(18,2) NULL,
    [DigitalLevel] decimal(5,2) NULL,
    [HasWebsite] bit NOT NULL,
    [HasMuseum] bit NOT NULL,
    [HasDocArchive] bit NOT NULL,
    [HasWasteCollection] bit NOT NULL,
    [HasWasteWaterSystem] bit NOT NULL,
    [HasSolidWasteSystem] bit NOT NULL,
    [HasEmissionTreatment] bit NOT NULL,
    [HasDedicatedZone] bit NOT NULL,
    [HasSupportPolicy] bit NOT NULL,
    [SupportFunding] decimal(18,2) NULL,
    [HasTourismActivity] bit NOT NULL,
    [HasTourLinkage] bit NOT NULL,
    [AnnualVisitors] bigint NULL,
    [ExportValueVND] AS (CONVERT([decimal](18,2),([Revenue]*[ExportRate])/(100.0))),
    [IsEffective] AS (case when [ActiveMonths]>=(9) AND [Revenue]>(0) AND [HasWasteCollection]=(1) AND [HasWasteWaterSystem]=(1) AND [HasSolidWasteSystem]=(1) AND [HasEmissionTreatment]=(1) then (1) else (0) end),
    [ImportedAt] datetime NOT NULL,
    [DataSource] nvarchar(100) NULL
);
END
GO

/* ===================== TABLE [dbo].[Import_Error_Log] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Import_Error_Log]'))
BEGIN
CREATE TABLE [dbo].[Import_Error_Log] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [ImportBatchId] uniqueidentifier NOT NULL,
    [RowNumber] int NOT NULL,
    [ColumnName] nvarchar(100) NULL,
    [ErrorCode] varchar(50) NULL,
    [ErrorMessage] nvarchar(1000) NOT NULL,
    [RawValue] nvarchar(500) NULL,
    [Severity] tinyint NOT NULL,
    [CreatedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Import_History] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Import_History]'))
BEGIN
CREATE TABLE [dbo].[Import_History] (
    [Id] uniqueidentifier NOT NULL,
    [FileName] nvarchar(500) NOT NULL,
    [SheetName] nvarchar(100) NULL,
    [UploadedBy] int NOT NULL,
    [UploadedByRegionId] int NULL,
    [FileSizeBytes] bigint NULL,
    [FileHash] varchar(64) NULL,
    [BlobPath] nvarchar(500) NULL,
    [TemplateCode] varchar(50) NULL,
    [ImportMode] varchar(20) NULL,
    [ProvidedFieldsJson] nvarchar(max) NULL,
    [MissingRequiredJson] nvarchar(max) NULL,
    [TotalRows] int NOT NULL,
    [SuccessRows] int NOT NULL,
    [ErrorRows] int NOT NULL,
    [WarningRows] int NOT NULL,
    [Status] tinyint NOT NULL,
    [ErrorSummary] nvarchar(max) NULL,
    [StartedAt] datetime NOT NULL,
    [CompletedAt] datetime NULL
);
END
GO

/* ===================== TABLE [dbo].[Import_TemplateConfig] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Import_TemplateConfig]'))
BEGIN
CREATE TABLE [dbo].[Import_TemplateConfig] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [TemplateCode] varchar(50) NOT NULL,
    [FieldName] nvarchar(100) NOT NULL,
    [ExcelColumnHeader] nvarchar(500) NOT NULL,
    [FieldOrder] int NOT NULL,
    [IsRequired] bit NOT NULL,
    [DefaultValue] nvarchar(500) NULL,
    [DataType] varchar(20) NOT NULL,
    [MaxLength] int NULL,
    [ValidationRegex] varchar(500) NULL,
    [GroupName] nvarchar(100) NULL,
    [Description] nvarchar(500) NULL,
    [HelpText] nvarchar(1000) NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Staging_RawImport] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Staging_RawImport]'))
BEGIN
CREATE TABLE [dbo].[Staging_RawImport] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [ImportBatchId] uniqueidentifier NOT NULL,
    [RowNumber] int NOT NULL,
    [SheetName] nvarchar(100) NULL,
    [RawData] nvarchar(max) NOT NULL,
    [ParsedVillageCode] varchar(20) NULL,
    [ParsedRegionId] int NULL,
    [ValidationStatus] tinyint NOT NULL,
    [ValidationErrors] nvarchar(max) NULL,
    [PersistedEntityId] int NULL,
    [PersistedAt] datetime NULL,
    [CreatedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Sys_AuditLog] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Sys_AuditLog]'))
BEGIN
CREATE TABLE [dbo].[Sys_AuditLog] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [UserId] int NULL,
    [Username] varchar(100) NULL,
    [Action] varchar(50) NOT NULL,
    [EntityName] varchar(100) NOT NULL,
    [EntityId] varchar(50) NULL,
    [OldValues] nvarchar(max) NULL,
    [NewValues] nvarchar(max) NULL,
    [IpAddress] varchar(50) NULL,
    [UserAgent] nvarchar(500) NULL,
    [CreatedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Sys_FormFieldConfig] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Sys_FormFieldConfig]'))
BEGIN
CREATE TABLE [dbo].[Sys_FormFieldConfig] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [FieldName] nvarchar(100) NOT NULL,
    [DisplayName] nvarchar(255) NOT NULL,
    [TabName] nvarchar(100) NOT NULL,
    [FieldOrder] int NOT NULL,
    [ControlType] varchar(50) NOT NULL,
    [DropdownSource] nvarchar(200) NULL,
    [IsRequired] bit NOT NULL,
    [DefaultValue] nvarchar(500) NULL,
    [Placeholder] nvarchar(500) NULL,
    [HelpText] nvarchar(1000) NULL,
    [MaxLength] int NULL,
    [MinValue] decimal(18,2) NULL,
    [MaxValue] decimal(18,2) NULL,
    [VisibleForScopes] varchar(50) NULL,
    [EditableForScopes] varchar(50) NULL,
    [IsActive] bit NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Sys_Notifications] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Sys_Notifications]'))
BEGIN
CREATE TABLE [dbo].[Sys_Notifications] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [Title] nvarchar(255) NOT NULL,
    [Message] nvarchar(1000) NULL,
    [Type] varchar(50) NOT NULL,
    [EntityType] varchar(100) NULL,
    [EntityId] varchar(50) NULL,
    [LinkUrl] varchar(500) NULL,
    [IsRead] bit NOT NULL,
    [ReadAt] datetime NULL,
    [CreatedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Sys_Permissions] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Sys_Permissions]'))
BEGIN
CREATE TABLE [dbo].[Sys_Permissions] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Code] varchar(100) NOT NULL,
    [Module] nvarchar(50) NOT NULL,
    [Action] nvarchar(50) NOT NULL,
    [Description] nvarchar(500) NULL
);
END
GO

/* ===================== TABLE [dbo].[Sys_RefreshTokens] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Sys_RefreshTokens]'))
BEGIN
CREATE TABLE [dbo].[Sys_RefreshTokens] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [UserId] int NOT NULL,
    [Token] varchar(128) NOT NULL,
    [ExpiresAt] datetime NOT NULL,
    [RevokedAt] datetime NULL,
    [RevokedByIp] varchar(50) NULL,
    [CreatedAt] datetime NOT NULL,
    [CreatedByIp] varchar(50) NULL,
    [ReplacedBy] varchar(128) NULL
);
END
GO

/* ===================== TABLE [dbo].[Sys_RolePermissions] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Sys_RolePermissions]'))
BEGIN
CREATE TABLE [dbo].[Sys_RolePermissions] (
    [RoleId] int NOT NULL,
    [PermissionId] int NOT NULL,
    [GrantedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Sys_Roles] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Sys_Roles]'))
BEGIN
CREATE TABLE [dbo].[Sys_Roles] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Code] varchar(50) NOT NULL,
    [Name] nvarchar(255) NOT NULL,
    [Level] tinyint NOT NULL,
    [Description] nvarchar(500) NULL,
    [IsSystem] bit NOT NULL,
    [IsActive] bit NOT NULL,
    [CreatedAt] datetime NOT NULL
);
END
GO

/* ===================== TABLE [dbo].[Sys_UserRoles] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Sys_UserRoles]'))
BEGIN
CREATE TABLE [dbo].[Sys_UserRoles] (
    [UserId] int NOT NULL,
    [RoleId] int NOT NULL,
    [AssignedAt] datetime NOT NULL,
    [AssignedBy] int NULL
);
END
GO

/* ===================== TABLE [dbo].[Sys_Users] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[dbo].[Sys_Users]'))
BEGIN
CREATE TABLE [dbo].[Sys_Users] (
    [Id] int IDENTITY(1,1) NOT NULL,
    [Username] varchar(100) NOT NULL,
    [PasswordHash] varchar(500) NOT NULL,
    [FullName] nvarchar(255) NULL,
    [Email] varchar(255) NULL,
    [Phone] varchar(20) NULL,
    [RegionId] int NULL,
    [DataScope] tinyint NOT NULL,
    [LevelType] tinyint NULL,
    [IsActive] bit NOT NULL,
    [LockedUntil] datetime NULL,
    [FailedLoginCount] int NOT NULL,
    [MustChangePassword] bit NOT NULL,
    [LastLoginAt] datetime NULL,
    [LastLoginIp] varchar(50) NULL,
    [CreatedAt] datetime NOT NULL,
    [CreatedBy] int NULL,
    [UpdatedAt] datetime NULL,
    [UpdatedBy] int NULL
);
END
GO

/* ===================== TABLE [HangFire].[AggregatedCounter] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[AggregatedCounter]'))
BEGIN
CREATE TABLE [HangFire].[AggregatedCounter] (
    [Key] nvarchar(100) NOT NULL,
    [Value] bigint NOT NULL,
    [ExpireAt] datetime NULL
);
END
GO

/* ===================== TABLE [HangFire].[Counter] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[Counter]'))
BEGIN
CREATE TABLE [HangFire].[Counter] (
    [Key] nvarchar(100) NOT NULL,
    [Value] int NOT NULL,
    [ExpireAt] datetime NULL,
    [Id] bigint IDENTITY(1,1) NOT NULL
);
END
GO

/* ===================== TABLE [HangFire].[Hash] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[Hash]'))
BEGIN
CREATE TABLE [HangFire].[Hash] (
    [Key] nvarchar(100) NOT NULL,
    [Field] nvarchar(100) NOT NULL,
    [Value] nvarchar(max) NULL,
    [ExpireAt] datetime2(7) NULL
);
END
GO

/* ===================== TABLE [HangFire].[Job] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[Job]'))
BEGIN
CREATE TABLE [HangFire].[Job] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [StateId] bigint NULL,
    [StateName] nvarchar(20) NULL,
    [InvocationData] nvarchar(max) NOT NULL,
    [Arguments] nvarchar(max) NOT NULL,
    [CreatedAt] datetime NOT NULL,
    [ExpireAt] datetime NULL
);
END
GO

/* ===================== TABLE [HangFire].[JobParameter] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[JobParameter]'))
BEGIN
CREATE TABLE [HangFire].[JobParameter] (
    [JobId] bigint NOT NULL,
    [Name] nvarchar(40) NOT NULL,
    [Value] nvarchar(max) NULL
);
END
GO

/* ===================== TABLE [HangFire].[JobQueue] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[JobQueue]'))
BEGIN
CREATE TABLE [HangFire].[JobQueue] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [JobId] bigint NOT NULL,
    [Queue] nvarchar(50) NOT NULL,
    [FetchedAt] datetime NULL
);
END
GO

/* ===================== TABLE [HangFire].[List] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[List]'))
BEGIN
CREATE TABLE [HangFire].[List] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [Key] nvarchar(100) NOT NULL,
    [Value] nvarchar(max) NULL,
    [ExpireAt] datetime NULL
);
END
GO

/* ===================== TABLE [HangFire].[Schema] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[Schema]'))
BEGIN
CREATE TABLE [HangFire].[Schema] (
    [Version] int NOT NULL
);
END
GO

/* ===================== TABLE [HangFire].[Server] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[Server]'))
BEGIN
CREATE TABLE [HangFire].[Server] (
    [Id] nvarchar(200) NOT NULL,
    [Data] nvarchar(max) NULL,
    [LastHeartbeat] datetime NOT NULL
);
END
GO

/* ===================== TABLE [HangFire].[Set] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[Set]'))
BEGIN
CREATE TABLE [HangFire].[Set] (
    [Key] nvarchar(100) NOT NULL,
    [Score] float NOT NULL,
    [Value] nvarchar(256) NOT NULL,
    [ExpireAt] datetime NULL
);
END
GO

/* ===================== TABLE [HangFire].[State] ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.tables WHERE object_id = OBJECT_ID(N'[HangFire].[State]'))
BEGIN
CREATE TABLE [HangFire].[State] (
    [Id] bigint IDENTITY(1,1) NOT NULL,
    [JobId] bigint NOT NULL,
    [Name] nvarchar(20) NOT NULL,
    [Reason] nvarchar(100) NULL,
    [CreatedAt] datetime NOT NULL,
    [Data] nvarchar(max) NULL
);
END
GO

/* ===================== PRIMARY KEYS ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Agg_Industry')
    ALTER TABLE [dbo].[Agg_By_IndustryGroup] ADD CONSTRAINT [PK_Agg_Industry] PRIMARY KEY ([IndustryGroupId], [RegionId], [Period], [PeriodType]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Agg_VillageType')
    ALTER TABLE [dbo].[Agg_By_VillageType] ADD CONSTRAINT [PK_Agg_VillageType] PRIMARY KEY ([VillageTypeId], [RegionId], [Period], [PeriodType]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Agg_Village_TimeSeries')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [PK_Agg_Village_TimeSeries] PRIMARY KEY ([RegionId], [Period], [PeriodType]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_Artisans')
    ALTER TABLE [dbo].[Dim_Artisans] ADD CONSTRAINT [PK_Dim_Artisans] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_Classifications')
    ALTER TABLE [dbo].[Dim_Classifications] ADD CONSTRAINT [PK_Dim_Classifications] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_CraftVillages')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [PK_Dim_CraftVillages] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_ExportCategories')
    ALTER TABLE [dbo].[Dim_ExportCategories] ADD CONSTRAINT [PK_Dim_ExportCategories] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_IndustryGroups')
    ALTER TABLE [dbo].[Dim_IndustryGroups] ADD CONSTRAINT [PK_Dim_IndustryGroups] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_OutputUnits')
    ALTER TABLE [dbo].[Dim_OutputUnits] ADD CONSTRAINT [PK_Dim_OutputUnits] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_Products')
    ALTER TABLE [dbo].[Dim_Products] ADD CONSTRAINT [PK_Dim_Products] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_RegionMapping')
    ALTER TABLE [dbo].[Dim_RegionMapping] ADD CONSTRAINT [PK_Dim_RegionMapping] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_Regions')
    ALTER TABLE [dbo].[Dim_Regions] ADD CONSTRAINT [PK_Dim_Regions] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Dim_VillageTypes')
    ALTER TABLE [dbo].[Dim_VillageTypes] ADD CONSTRAINT [PK_Dim_VillageTypes] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Fact_OCOP')
    ALTER TABLE [dbo].[Fact_Product_OCOP_History] ADD CONSTRAINT [PK_Fact_OCOP] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Fact_Workflow')
    ALTER TABLE [dbo].[Fact_SubmissionWorkflow] ADD CONSTRAINT [PK_Fact_Workflow] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Fact_Village_Draft')
    ALTER TABLE [dbo].[Fact_Village_Draft] ADD CONSTRAINT [PK_Fact_Village_Draft] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Fact_Env')
    ALTER TABLE [dbo].[Fact_Village_Environment] ADD CONSTRAINT [PK_Fact_Env] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Fact_Village_PeriodicMetrics')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [PK_Fact_Village_PeriodicMetrics] PRIMARY KEY ([ReportPeriod], [Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Import_Error_Log')
    ALTER TABLE [dbo].[Import_Error_Log] ADD CONSTRAINT [PK_Import_Error_Log] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Import_History')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [PK_Import_History] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Import_TemplateConfig')
    ALTER TABLE [dbo].[Import_TemplateConfig] ADD CONSTRAINT [PK_Import_TemplateConfig] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Staging_RawImport')
    ALTER TABLE [dbo].[Staging_RawImport] ADD CONSTRAINT [PK_Staging_RawImport] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Sys_AuditLog')
    ALTER TABLE [dbo].[Sys_AuditLog] ADD CONSTRAINT [PK_Sys_AuditLog] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Sys_FormFieldConfig')
    ALTER TABLE [dbo].[Sys_FormFieldConfig] ADD CONSTRAINT [PK_Sys_FormFieldConfig] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Sys_Notifications')
    ALTER TABLE [dbo].[Sys_Notifications] ADD CONSTRAINT [PK_Sys_Notifications] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Sys_Permissions')
    ALTER TABLE [dbo].[Sys_Permissions] ADD CONSTRAINT [PK_Sys_Permissions] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Sys_RefreshTokens')
    ALTER TABLE [dbo].[Sys_RefreshTokens] ADD CONSTRAINT [PK_Sys_RefreshTokens] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Sys_RolePermissions')
    ALTER TABLE [dbo].[Sys_RolePermissions] ADD CONSTRAINT [PK_Sys_RolePermissions] PRIMARY KEY ([RoleId], [PermissionId]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Sys_Roles')
    ALTER TABLE [dbo].[Sys_Roles] ADD CONSTRAINT [PK_Sys_Roles] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Sys_UserRoles')
    ALTER TABLE [dbo].[Sys_UserRoles] ADD CONSTRAINT [PK_Sys_UserRoles] PRIMARY KEY ([UserId], [RoleId]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_Sys_Users')
    ALTER TABLE [dbo].[Sys_Users] ADD CONSTRAINT [PK_Sys_Users] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_CounterAggregated')
    ALTER TABLE [HangFire].[AggregatedCounter] ADD CONSTRAINT [PK_HangFire_CounterAggregated] PRIMARY KEY ([Key]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_Counter')
    ALTER TABLE [HangFire].[Counter] ADD CONSTRAINT [PK_HangFire_Counter] PRIMARY KEY ([Key], [Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_Hash')
    ALTER TABLE [HangFire].[Hash] ADD CONSTRAINT [PK_HangFire_Hash] PRIMARY KEY ([Key], [Field]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_Job')
    ALTER TABLE [HangFire].[Job] ADD CONSTRAINT [PK_HangFire_Job] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_JobParameter')
    ALTER TABLE [HangFire].[JobParameter] ADD CONSTRAINT [PK_HangFire_JobParameter] PRIMARY KEY ([JobId], [Name]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_JobQueue')
    ALTER TABLE [HangFire].[JobQueue] ADD CONSTRAINT [PK_HangFire_JobQueue] PRIMARY KEY ([Queue], [Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_List')
    ALTER TABLE [HangFire].[List] ADD CONSTRAINT [PK_HangFire_List] PRIMARY KEY ([Key], [Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_Schema')
    ALTER TABLE [HangFire].[Schema] ADD CONSTRAINT [PK_HangFire_Schema] PRIMARY KEY ([Version]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_Server')
    ALTER TABLE [HangFire].[Server] ADD CONSTRAINT [PK_HangFire_Server] PRIMARY KEY ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_Set')
    ALTER TABLE [HangFire].[Set] ADD CONSTRAINT [PK_HangFire_Set] PRIMARY KEY ([Key], [Value]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'PK_HangFire_State')
    ALTER TABLE [HangFire].[State] ADD CONSTRAINT [PK_HangFire_State] PRIMARY KEY ([JobId], [Id]);
GO

/* ===================== DEFAULT CONSTRAINTS ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_By_In__LastU__4B7734FF')
    ALTER TABLE [dbo].[Agg_By_IndustryGroup] ADD CONSTRAINT [DF__Agg_By_In__LastU__4B7734FF] DEFAULT (getdate()) FOR [LastUpdated];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_By_In__Total__4A8310C6')
    ALTER TABLE [dbo].[Agg_By_IndustryGroup] ADD CONSTRAINT [DF__Agg_By_In__Total__4A8310C6] DEFAULT ((0)) FOR [TotalExportValue];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_By_In__Total__498EEC8D')
    ALTER TABLE [dbo].[Agg_By_IndustryGroup] ADD CONSTRAINT [DF__Agg_By_In__Total__498EEC8D] DEFAULT ((0)) FOR [TotalLabor];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_By_In__Total__489AC854')
    ALTER TABLE [dbo].[Agg_By_IndustryGroup] ADD CONSTRAINT [DF__Agg_By_In__Total__489AC854] DEFAULT ((0)) FOR [TotalRevenue];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_By_In__Total__47A6A41B')
    ALTER TABLE [dbo].[Agg_By_IndustryGroup] ADD CONSTRAINT [DF__Agg_By_In__Total__47A6A41B] DEFAULT ((0)) FOR [TotalVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_By_Vi__LastU__531856C7')
    ALTER TABLE [dbo].[Agg_By_VillageType] ADD CONSTRAINT [DF__Agg_By_Vi__LastU__531856C7] DEFAULT (getdate()) FOR [LastUpdated];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_By_Vi__Total__5224328E')
    ALTER TABLE [dbo].[Agg_By_VillageType] ADD CONSTRAINT [DF__Agg_By_Vi__Total__5224328E] DEFAULT ((0)) FOR [TotalLabor];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_By_Vi__Total__51300E55')
    ALTER TABLE [dbo].[Agg_By_VillageType] ADD CONSTRAINT [DF__Agg_By_Vi__Total__51300E55] DEFAULT ((0)) FOR [TotalRevenue];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_By_Vi__Total__503BEA1C')
    ALTER TABLE [dbo].[Agg_By_VillageType] ADD CONSTRAINT [DF__Agg_By_Vi__Total__503BEA1C] DEFAULT ((0)) FOR [TotalVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Digit__3E1D39E1')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Digit__3E1D39E1] DEFAULT ((0)) FOR [DigitalizedVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Effec__367C1819')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Effec__367C1819] DEFAULT ((0)) FOR [EffectiveVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__EnvCo__3F115E1A')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__EnvCo__3F115E1A] DEFAULT ((0)) FOR [EnvCompliantVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Agg_LastUpdated')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF_Agg_LastUpdated] DEFAULT (getdate()) FOR [LastUpdated];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__NewVi__339FAB6E')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__NewVi__339FAB6E] DEFAULT ((0)) FOR [NewVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__OcopV__3587F3E0')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__OcopV__3587F3E0] DEFAULT ((0)) FOR [OcopVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Resto__3493CFA7')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Resto__3493CFA7] DEFAULT ((0)) FOR [RestoredVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Total__3B40CD36')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Total__3B40CD36] DEFAULT ((0)) FOR [TotalArtisans];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Total__3864608B')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Total__3864608B] DEFAULT ((0)) FOR [TotalEnterprises];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Total__3D2915A8')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Total__3D2915A8] DEFAULT ((0)) FOR [TotalExportValue];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Total__37703C52')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Total__37703C52] DEFAULT ((0)) FOR [TotalHouseholds];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Total__395884C4')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Total__395884C4] DEFAULT ((0)) FOR [TotalLabor];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Total__3C34F16F')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Total__3C34F16F] DEFAULT ((0)) FOR [TotalRevenue];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Total__31B762FC')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Total__31B762FC] DEFAULT ((0)) FOR [TotalVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Total__40F9A68C')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Total__40F9A68C] DEFAULT ((0)) FOR [TotalVisitors];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Touri__40058253')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Touri__40058253] DEFAULT ((0)) FOR [TourismVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Tradi__32AB8735')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Tradi__32AB8735] DEFAULT ((0)) FOR [TraditionalVillages];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Agg_Villa__Train__3A4CA8FD')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [DF__Agg_Villa__Train__3A4CA8FD] DEFAULT ((0)) FOR [TrainedLabor];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Artisans_CreatedAt')
    ALTER TABLE [dbo].[Dim_Artisans] ADD CONSTRAINT [DF_Artisans_CreatedAt] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Artis__IsAct__7C4F7684')
    ALTER TABLE [dbo].[Dim_Artisans] ADD CONSTRAINT [DF__Dim_Artis__IsAct__7C4F7684] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Villages_CreatedAt')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [DF_Villages_CreatedAt] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Craft__IsPub__6C190EBB')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [DF__Dim_Craft__IsPub__6C190EBB] DEFAULT ((0)) FOR [IsPublished];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Villages_NeedRestoration')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [DF_Villages_NeedRestoration] DEFAULT ((0)) FOR [NeedRestoration];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Villages_Status')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [DF_Villages_Status] DEFAULT ((1)) FOR [Status];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Expor__IsAct__6383C8BA')
    ALTER TABLE [dbo].[Dim_ExportCategories] ADD CONSTRAINT [DF__Dim_Expor__IsAct__6383C8BA] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Indus__IsAct__5BE2A6F2')
    ALTER TABLE [dbo].[Dim_IndustryGroups] ADD CONSTRAINT [DF__Dim_Indus__IsAct__5BE2A6F2] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Outpu__IsAct__5FB337D6')
    ALTER TABLE [dbo].[Dim_OutputUnits] ADD CONSTRAINT [DF__Dim_Outpu__IsAct__5FB337D6] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Products_CreatedAt')
    ALTER TABLE [dbo].[Dim_Products] ADD CONSTRAINT [DF_Products_CreatedAt] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Produ__HasOC__75A278F5')
    ALTER TABLE [dbo].[Dim_Products] ADD CONSTRAINT [DF__Dim_Produ__HasOC__75A278F5] DEFAULT ((0)) FOR [HasOCOP];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Produ__IsAct__76969D2E')
    ALTER TABLE [dbo].[Dim_Products] ADD CONSTRAINT [DF__Dim_Produ__IsAct__76969D2E] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_RegionMapping_CreatedAt')
    ALTER TABLE [dbo].[Dim_RegionMapping] ADD CONSTRAINT [DF_RegionMapping_CreatedAt] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Regions_CreatedAt')
    ALTER TABLE [dbo].[Dim_Regions] ADD CONSTRAINT [DF_Regions_CreatedAt] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Regions_IsActive')
    ALTER TABLE [dbo].[Dim_Regions] ADD CONSTRAINT [DF_Regions_IsActive] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Villa__IsAct__5812160E')
    ALTER TABLE [dbo].[Dim_VillageTypes] ADD CONSTRAINT [DF__Dim_Villa__IsAct__5812160E] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Villa__IsNew__571DF1D5')
    ALTER TABLE [dbo].[Dim_VillageTypes] ADD CONSTRAINT [DF__Dim_Villa__IsNew__571DF1D5] DEFAULT ((0)) FOR [IsNew];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Villa__IsRes__5629CD9C')
    ALTER TABLE [dbo].[Dim_VillageTypes] ADD CONSTRAINT [DF__Dim_Villa__IsRes__5629CD9C] DEFAULT ((0)) FOR [IsRestored];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Dim_Villa__IsTra__5535A963')
    ALTER TABLE [dbo].[Dim_VillageTypes] ADD CONSTRAINT [DF__Dim_Villa__IsTra__5535A963] DEFAULT ((0)) FOR [IsTraditional];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_OCOP_ImportedAt')
    ALTER TABLE [dbo].[Fact_Product_OCOP_History] ADD CONSTRAINT [DF_OCOP_ImportedAt] DEFAULT (getdate()) FOR [ImportedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Subm__Creat__7755B73D')
    ALTER TABLE [dbo].[Fact_SubmissionWorkflow] ADD CONSTRAINT [DF__Fact_Subm__Creat__7755B73D] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Subm__Versi__7849DB76')
    ALTER TABLE [dbo].[Fact_SubmissionWorkflow] ADD CONSTRAINT [DF__Fact_Subm__Versi__7849DB76] DEFAULT ((1)) FOR [Version];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Creat__214BF109')
    ALTER TABLE [dbo].[Fact_Village_Draft] ADD CONSTRAINT [DF__Fact_Vill__Creat__214BF109] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Draft__2334397B')
    ALTER TABLE [dbo].[Fact_Village_Draft] ADD CONSTRAINT [DF__Fact_Vill__Draft__2334397B] DEFAULT ((0)) FOR [DraftStatus];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Updat__22401542')
    ALTER TABLE [dbo].[Fact_Village_Draft] ADD CONSTRAINT [DF__Fact_Vill__Updat__22401542] DEFAULT (getdate()) FOR [UpdatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_Env_ImportedAt')
    ALTER TABLE [dbo].[Fact_Village_Environment] ADD CONSTRAINT [DF_Env_ImportedAt] DEFAULT (getdate()) FOR [ImportedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Artis__09A971A2')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__Artis__09A971A2] DEFAULT ((0)) FOR [ArtisanCount];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Brand__02084FDA')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__Brand__02084FDA] DEFAULT ((0)) FOR [BrandProtection];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Enter__06CD04F7')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__Enter__06CD04F7] DEFAULT ((0)) FOR [EnterpriseCount];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Expor__03F0984C')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__Expor__03F0984C] DEFAULT ((0)) FOR [ExportRate];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasDe__114A936A')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasDe__114A936A] DEFAULT ((0)) FOR [HasDedicatedZone];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasDo__0C85DE4D')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasDo__0C85DE4D] DEFAULT ((0)) FOR [HasDocArchive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasEm__10566F31')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasEm__10566F31] DEFAULT ((0)) FOR [HasEmissionTreatment];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasMu__0B91BA14')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasMu__0B91BA14] DEFAULT ((0)) FOR [HasMuseum];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasOC__02FC7413')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasOC__02FC7413] DEFAULT ((0)) FOR [HasOCOP3Star];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasSo__0F624AF8')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasSo__0F624AF8] DEFAULT ((0)) FOR [HasSolidWasteSystem];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasSu__123EB7A3')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasSu__123EB7A3] DEFAULT ((0)) FOR [HasSupportPolicy];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasTo__1332DBDC')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasTo__1332DBDC] DEFAULT ((0)) FOR [HasTourismActivity];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasTo__14270015')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasTo__14270015] DEFAULT ((0)) FOR [HasTourLinkage];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasWa__0D7A0286')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasWa__0D7A0286] DEFAULT ((0)) FOR [HasWasteCollection];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasWa__0E6E26BF')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasWa__0E6E26BF] DEFAULT ((0)) FOR [HasWasteWaterSystem];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__HasWe__0A9D95DB')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__HasWe__0A9D95DB] DEFAULT ((0)) FOR [HasWebsite];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__House__05D8E0BE')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__House__05D8E0BE] DEFAULT ((0)) FOR [HouseholdCount];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF_FactVillage_ImportedAt')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF_FactVillage_ImportedAt] DEFAULT (getdate()) FOR [ImportedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Impor__04E4BC85')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__Impor__04E4BC85] DEFAULT ((0)) FOR [ImportMaterialRate];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Reven__07C12930')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__Reven__07C12930] DEFAULT ((0)) FOR [Revenue];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Fact_Vill__Total__08B54D69')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [DF__Fact_Vill__Total__08B54D69] DEFAULT ((0)) FOR [TotalLabor];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Er__Creat__12FDD1B2')
    ALTER TABLE [dbo].[Import_Error_Log] ADD CONSTRAINT [DF__Import_Er__Creat__12FDD1B2] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Er__Sever__1209AD79')
    ALTER TABLE [dbo].[Import_Error_Log] ADD CONSTRAINT [DF__Import_Er__Sever__1209AD79] DEFAULT ((1)) FOR [Severity];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Hi__Error__03BB8E22')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [DF__Import_Hi__Error__03BB8E22] DEFAULT ((0)) FOR [ErrorRows];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Histo__Id__00DF2177')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [DF__Import_Histo__Id__00DF2177] DEFAULT (newid()) FOR [Id];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Hi__Start__0697FACD')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [DF__Import_Hi__Start__0697FACD] DEFAULT (getdate()) FOR [StartedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Hi__Statu__05A3D694')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [DF__Import_Hi__Statu__05A3D694] DEFAULT ((1)) FOR [Status];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Hi__Succe__02C769E9')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [DF__Import_Hi__Succe__02C769E9] DEFAULT ((0)) FOR [SuccessRows];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Hi__Total__01D345B0')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [DF__Import_Hi__Total__01D345B0] DEFAULT ((0)) FOR [TotalRows];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Hi__Warni__04AFB25B')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [DF__Import_Hi__Warni__04AFB25B] DEFAULT ((0)) FOR [WarningRows];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Te__Creat__19AACF41')
    ALTER TABLE [dbo].[Import_TemplateConfig] ADD CONSTRAINT [DF__Import_Te__Creat__19AACF41] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Te__IsAct__18B6AB08')
    ALTER TABLE [dbo].[Import_TemplateConfig] ADD CONSTRAINT [DF__Import_Te__IsAct__18B6AB08] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Import_Te__IsReq__17C286CF')
    ALTER TABLE [dbo].[Import_TemplateConfig] ADD CONSTRAINT [DF__Import_Te__IsReq__17C286CF] DEFAULT ((0)) FOR [IsRequired];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Staging_R__Creat__0D44F85C')
    ALTER TABLE [dbo].[Staging_RawImport] ADD CONSTRAINT [DF__Staging_R__Creat__0D44F85C] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Staging_R__Valid__0C50D423')
    ALTER TABLE [dbo].[Staging_RawImport] ADD CONSTRAINT [DF__Staging_R__Valid__0C50D423] DEFAULT ((0)) FOR [ValidationStatus];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Audit__Creat__73852659')
    ALTER TABLE [dbo].[Sys_AuditLog] ADD CONSTRAINT [DF__Sys_Audit__Creat__73852659] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_FormF__IsAct__1E6F845E')
    ALTER TABLE [dbo].[Sys_FormFieldConfig] ADD CONSTRAINT [DF__Sys_FormF__IsAct__1E6F845E] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_FormF__IsReq__1D7B6025')
    ALTER TABLE [dbo].[Sys_FormFieldConfig] ADD CONSTRAINT [DF__Sys_FormF__IsReq__1D7B6025] DEFAULT ((0)) FOR [IsRequired];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Notif__Creat__589C25F3')
    ALTER TABLE [dbo].[Sys_Notifications] ADD CONSTRAINT [DF__Sys_Notif__Creat__589C25F3] DEFAULT (sysutcdatetime()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Notif__IsRea__57A801BA')
    ALTER TABLE [dbo].[Sys_Notifications] ADD CONSTRAINT [DF__Sys_Notif__IsRea__57A801BA] DEFAULT ((0)) FOR [IsRead];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Refre__Creat__27F8EE98')
    ALTER TABLE [dbo].[Sys_RefreshTokens] ADD CONSTRAINT [DF__Sys_Refre__Creat__27F8EE98] DEFAULT (sysutcdatetime()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_RoleP__Grant__69FBBC1F')
    ALTER TABLE [dbo].[Sys_RolePermissions] ADD CONSTRAINT [DF__Sys_RoleP__Grant__69FBBC1F] DEFAULT (getdate()) FOR [GrantedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Roles__Creat__634EBE90')
    ALTER TABLE [dbo].[Sys_Roles] ADD CONSTRAINT [DF__Sys_Roles__Creat__634EBE90] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Roles__IsAct__625A9A57')
    ALTER TABLE [dbo].[Sys_Roles] ADD CONSTRAINT [DF__Sys_Roles__IsAct__625A9A57] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Roles__IsSys__6166761E')
    ALTER TABLE [dbo].[Sys_Roles] ADD CONSTRAINT [DF__Sys_Roles__IsSys__6166761E] DEFAULT ((0)) FOR [IsSystem];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_UserR__Assig__6EC0713C')
    ALTER TABLE [dbo].[Sys_UserRoles] ADD CONSTRAINT [DF__Sys_UserR__Assig__6EC0713C] DEFAULT (getdate()) FOR [AssignedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Users__Creat__5BAD9CC8')
    ALTER TABLE [dbo].[Sys_Users] ADD CONSTRAINT [DF__Sys_Users__Creat__5BAD9CC8] DEFAULT (getdate()) FOR [CreatedAt];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Users__Faile__59C55456')
    ALTER TABLE [dbo].[Sys_Users] ADD CONSTRAINT [DF__Sys_Users__Faile__59C55456] DEFAULT ((0)) FOR [FailedLoginCount];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Users__IsAct__58D1301D')
    ALTER TABLE [dbo].[Sys_Users] ADD CONSTRAINT [DF__Sys_Users__IsAct__58D1301D] DEFAULT ((1)) FOR [IsActive];
GO
IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE name = N'DF__Sys_Users__MustC__5AB9788F')
    ALTER TABLE [dbo].[Sys_Users] ADD CONSTRAINT [DF__Sys_Users__MustC__5AB9788F] DEFAULT ((0)) FOR [MustChangePassword];
GO

/* ===================== CHECK CONSTRAINTS ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Agg_Industry_RegionLevel')
    ALTER TABLE [dbo].[Agg_By_IndustryGroup] ADD CONSTRAINT [CK_Agg_Industry_RegionLevel] CHECK ([RegionLevel]=(2) OR [RegionLevel]=(1) OR [RegionLevel]=(0));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Agg_VillageType_RegionLevel')
    ALTER TABLE [dbo].[Agg_By_VillageType] ADD CONSTRAINT [CK_Agg_VillageType_RegionLevel] CHECK ([RegionLevel]=(2) OR [RegionLevel]=(1) OR [RegionLevel]=(0));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Agg_PeriodType')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [CK_Agg_PeriodType] CHECK ([PeriodType]=(4) OR [PeriodType]=(3) OR [PeriodType]=(2) OR [PeriodType]=(1));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Agg_RegionLevel')
    ALTER TABLE [dbo].[Agg_Village_TimeSeries] ADD CONSTRAINT [CK_Agg_RegionLevel] CHECK ([RegionLevel]=(2) OR [RegionLevel]=(1) OR [RegionLevel]=(0));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Villages_Code')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [CK_Villages_Code] CHECK (len([VillageCode])>=(5) AND len([VillageCode])<=(10) AND NOT [VillageCode] like '%[^0-9]%');
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Villages_Status')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [CK_Villages_Status] CHECK ([Status]=(2) OR [Status]=(1) OR [Status]=(0));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Products_OcopStar')
    ALTER TABLE [dbo].[Dim_Products] ADD CONSTRAINT [CK_Products_OcopStar] CHECK ([OcopStar] IS NULL OR ([OcopStar]=(5) OR [OcopStar]=(4) OR [OcopStar]=(3)));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Dim_Regions_Level')
    ALTER TABLE [dbo].[Dim_Regions] ADD CONSTRAINT [CK_Dim_Regions_Level] CHECK ([LevelType]=(2) OR [LevelType]=(1));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_OCOP_Star')
    ALTER TABLE [dbo].[Fact_Product_OCOP_History] ADD CONSTRAINT [CK_OCOP_Star] CHECK ([OcopStar]=(5) OR [OcopStar]=(4) OR [OcopStar]=(3));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Workflow_Status')
    ALTER TABLE [dbo].[Fact_SubmissionWorkflow] ADD CONSTRAINT [CK_Workflow_Status] CHECK ([CurrentStatus]=(9) OR [CurrentStatus]=(3) OR [CurrentStatus]=(2) OR [CurrentStatus]=(1) OR [CurrentStatus]=(0));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_ActiveMonths')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_ActiveMonths] CHECK ([ActiveMonths] IS NULL OR [ActiveMonths]>=(1) AND [ActiveMonths]<=(12));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_ArtisanLabor')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_ArtisanLabor] CHECK ([ArtisanCount]<=[TotalLabor]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_DigitalLevel')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_DigitalLevel] CHECK ([DigitalLevel] IS NULL OR [DigitalLevel]>=(0) AND [DigitalLevel]<=(100));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_ExportImport')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_ExportImport] CHECK (([ExportRate]+[ImportMaterialRate])<=(100));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_ExportRate')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_ExportRate] CHECK ([ExportRate]>=(0) AND [ExportRate]<=(100));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_GrowthRate')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_GrowthRate] CHECK ([GrowthRate] IS NULL OR [GrowthRate]>=(-100) AND [GrowthRate]<=(100));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_ImportRate')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_ImportRate] CHECK ([ImportMaterialRate]>=(0) AND [ImportMaterialRate]<=(100));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_PeriodType')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_PeriodType] CHECK ([PeriodType]=(4) OR [PeriodType]=(3) OR [PeriodType]=(2) OR [PeriodType]=(1));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_Process')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_Process] CHECK ([ProductionProcess] IS NULL OR ([ProductionProcess]=N'Kết hợp' OR [ProductionProcess]=N'Hiện đại' OR [ProductionProcess]=N'Truyền thống'));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_FactVillage_TrainedRate')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [CK_FactVillage_TrainedRate] CHECK ([TrainedLaborRate] IS NULL OR [TrainedLaborRate]>=(0) AND [TrainedLaborRate]<=(100));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Import_Status')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [CK_Import_Status] CHECK ([Status]=(5) OR [Status]=(4) OR [Status]=(3) OR [Status]=(2) OR [Status]=(1));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Staging_Status')
    ALTER TABLE [dbo].[Staging_RawImport] ADD CONSTRAINT [CK_Staging_Status] CHECK ([ValidationStatus]=(3) OR [ValidationStatus]=(2) OR [ValidationStatus]=(1) OR [ValidationStatus]=(0));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sys_Roles_Level')
    ALTER TABLE [dbo].[Sys_Roles] ADD CONSTRAINT [CK_Sys_Roles_Level] CHECK ([Level]=(3) OR [Level]=(2) OR [Level]=(1));
GO
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = N'CK_Sys_Users_DataScope')
    ALTER TABLE [dbo].[Sys_Users] ADD CONSTRAINT [CK_Sys_Users_DataScope] CHECK ([DataScope]=(3) OR [DataScope]=(2) OR [DataScope]=(1));
GO

/* ===================== FOREIGN KEYS ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Agg_Industry_Group')
    ALTER TABLE [dbo].[Agg_By_IndustryGroup] ADD CONSTRAINT [FK_Agg_Industry_Group] FOREIGN KEY ([IndustryGroupId]) REFERENCES [dbo].[Dim_IndustryGroups] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Agg_Type')
    ALTER TABLE [dbo].[Agg_By_VillageType] ADD CONSTRAINT [FK_Agg_Type] FOREIGN KEY ([VillageTypeId]) REFERENCES [dbo].[Dim_VillageTypes] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Artisans_Village')
    ALTER TABLE [dbo].[Dim_Artisans] ADD CONSTRAINT [FK_Artisans_Village] FOREIGN KEY ([CraftVillageId]) REFERENCES [dbo].[Dim_CraftVillages] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Villages_Class')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [FK_Villages_Class] FOREIGN KEY ([ClassificationId]) REFERENCES [dbo].[Dim_Classifications] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Villages_Industry')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [FK_Villages_Industry] FOREIGN KEY ([IndustryGroupId]) REFERENCES [dbo].[Dim_IndustryGroups] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Villages_Region')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [FK_Villages_Region] FOREIGN KEY ([RegionId]) REFERENCES [dbo].[Dim_Regions] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Villages_Type')
    ALTER TABLE [dbo].[Dim_CraftVillages] ADD CONSTRAINT [FK_Villages_Type] FOREIGN KEY ([VillageTypeId]) REFERENCES [dbo].[Dim_VillageTypes] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Products_Village')
    ALTER TABLE [dbo].[Dim_Products] ADD CONSTRAINT [FK_Products_Village] FOREIGN KEY ([CraftVillageId]) REFERENCES [dbo].[Dim_CraftVillages] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Dim_Regions_Parent')
    ALTER TABLE [dbo].[Dim_Regions] ADD CONSTRAINT [FK_Dim_Regions_Parent] FOREIGN KEY ([ParentId]) REFERENCES [dbo].[Dim_Regions] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OCOP_Product')
    ALTER TABLE [dbo].[Fact_Product_OCOP_History] ADD CONSTRAINT [FK_OCOP_Product] FOREIGN KEY ([ProductId]) REFERENCES [dbo].[Dim_Products] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_OCOP_Village')
    ALTER TABLE [dbo].[Fact_Product_OCOP_History] ADD CONSTRAINT [FK_OCOP_Village] FOREIGN KEY ([CraftVillageId]) REFERENCES [dbo].[Dim_CraftVillages] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Workflow_Reject')
    ALTER TABLE [dbo].[Fact_SubmissionWorkflow] ADD CONSTRAINT [FK_Workflow_Reject] FOREIGN KEY ([RejectedBy]) REFERENCES [dbo].[Sys_Users] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Workflow_Tinh')
    ALTER TABLE [dbo].[Fact_SubmissionWorkflow] ADD CONSTRAINT [FK_Workflow_Tinh] FOREIGN KEY ([ApprovedByTinh]) REFERENCES [dbo].[Sys_Users] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Workflow_TW')
    ALTER TABLE [dbo].[Fact_SubmissionWorkflow] ADD CONSTRAINT [FK_Workflow_TW] FOREIGN KEY ([PublishedByTW]) REFERENCES [dbo].[Sys_Users] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Workflow_Village')
    ALTER TABLE [dbo].[Fact_SubmissionWorkflow] ADD CONSTRAINT [FK_Workflow_Village] FOREIGN KEY ([CraftVillageId]) REFERENCES [dbo].[Dim_CraftVillages] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Workflow_Xa')
    ALTER TABLE [dbo].[Fact_SubmissionWorkflow] ADD CONSTRAINT [FK_Workflow_Xa] FOREIGN KEY ([CreatedByXa]) REFERENCES [dbo].[Sys_Users] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Draft_User')
    ALTER TABLE [dbo].[Fact_Village_Draft] ADD CONSTRAINT [FK_Draft_User] FOREIGN KEY ([CreatedByUserId]) REFERENCES [dbo].[Sys_Users] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Env_Village')
    ALTER TABLE [dbo].[Fact_Village_Environment] ADD CONSTRAINT [FK_Env_Village] FOREIGN KEY ([CraftVillageId]) REFERENCES [dbo].[Dim_CraftVillages] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FactVillage_Commune')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [FK_FactVillage_Commune] FOREIGN KEY ([CommuneId]) REFERENCES [dbo].[Dim_Regions] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FactVillage_ExportCat')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [FK_FactVillage_ExportCat] FOREIGN KEY ([ExportCategoryId]) REFERENCES [dbo].[Dim_ExportCategories] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FactVillage_OutputUnit')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [FK_FactVillage_OutputUnit] FOREIGN KEY ([OutputUnitId]) REFERENCES [dbo].[Dim_OutputUnits] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FactVillage_Province')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [FK_FactVillage_Province] FOREIGN KEY ([ProvinceId]) REFERENCES [dbo].[Dim_Regions] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_FactVillage_Village')
    ALTER TABLE [dbo].[Fact_Village_PeriodicMetrics] ADD CONSTRAINT [FK_FactVillage_Village] FOREIGN KEY ([CraftVillageId]) REFERENCES [dbo].[Dim_CraftVillages] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_ImportError_Import')
    ALTER TABLE [dbo].[Import_Error_Log] ADD CONSTRAINT [FK_ImportError_Import] FOREIGN KEY ([ImportBatchId]) REFERENCES [dbo].[Import_History] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Import_Region')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [FK_Import_Region] FOREIGN KEY ([UploadedByRegionId]) REFERENCES [dbo].[Dim_Regions] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Import_User')
    ALTER TABLE [dbo].[Import_History] ADD CONSTRAINT [FK_Import_User] FOREIGN KEY ([UploadedBy]) REFERENCES [dbo].[Sys_Users] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Staging_Import')
    ALTER TABLE [dbo].[Staging_RawImport] ADD CONSTRAINT [FK_Staging_Import] FOREIGN KEY ([ImportBatchId]) REFERENCES [dbo].[Import_History] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Notification_User')
    ALTER TABLE [dbo].[Sys_Notifications] ADD CONSTRAINT [FK_Notification_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Sys_Users] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RefreshToken_User')
    ALTER TABLE [dbo].[Sys_RefreshTokens] ADD CONSTRAINT [FK_RefreshToken_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Sys_Users] ([Id]) ON DELETE CASCADE;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RolePerm_Perm')
    ALTER TABLE [dbo].[Sys_RolePermissions] ADD CONSTRAINT [FK_RolePerm_Perm] FOREIGN KEY ([PermissionId]) REFERENCES [dbo].[Sys_Permissions] ([Id]) ON DELETE CASCADE;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_RolePerm_Role')
    ALTER TABLE [dbo].[Sys_RolePermissions] ADD CONSTRAINT [FK_RolePerm_Role] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Sys_Roles] ([Id]) ON DELETE CASCADE;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UserRole_Role')
    ALTER TABLE [dbo].[Sys_UserRoles] ADD CONSTRAINT [FK_UserRole_Role] FOREIGN KEY ([RoleId]) REFERENCES [dbo].[Sys_Roles] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_UserRole_User')
    ALTER TABLE [dbo].[Sys_UserRoles] ADD CONSTRAINT [FK_UserRole_User] FOREIGN KEY ([UserId]) REFERENCES [dbo].[Sys_Users] ([Id]) ON DELETE CASCADE;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_Sys_Users_Region')
    ALTER TABLE [dbo].[Sys_Users] ADD CONSTRAINT [FK_Sys_Users_Region] FOREIGN KEY ([RegionId]) REFERENCES [dbo].[Dim_Regions] ([Id]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HangFire_JobParameter_Job')
    ALTER TABLE [HangFire].[JobParameter] ADD CONSTRAINT [FK_HangFire_JobParameter_Job] FOREIGN KEY ([JobId]) REFERENCES [HangFire].[Job] ([Id]) ON DELETE CASCADE ON UPDATE CASCADE;
GO
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_HangFire_State_Job')
    ALTER TABLE [HangFire].[State] ADD CONSTRAINT [FK_HangFire_State_Job] FOREIGN KEY ([JobId]) REFERENCES [HangFire].[Job] ([Id]) ON DELETE CASCADE ON UPDATE CASCADE;
GO

/* ===================== INDEXES ===================== */
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Agg_Period_Level' AND object_id = OBJECT_ID(N'[dbo].[Agg_Village_TimeSeries]'))
    CREATE NONCLUSTERED INDEX [IX_Agg_Period_Level] ON [dbo].[Agg_Village_TimeSeries] ([Period], [RegionLevel], [RegionId]) INCLUDE ([TotalVillages], [TotalRevenue], [TotalLabor]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Artisans_Village' AND object_id = OBJECT_ID(N'[dbo].[Dim_Artisans]'))
    CREATE NONCLUSTERED INDEX [IX_Artisans_Village] ON [dbo].[Dim_Artisans] ([CraftVillageId], [IsActive]) INCLUDE ([FullName], [ArtisanLevel]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Villages_Region' AND object_id = OBJECT_ID(N'[dbo].[Dim_CraftVillages]'))
    CREATE NONCLUSTERED INDEX [IX_Villages_Region] ON [dbo].[Dim_CraftVillages] ([RegionId], [Status]) INCLUDE ([VillageCode], [Name], [VillageTypeId], [IndustryGroupId]);
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'UX_Dim_CraftVillages_IdentifierCode' AND object_id = OBJECT_ID(N'[dbo].[Dim_CraftVillages]'))
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Dim_CraftVillages_IdentifierCode] ON [dbo].[Dim_CraftVillages] ([IdentifierCode]) WHERE [IdentifierCode] IS NOT NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Villages_Type' AND object_id = OBJECT_ID(N'[dbo].[Dim_CraftVillages]'))
    CREATE NONCLUSTERED INDEX [IX_Villages_Type] ON [dbo].[Dim_CraftVillages] ([VillageTypeId], [Status]) INCLUDE ([Name], [RegionId]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Products_Village' AND object_id = OBJECT_ID(N'[dbo].[Dim_Products]'))
    CREATE NONCLUSTERED INDEX [IX_Products_Village] ON [dbo].[Dim_Products] ([CraftVillageId], [IsActive]) INCLUDE ([Name], [OcopStar]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Regions_Parent' AND object_id = OBJECT_ID(N'[dbo].[Dim_Regions]'))
    CREATE NONCLUSTERED INDEX [IX_Regions_Parent] ON [dbo].[Dim_Regions] ([ParentId], [LevelType], [IsActive]) INCLUDE ([RegionCode], [Name]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'CCI_Fact_Village' AND object_id = OBJECT_ID(N'[dbo].[Fact_Village_PeriodicMetrics]'))
    CREATE NONCLUSTERED COLUMNSTORE INDEX [CCI_Fact_Village] ON [dbo].[Fact_Village_PeriodicMetrics] ([ProvinceId], [CommuneId], [CraftVillageId], [ReportPeriod], [PeriodType], [Revenue], [TotalLabor], [HouseholdCount], [EnterpriseCount], [ExportRate], [TrainedLaborRate], [DigitalLevel], [AvgIncome]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Fact_Commune_Period' AND object_id = OBJECT_ID(N'[dbo].[Fact_Village_PeriodicMetrics]'))
    CREATE NONCLUSTERED INDEX [IX_Fact_Commune_Period] ON [dbo].[Fact_Village_PeriodicMetrics] ([CommuneId], [ReportPeriod], [PeriodType]) INCLUDE ([Revenue], [TotalLabor], [HouseholdCount]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Fact_Province_Period' AND object_id = OBJECT_ID(N'[dbo].[Fact_Village_PeriodicMetrics]'))
    CREATE NONCLUSTERED INDEX [IX_Fact_Province_Period] ON [dbo].[Fact_Village_PeriodicMetrics] ([ProvinceId], [ReportPeriod], [PeriodType]) INCLUDE ([Revenue], [TotalLabor], [HouseholdCount], [EnterpriseCount], [ExportRate], [IsEffective]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Fact_Village' AND object_id = OBJECT_ID(N'[dbo].[Fact_Village_PeriodicMetrics]'))
    CREATE NONCLUSTERED INDEX [IX_Fact_Village] ON [dbo].[Fact_Village_PeriodicMetrics] ([CraftVillageId], [ReportPeriod] DESC) INCLUDE ([Revenue], [TotalLabor], [ActiveMonths]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Audit_User_Time' AND object_id = OBJECT_ID(N'[dbo].[Sys_AuditLog]'))
    CREATE NONCLUSTERED INDEX [IX_Audit_User_Time] ON [dbo].[Sys_AuditLog] ([UserId], [CreatedAt] DESC) INCLUDE ([Action], [EntityName], [EntityId]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Notification_User_Read' AND object_id = OBJECT_ID(N'[dbo].[Sys_Notifications]'))
    CREATE NONCLUSTERED INDEX [IX_Notification_User_Read] ON [dbo].[Sys_Notifications] ([UserId], [IsRead], [CreatedAt] DESC) INCLUDE ([Type], [Title], [EntityType], [EntityId]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_RefreshToken_User' AND object_id = OBJECT_ID(N'[dbo].[Sys_RefreshTokens]'))
    CREATE NONCLUSTERED INDEX [IX_RefreshToken_User] ON [dbo].[Sys_RefreshTokens] ([UserId], [ExpiresAt] DESC) INCLUDE ([RevokedAt]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Users_Region' AND object_id = OBJECT_ID(N'[dbo].[Sys_Users]'))
    CREATE NONCLUSTERED INDEX [IX_Users_Region] ON [dbo].[Sys_Users] ([RegionId], [DataScope], [IsActive]) INCLUDE ([Username], [FullName], [Email]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HangFire_AggregatedCounter_ExpireAt' AND object_id = OBJECT_ID(N'[HangFire].[AggregatedCounter]'))
    CREATE NONCLUSTERED INDEX [IX_HangFire_AggregatedCounter_ExpireAt] ON [HangFire].[AggregatedCounter] ([ExpireAt]) WHERE ([ExpireAt] IS NOT NULL);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HangFire_Hash_ExpireAt' AND object_id = OBJECT_ID(N'[HangFire].[Hash]'))
    CREATE NONCLUSTERED INDEX [IX_HangFire_Hash_ExpireAt] ON [HangFire].[Hash] ([ExpireAt]) WHERE ([ExpireAt] IS NOT NULL);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HangFire_Job_ExpireAt' AND object_id = OBJECT_ID(N'[HangFire].[Job]'))
    CREATE NONCLUSTERED INDEX [IX_HangFire_Job_ExpireAt] ON [HangFire].[Job] ([ExpireAt]) INCLUDE ([StateName]) WHERE ([ExpireAt] IS NOT NULL);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HangFire_Job_StateName' AND object_id = OBJECT_ID(N'[HangFire].[Job]'))
    CREATE NONCLUSTERED INDEX [IX_HangFire_Job_StateName] ON [HangFire].[Job] ([StateName]) WHERE ([StateName] IS NOT NULL);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HangFire_List_ExpireAt' AND object_id = OBJECT_ID(N'[HangFire].[List]'))
    CREATE NONCLUSTERED INDEX [IX_HangFire_List_ExpireAt] ON [HangFire].[List] ([ExpireAt]) WHERE ([ExpireAt] IS NOT NULL);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HangFire_Server_LastHeartbeat' AND object_id = OBJECT_ID(N'[HangFire].[Server]'))
    CREATE NONCLUSTERED INDEX [IX_HangFire_Server_LastHeartbeat] ON [HangFire].[Server] ([LastHeartbeat]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HangFire_Set_ExpireAt' AND object_id = OBJECT_ID(N'[HangFire].[Set]'))
    CREATE NONCLUSTERED INDEX [IX_HangFire_Set_ExpireAt] ON [HangFire].[Set] ([ExpireAt]) WHERE ([ExpireAt] IS NOT NULL);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HangFire_Set_Score' AND object_id = OBJECT_ID(N'[HangFire].[Set]'))
    CREATE NONCLUSTERED INDEX [IX_HangFire_Set_Score] ON [HangFire].[Set] ([Key], [Score]);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_HangFire_State_CreatedAt' AND object_id = OBJECT_ID(N'[HangFire].[State]'))
    CREATE NONCLUSTERED INDEX [IX_HangFire_State_CreatedAt] ON [HangFire].[State] ([CreatedAt]);
GO

/* ===================== END OF SCHEMA ===================== */
