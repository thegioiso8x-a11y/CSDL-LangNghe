using LangNghe.Domain.Entities;
using LangNghe.Infrastructure.Persistence;

namespace LangNghe.Tests.TestSupport;

/// <summary>
/// Dữ liệu mẫu dùng chung: 2 tỉnh, 3 xã, 3 làng nghề.
/// </summary>
public static class TestData
{
    public const int Province1Id = 1;
    public const int Province2Id = 2;
    public const int Commune1Id = 11;
    public const int Commune2Id = 12;
    public const int Commune3Id = 21;
    public const int Village1Id = 101;
    public const int Village2Id = 102;
    public const int Village3Id = 103;

    public static void SeedRegions(LangNgheDbContext db)
    {
        db.Regions.AddRange(
            new Region { Id = Province1Id, RegionCode = "01", Name = "Tỉnh Một", LevelType = 1, IsActive = true },
            new Region { Id = Province2Id, RegionCode = "02", Name = "Tỉnh Hai", LevelType = 1, IsActive = true },
            new Region { Id = Commune1Id, RegionCode = "01111", Name = "Xã Một", LevelType = 2, ParentId = Province1Id, IsActive = true, RegionType = "Xã" },
            new Region { Id = Commune2Id, RegionCode = "01222", Name = "Xã Hai", LevelType = 2, ParentId = Province1Id, IsActive = true, RegionType = "Xã" },
            new Region { Id = Commune3Id, RegionCode = "02111", Name = "Xã Ba", LevelType = 2, ParentId = Province2Id, IsActive = true, RegionType = "Xã" });
        db.SaveChanges();
    }

    public static void SeedVillages(LangNgheDbContext db)
    {
        db.CraftVillages.AddRange(
            new CraftVillage { Id = Village1Id, VillageCode = "019901", Name = "Làng Một", RegionId = Commune1Id, RowVersion = new byte[] { 1 } },
            new CraftVillage { Id = Village2Id, VillageCode = "019902", Name = "Làng Hai", RegionId = Commune2Id, RowVersion = new byte[] { 1 } },
            new CraftVillage { Id = Village3Id, VillageCode = "029901", Name = "Làng Ba", RegionId = Commune3Id, RowVersion = new byte[] { 1 } });
        db.SaveChanges();
    }

    public static void SeedData(LangNgheDbContext db)
    {
        SeedRegions(db);
        SeedVillages(db);
    }

    public static void SeedCatalogs(LangNgheDbContext db)
    {
        db.Classifications.Add(new Classification { Id = 1, Code = "CL1", Name = "Phân loại 1", SortOrder = 1 });
        db.VillageTypes.Add(new VillageType { Id = 1, Code = "VT1", Name = "Loại hình 1", IsActive = true });
        db.IndustryGroups.Add(new IndustryGroup { Id = 1, Code = "IG1", Name = "Nhóm ngành 1", IsActive = true });
        db.OutputUnits.Add(new OutputUnit { Id = 1, Code = "OU1", Name = "Cái", IsActive = true });
        db.ExportCategories.Add(new ExportCategory { Id = 1, Code = "EC1", Name = "Nhóm XK 1", IsActive = true });
        db.SaveChanges();
    }

    /// <summary>Seed cấu hình Import_TemplateConfig cho V1_MINIMAL (11 cột theo tài liệu dự án).</summary>
    public static void SeedImportConfigs(LangNgheDbContext db)
    {
        var configs = new (int Order, string Field, string Header, string Type, bool Required)[]
        {
            (1, "VillageCode", "Ma lang nghe", "string", true),
            (2, "Name", "Ten lang nghe", "string", true),
            (3, "RegionId", "Ma xa", "int", true),
            (4, "RecognitionDate", "Ngay cong nhan", "datetime", true),
            (5, "RecognitionDecision", "Quyet dinh", "string", true),
            (6, "ClassificationId", "Phan loai", "int", true),
            (7, "VillageTypeId", "Loai hinh", "int", true),
            (8, "IndustryGroupId", "Nhom nganh", "int", true),
            (9, "Address", "Dia chi", "string", false),
            (10, "NeedRestoration", "Can phuc hoi", "bool", false),
            (11, "Status", "Trang thai", "int", false),
            (12, "OutputUnitId", "Don vi tinh", "int", false),
            (13, "ExportCategoryId", "Nhom mat hang xuat", "int", false),
        };

        foreach (var config in configs)
        {
            db.ImportTemplateConfigs.Add(new ImportTemplateConfig
            {
                TemplateCode = "V1_MINIMAL",
                FieldName = config.Field,
                ExcelColumnHeader = config.Header,
                FieldOrder = config.Order,
                DataType = config.Type,
                IsRequired = config.Required,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            });
        }

        db.SaveChanges();
    }

    /// <summary>Seed cấu hình Import_TemplateConfig cho MONTHLY (7 cột theo tài liệu dự án).</summary>
    public static void SeedMonthlyImportConfigs(LangNgheDbContext db)
    {
        var configs = new (int Order, string Field, string Header, string Type, bool Required)[]
        {
            (1, "VillageCode", "Ma lang nghe", "string", true),
            (2, "ReportPeriod", "Ky bao cao", "string", true),
            (3, "Revenue", "Doanh thu", "decimal", true),
            (4, "TotalLabor", "Tong lao dong", "int", true),
            (5, "HouseholdCount", "So ho", "int", true),
            (6, "Output", "San luong", "decimal", false),
            (7, "GrowthRate", "Ty le tang truong", "decimal", false),
        };

        foreach (var config in configs)
        {
            db.ImportTemplateConfigs.Add(new ImportTemplateConfig
            {
                TemplateCode = "MONTHLY",
                FieldName = config.Field,
                ExcelColumnHeader = config.Header,
                FieldOrder = config.Order,
                DataType = config.Type,
                IsRequired = config.Required,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
            });
        }

        db.SaveChanges();
    }
}
