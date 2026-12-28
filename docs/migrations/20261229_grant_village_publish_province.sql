-- ============================================================
-- Cấp quyền VILLAGE.PUBLISH (và đảm bảo có VILLAGE.APPROVE) cho vai trò cấp Tỉnh (SO_NN).
-- Cho phép tài khoản Tỉnh (DataScope = 2) Duyệt / Từ chối / Công bố trực tiếp trên danh sách
-- theo đúng phạm vi địa bàn (kiểm tra RegionId/Region.ParentId ở handler).
-- Idempotent: chạy nhiều lần không lỗi, không nhân đôi bản ghi.
-- ============================================================
INSERT INTO dbo.Sys_RolePermissions (RoleId, PermissionId, GrantedAt)
SELECT r.Id, p.Id, SYSUTCDATETIME()
FROM dbo.Sys_Roles r
CROSS JOIN dbo.Sys_Permissions p
WHERE r.Code = 'SO_NN'
  AND p.Code IN ('VILLAGE.APPROVE', 'VILLAGE.PUBLISH')
  AND NOT EXISTS (
      SELECT 1
      FROM dbo.Sys_RolePermissions rp
      WHERE rp.RoleId = r.Id AND rp.PermissionId = p.Id
  );
GO
