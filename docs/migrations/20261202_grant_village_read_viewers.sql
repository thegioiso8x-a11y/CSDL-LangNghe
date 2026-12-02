-- ============================================================
-- Cấp quyền VILLAGE.READ cho các vai trò chỉ-xem (VIEWER_TW, VIEWER_TINH).
-- Cần thiết để policy "VillageRead" trên các API đọc làng nghề
-- không khóa các tài khoản chỉ xem.
-- Idempotent: chạy nhiều lần không lỗi, không nhân đôi bản ghi.
-- ============================================================
INSERT INTO dbo.Sys_RolePermissions (RoleId, PermissionId, GrantedAt)
SELECT r.Id, p.Id, SYSUTCDATETIME()
FROM dbo.Sys_Roles r
CROSS JOIN dbo.Sys_Permissions p
WHERE r.Code IN ('VIEWER_TW', 'VIEWER_TINH')
  AND p.Code = 'VILLAGE.READ'
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.Sys_RolePermissions rp
      WHERE rp.RoleId = r.Id AND rp.PermissionId = p.Id
  );
GO
