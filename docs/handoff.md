# HANDOFF — CSDL LÀNG NGHỀ VIỆT NAM

**Cập nhật:** 02/12/2026 (commit `99f420a`) | **Trạng thái:** ✅ **VERIFIED PASS** (Backend + Frontend + DB + GIS)

> **Kết quả Verify (2026-12-02):**
> - Backend Build: `0 Warning(s)`, `0 Error(s)`.
> - Frontend (tsc + vite build): `0 Error`.
> - Database: 31 bảng, 3 template (V1_FULL 47 cột, V1_MINIMAL 11 cột, MONTHLY 7 cột), 5 roles, 14 permissions. Admin DataScope=1 hoạt động tốt.
>
> **Đã hoàn thành (vá bảo mật + dọn code):**
> - Vá IDOR/RBAC cho Villages, Products, Artisans, PeriodicMetrics — thống nhất dùng `IVillageOwnershipService.ValidateVillageAccessAsync` (kiểm tra cả làng hiện tại và làng đích khi đổi địa bàn/`CraftVillageId`); bỏ alias `ValidateMetricAccessAsync`.
> - Sửa B4 (`NotFoundException`) và B5 (dead code `VillageOwnershipService`).
> - Sửa lỗi cú pháp `CCI_Fact_Village` trong `SQL/CSDL_LangNghe_Schema_Latest.sql`.
> - Tách `frontend/src/api/categories.ts` thành 6 module trong `frontend/src/api/categories/`.

> ⚠️ **CẢNH BÁO DEPLOY — BẮT BUỘC:** chạy `docs/migrations/20261202_grant_village_read_viewers.sql` trên DB hiện hữu **trước hoặc cùng lúc** khi deploy API. Script cấp `VILLAGE.READ` cho `VIEWER_TW`/`VIEWER_TINH`; nếu deploy code trước, tài khoản chỉ-xem sẽ nhận **403** ở các API đọc làng nghề.

Đọc theo thứ tự nếu là AI session mới:

| # | File | Nội dung |
|---|---|---|
| 0 | [00-quick-context.md](handoff/00-quick-context.md) | **ĐỌC TRƯỚC** — Context 5 phút |
| 1 | [01-tech-stack.md](handoff/01-tech-stack.md) | Tech stack + version |
| 2 | [02-database.md](handoff/02-database.md) | DB 31 bảng + admin credentials |
| 3 | [03-architecture.md](handoff/03-architecture.md) | Cấu trúc solution |
| 4 | [04-modules-done.md](handoff/04-modules-done.md) | Module đã xong (chi tiết) |
| 5 | [05-bugs-fixed.md](handoff/05-bugs-fixed.md) | ⚠️ **36 bug** đã fix — tránh lặp |
| 6 | [06-todo-and-debt.md](handoff/06-todo-and-debt.md) | Việc chưa làm |
| 7 | [07-run-guide.md](handoff/07-run-guide.md) | Chạy API + test login |
| 8 | [08-prompt-checklist.md](handoff/08-prompt-checklist.md) | Checklist trước khi prompt |
| 9 | [09-lessons-learned.md](handoff/09-lessons-learned.md) | Bài học từ tester (21 mục) |
