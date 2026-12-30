-- ============================================================
-- Bổ sung cột IdentifierCode (mã định danh tự sinh) cho Dim_CraftVillages.
-- Format: {MaTinh:D2}-{MaXa:D5}-{IndustryGroupId}-{STT:D3} (VD: 01-00128-4-001).
-- Giữ nguyên VillageCode và CK_Villages_Code.
-- Idempotent: chạy nhiều lần không lỗi, không tạo trùng.
-- ============================================================
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF COL_LENGTH(N'dbo.Dim_CraftVillages', N'IdentifierCode') IS NULL
BEGIN
    ALTER TABLE dbo.Dim_CraftVillages ADD [IdentifierCode] varchar(30) NULL;
    PRINT N'Đã thêm cột Dim_CraftVillages.IdentifierCode';
END
GO

IF NOT EXISTS (
    SELECT 1 FROM sys.indexes
    WHERE name = N'UX_Dim_CraftVillages_IdentifierCode'
      AND object_id = OBJECT_ID(N'dbo.Dim_CraftVillages')
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX [UX_Dim_CraftVillages_IdentifierCode]
        ON dbo.Dim_CraftVillages ([IdentifierCode])
        WHERE [IdentifierCode] IS NOT NULL;
    PRINT N'Đã tạo filtered unique index UX_Dim_CraftVillages_IdentifierCode';
END
GO

-- Backfill cho các dòng hiện có đủ điều kiện (có địa bàn -> có Tỉnh cha, có Nhóm ngành nghề).
;WITH RowsToFill AS (
    SELECT
        v.Id,
        v.RegionId,
        v.IndustryGroupId,
        xa.RegionCode AS MaXa,
        tinh.RegionCode AS MaTinh,
        ROW_NUMBER() OVER (PARTITION BY v.RegionId, v.IndustryGroupId ORDER BY v.Id) AS Rn
    FROM dbo.Dim_CraftVillages v
    JOIN dbo.Dim_Regions xa ON xa.Id = v.RegionId
    JOIN dbo.Dim_Regions tinh ON tinh.Id = xa.ParentId
    WHERE v.IdentifierCode IS NULL
      AND v.IndustryGroupId IS NOT NULL
      AND xa.RegionCode IS NOT NULL
      AND LEN(xa.RegionCode) BETWEEN 1 AND 5
      AND xa.RegionCode NOT LIKE N'%[^0-9]%'
      AND tinh.RegionCode IS NOT NULL
      AND LEN(tinh.RegionCode) BETWEEN 1 AND 2
      AND tinh.RegionCode NOT LIKE N'%[^0-9]%'
),
Offsets AS (
    SELECT
        v.RegionId,
        v.IndustryGroupId,
        ISNULL(MAX(TRY_CONVERT(int, PARSENAME(REPLACE(v.IdentifierCode, '-', '.'), 1))), 0) AS BaseStt
    FROM dbo.Dim_CraftVillages v
    WHERE v.IdentifierCode IS NOT NULL
    GROUP BY v.RegionId, v.IndustryGroupId
)
UPDATE r
SET r.IdentifierCode = CONCAT(
        RIGHT('00' + r.MaTinh, 2), '-',
        RIGHT('00000' + r.MaXa, 5), '-',
        r.IndustryGroupId, '-',
        FORMAT(r.Rn + ISNULL(o.BaseStt, 0), '000'))
FROM RowsToFill r
LEFT JOIN Offsets o ON o.RegionId = r.RegionId AND o.IndustryGroupId = r.IndustryGroupId;
GO
