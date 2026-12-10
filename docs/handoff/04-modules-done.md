# MODULE ĐÃ HOÀN THÀNH

## ✅ Auth (100%)

Route `/api/v1/auth`:

| Method | Endpoint | Mô tả |
|---|---|---|
| GET | `/captcha` | Math captcha (a+b hoặc a×b), cache 5 phút |
| POST | `/login` | username/password/captcha → JWT + RefreshToken |
| POST | `/refresh` | Rotate refresh token |
| POST | `/revoke` | Thu hồi token |
| POST | `/change-password` | [Authorize] + revoke all refresh tokens |

Lockout: 5 lần sai / 15 phút.

**JWT claims:** `sub` (UserId), `ClaimTypes.Name` (Username), `dataScope`, `regionId`, `role[]`, `permission[]`.

**Config appsettings.json:**

```json
"Jwt": {
  "SecretKey": "***REDACTED_JWT_KEY***",
  "Issuer": "LangNghe.API",
  "Audience": "LangNghe.Client",
  "AccessTokenMinutes": 60,
  "RefreshTokenDays": 7
}
```

## ✅ 6 Danh mục

| Module | Route | Đặc điểm |
|---|---|---|
| VillageType | `/api/v1/village-types` | Soft delete |
| IndustryGroup | `/api/v1/industry-groups` | Soft delete |
| OutputUnit | `/api/v1/output-units` | Soft, KHÔNG có CreatedAt |
| ExportCategory | `/api/v1/export-categories` | Soft, KHÔNG có CreatedAt |
| Classification | `/api/v1/classifications` | **Hard delete** + check FK |
| Region | `/api/v1/regions` | 2 cấp Tỉnh/Xã, self-ref, `GET /tree` |

## ✅ Village

Route `/api/v1/villages`:

- `GET /` — phân trang, filter đa tiêu chí
- `GET /{id:int}` và `GET /by-code/{code}`
- `POST /` [VillageCreate] — Ownership check
- `PUT /{id:int}` [VillageUpdate] — Optimistic lock qua RowVersion
- `DELETE /{id:int}` [VillageDelete] — Hard delete + check con
- `POST /{id:int}/publish?publish=` [VillagePublish]

**VillageOwnershipService:**

- `ValidateCreateAsync(regionId, villageCode, ct)` — TW: OK; Tỉnh: region.ParentId == userRegionId + 2 số đầu code khớp; Xã: regionId == userRegionId + khớp tỉnh mẹ
- `ValidateVillageAccessAsync(villageId, ct)`
- `ValidateMetricAccessAsync(villageId, ct)` — wrapper

## ✅ Product + Artisan

- `/api/v1/products` — OCOP validate (HasOCOP=true → OcopStar ∈ {3,4,5})
- `/api/v1/artisans` — Phone regex, birth/recognition year range

## ✅ PeriodicMetric (47 chỉ tiêu)

Route `/api/v1/periodic-metrics` (**chú ý Id là `long`**):

- `GET /` — filter theo Village/Province/Commune/Period/Type/IsEffective/Year
- `GET /{id:long}`
- `GET /by-village/{villageId:int}`
- `POST /` [VillageCreate] — auto-fill Commune/Province từ Village
- `PUT /{id:long}` [VillageUpdate]
- `DELETE /{id:long}` [VillageDelete]
- `POST /copy-previous` [VillageCreate] — clone 33 chỉ tiêu từ kỳ gần nhất

**Validators:**

- ExportRate + ImportMaterialRate ≤ 100
- ArtisanCount ≤ TotalLabor
- GrowthRate ∈ [-100, 100]
- ProductionProcess ∈ {Truyền thống, Hiện đại, Kết hợp}

### ✅ Import Excel (Đợt 7) — CẬP NHẬT 2026-11-05
- **Cập nhật (2026-11-12):** Hỗ trợ nhập Mã (RegionCode) thay vì ID, tự động map sang ID khi Import.

**✅ Trạng thái template (đã seed đầy đủ):**
- DB hiện đã có **đủ 3 template** trong bảng `Import_TemplateConfig`: **V1_FULL (47 cột)**, **V1_MINIMAL (11 cột)**, **MONTHLY (7 cột)**.
- Script seed: `docs/migrations/20261105_seed_import_templates.sql` (idempotent — dùng `WHERE NOT EXISTS` theo `(TemplateCode, FieldName)`).
- (Trước đây DB chỉ có V1_MINIMAL — nay đã bổ sung V1_FULL và MONTHLY.)

**Cấu trúc V1_MINIMAL (11 cột, từ `Import_TemplateConfig`):**

| # | Header | FieldName | Type | Req |
|---|---|---|---|---|
| 1 | Ma lang nghe | VillageCode | string | ✅ |
| 2 | Ten lang nghe | Name | string | ✅ |
| 3 | Ma xa | **RegionId** | **int** | ✅ |
| 4 | Ngay cong nhan | RecognitionDate | datetime | ✅ |
| 5 | Quyet dinh | RecognitionDecision | string | ✅ |
| 6 | Phan loai | **ClassificationId** | **int** | ✅ |
| 7 | Loai hinh | **VillageTypeId** | **int** | ✅ |
| 8 | Nhom nganh | **IndustryGroupId** | **int** | ✅ |
| 9 | Dia chi | Address | string | ⬜ |
| 10 | Can phuc hoi | NeedRestoration | bool | ⬜ |
| 11 | Trang thai | Status | int | ⬜ |

**Quan trọng:** Các cột `RegionId/ClassificationId/VillageTypeId/IndustryGroupId` là **INT** (ID nội bộ VD: 1, 8, 35) — KHÔNG phải mã string ("01", "LNTT").

**Chế độ:** MERGE / REPLACE_FULL / INSERT_ONLY / UPDATE_ONLY.

**Endpoints `/api/v1/imports`:**
- `POST /upload` — multipart (file, templateCode, importMode)
- `GET /template?templateCode=` — **tải file Excel mẫu** (xem chi tiết bên dưới)
- `GET /{batchId:guid}/preview` — chi tiết lỗi
- `GET /` — lịch sử (phân trang)
- `POST /{batchId:guid}/rollback` — đánh dấu rollback

**✅ API tải file Excel mẫu — `GET /api/v1/imports/template?templateCode=`** (policy `ImportUpload`):
- Trả `FileContentResult` (.xlsx) qua `IExcelTemplateService.GenerateTemplateAsync`.
- File gồm **2 Sheet**:
  - **Sheet "Hướng dẫn"**: tiêu đề + quy tắc chung + quy tắc dữ liệu + danh sách cột chi tiết (cột A width 80).
  - **Sheet "Dữ liệu"**: dòng 1 là header (in đậm, căn giữa); **cột bắt buộc (`IsRequired`) tô nền hồng nhạt (`XLColor.LightPink`)**, cột không bắt buộc nền trắng; `FreezeRows(1)`; 2 dòng dữ liệu mẫu.
- Frontend: 3 nút tải riêng biệt (V1_FULL / V1_MINIMAL / MONTHLY) trong Modal Upload; lỗi 404 (template chưa cấu hình) hiển thị message thân thiện.

**Rollback tự động:** > 10% dòng lỗi.

**Lưu ý sinh file Excel (openpyxl):**
- Set `wb.properties.created/modified = datetime(2026,1,1)` — KHÔNG gán `None` (gây crash ClosedXML).
- Backend dò Sheet có header khớp config (không lấy Sheet đầu tiên).
### ✅ Dashboard + Agg (Đợt 8)
- **Cập nhật (2026-11-12):** Đã chuyển từ Global Query Filter sang Explicit Filter (ApplyDataScopeFilter) cho tất cả Query Handler (gồm cả GetById) để tránh lỗi cache EF Core.
- Agg rebuild THỦ CÔNG qua `POST /api/v1/aggregation/rebuild` (Hangfire để sau)
- 3 bảng Agg: VillageTimeSeries, IndustryGroupAggregate, VillageTypeAggregate
- Dashboard: 14 chỉ tiêu (từ sheet "Đầu ra tổng")
- Cache 2 tầng: Memory 10s → DB (Redis để sau)
- Export 2 báo cáo Excel: "Đầu ra tổng" + "Đầu ra chi tiết 2" (ClosedXML)
- DataScope validation: user Tỉnh/Xã chỉ xem vùng mình

**✅ FIX logic Rebuild (2026-11-05):**
- `RebuildAllPeriodsAsync` **tự động quét TẤT CẢ các năm** có trong `Fact_Village_PeriodicMetrics` (không chỉ năm hiện tại) → rebuild đủ mọi kỳ.
- **Bỏ qua bộ lọc `IsEffective`** khi tính tổng: làng nghề "không hiệu quả" vẫn được cộng doanh thu/lao động vào tổng báo cáo.
- **Roll-up (cộng dồn) dữ liệu từ Tháng/Quý lên Năm (`PeriodType = 3`)**: với mỗi năm, nếu làng đã có báo cáo Năm thì lấy báo cáo Năm; nếu chỉ có Tháng/Quý thì SUM tất cả lại. Xóa Agg cũ của năm (cả 3 bảng) trước khi ghi mới.
- `RebuildAggCommandHandler` gọi `RebuildAllPeriodsAsync` + `IDashboardCacheService.InvalidateAll()` sau khi rebuild.
- `GetDashboardMetricsQueryHandler`: query linh hoạt theo `periodType` người dùng gửi, có fallback lấy PeriodType bất kỳ của kỳ nếu rỗng; chỉ cache khi có dữ liệu.

### ✅ Audit Log (Đợt 9)
- `AuditLogInterceptor` (SaveChangesInterceptor) + `AuditableEntityInterceptor` cũ
- Ghi CUD + IP + User-Agent + OldValues/NewValues (JSON diff)
- Bỏ qua: AuditLog, Agg tables, Import tables, RefreshToken
- Endpoints `/api/v1/audit-logs`: list, get by id, cleanup (retention ≥ 1)
- Retention 2 năm mặc định
- IHttpContextInfo (Application interface) + HttpContextInfo (Infrastructure impl)

### ✅ Draft + Workflow (Đợt 6D)
- Draft: SaveDraft, SubmitDraft (chỉ flip status — KHÔNG tạo workflow)
- Workflow: Submit riêng qua `POST /api/v1/submissions/submit` (đã có metric kỳ đó)
- Approve (Tỉnh), Reject (Tỉnh), Publish (TW)
- Status: 0 Draft → 1 PendingProvince → 2 ApprovedProvince → 3 Published / 9 Rejected
### ✅ Frontend (Đợt 10 hoàn tất)

Stack: React 19 + TypeScript strict + Vite 8 + Ant Design 6 + MapLibre GL 6 + TanStack Query v5 + RHF/Zod + Zustand + Recharts + dayjs + Oxlint

Cấu trúc `frontend/src/`:
- `api/` — axios instance + API modules (auth, villages, products, artisans, periodicMetrics, workflow, imports, dashboard, auditLogs + shared); danh mục tách thành 6 module trong `api/categories/` (file phẳng `api/categories.ts` đã xóa)
- `components/layout/` — MainLayout (Sider + Header + Dropdown user), ProtectedRoute
- `components/common/` — DataTable, DeleteConfirm, PermissionGate
- `contexts/AuthContext.tsx` — user + token + hasPermission/hasRole/isDataScope
- `hooks/` — useCRUD, useApiError
- `utils/` — storage (localStorage token), format (date/number/currency)
- `pages/` — 15 module pages

Module đã xong:
- 10A: Setup + Vite proxy + Auth (Login/Logout/Refresh token) + MainLayout
- 10B: Profile + đổi mật khẩu + PermissionGate + useApiError
- 10C: 6 Danh mục CRUD (village-types, industry-groups, output-units, export-categories, classifications, regions)
- 10D: Village (dependent dropdown tỉnh/xã, RowVersion) + Product (OCOP validate) + Artisan (Phone/SĐT regex, năm hợp lệ)
- 10E: PeriodicMetric form 7 tab + Copy kỳ trước + Detail modal
- 10F: Draft (auto-save 30s, JSON editor) + Workflow (List/Pending/Detail với action theo DataScope + Status)
- 10G: Import Excel (Upload Dragger, 4 mode, Preview batch, Rollback) — CHỈ frontend, backend đã có
- 10H: Dashboard (9 KPI card + 4 Recharts + FilterBar + RebuildButton + Export Excel) — đã hỗ trợ "Toàn quốc" RegionId=0
- 10I: Audit Log (List + filter + Detail diff JSON + Cleanup)
- 10J: **Landing Page** — giao diện trang chủ mới (`pages/landing/Landing.tsx`), có nút đăng nhập, đã cấu hình **route `/` public** (trước đây `/` redirect về `/dashboard`). Khu vực được bảo vệ vẫn nằm dưới `ProtectedRoute`.
- 10K: **Thẻ KPI thống kê** ở trang Quản lý Làng nghề (`pages/villages/List.tsx`) — 4 thẻ (Tổng số / Đang hoạt động / Chờ duyệt-Nháp / Đã công bố) dùng `Row`/`Col`/`Statistic`; **tự động thay đổi theo bộ lọc hiện tại** (queryKey `['village-stats', filter]`). Backend: `GET /api/v1/villages/stats` nhận cùng `VillageFilterDto` như API list.

Backend bổ sung trong Đợt 10:
- Fix permission policy: 9 policy mới (VillageRead, VillageApprove, ImportUpload, ImportRollback, ReportView, ReportExport, UserManage, AuditView, ConfigManage) + gắn vào 23 endpoints của 5 Controller
- Fix Aggregation Toàn quốc: bỏ FK `FK_VillageTimeSeries_Region` + CHECK constraint mở `RegionLevel IN (0,1,2)` + roll-up trong `AggRebuildService.RebuildTimeSeriesAsync` với weighted average cho AvgIncome/AvgGrowthRate
- `VillageTimeSeriesConfiguration` + `RegionConfiguration` bỏ navigation giữa Agg ↔ Region

### ✅ User Management (UM-1/2/3)

Backend `Features/User/`:
- Queries: GetUserListQuery, GetUserByIdQuery, GetRolesQuery, GetPermissionsQuery
- Commands: CreateUserCommand, UpdateUserCommand, DeleteUserCommand (soft), ResetPasswordCommand, AssignRolesCommand
- Services: UserImportService (INSERT_ONLY / UPDATE_ONLY / UPSERT, preview + import + template)
- Validators: username regex, password, phone VN, DataScope
- Controller: `/api/v1/users` — list/get/roles/permissions/create/update/delete/reset-password/assign-roles/import/preview/import/template
- Policy: UserManage

Frontend `/users`:
- List + filter (keyword, dataScope, region, isActive, roleCode)
- Form tạo/sửa (dependent RegionId khi DataScope != 1)
- ResetPasswordModal
- Import Modal (upload → preview → import + tải template)
- Menu "Người dùng" chỉ hiện nếu user có USER.MANAGE

Đặc điểm:
- Import Excel 8 cột: Username, Password, FullName, Email, Phone, DataScope, RegionCode, RoleCodes
- Preview trước khi import, rollback > 10% lỗi
- Sync UserRoles khi update
- Soft delete (IsActive=false) — không xóa record
- Reset password tự revoke toàn bộ refresh token

### ✅ Hangfire Automation

Project mới `src/LangNghe.Jobs/`:
- 3 recurring jobs:
  * `rebuild-agg-daily` — 2h sáng UTC, gọi `IAggRebuildService.RebuildAllAsync`
  * `cleanup-token-daily` — 3h sáng, xóa refresh token hết hạn > 7 ngày hoặc đã revoke
  * `cleanup-audit-daily` — 4h sáng, xóa audit log cũ > 2 năm
- DependencyInjection extension: `AddHangfireJobs(connStr)` + `ScheduleHangfireJobs()`

API integration:
- `Program.cs` — đăng ký Hangfire + schedule jobs khi app start
- Dashboard `/hangfire` — filter `HangfireDashboardAuthFilter`: Dev cho phép tất cả, Production yêu cầu DataScope=1 (TW)
- Connection dùng `DefaultConnection`

### ✅ Notification in-app (NOT-1/2/4)

**Schema:**
- Bảng `Sys_Notifications` (Id BIGINT, UserId, Title, Message, Type, EntityType, EntityId, LinkUrl, IsRead, ReadAt, CreatedAt)
- Index `IX_Notification_User_Read` (UserId, IsRead, CreatedAt DESC)
- File migration: `docs/migrations/20261014_add_notifications.sql`
- Apply qua endpoint tạm `POST /api/v1/dev/migration/notifications` (chỉ TW)

**Backend `Features/Notifications/`:**
- Entity: `Notification`
- Interface: `INotificationService` (CreateAsync, CreateBulkAsync, CountUnreadAsync)
- Service: `NotificationService` — Add vào context, KHÔNG tự SaveChanges
- Constants: `NotificationTypes` (WorkflowSubmit/Approve/Reject/Publish/System)
- Queries: GetMyNotificationsQuery, GetUnreadCountQuery
- Commands: MarkAsReadCommand, MarkAllAsReadCommand
- Controller: `/api/v1/notifications` — GET list, GET unread-count, POST read, POST read-all
- Chỉ `[Authorize]` (mọi user xem được thông báo của mình)

**Workflow triggers (4 handler):**
- SubmitWorkflowCommand → notify user Tỉnh cùng tỉnh với làng nghề
- ApproveWorkflowCommand → notify người tạo workflow + toàn bộ user TW
- RejectWorkflowCommand → notify người tạo workflow (kèm lý do)
- PublishWorkflowCommand → notify người tạo workflow
- Notification lưu bằng SaveChangesAsync lần 2 (sau nghiệp vụ chính)

**Frontend:**
- `NotificationBell.tsx` — Bell icon + Badge count, polling 30s, dropdown 5 notification mới nhất
- `pages/notifications/List.tsx` — trang danh sách đầy đủ + filter + pagination
- Route `/notifications`
- Tích hợp Bell vào MainLayout (trước dropdown user)

### ✅ GIS (Bản đồ số) — Hoàn tất 100%

- UI bản đồ được điều khiển bằng feature flag `GIS_MAP_ENABLED`; cấu hình hiện tại bật `/map` và các entry điểm GIS trên menu/landing page.
- **GIS-1+2**: Entity có Latitude/Longitude; `NominatimGeocodingService`; API `POST /villages/{id}/geocode` và `POST /villages/geocode-address`; Rate limit 1.1s.
- **GIS-3**: Trang `/map` hiển thị bản đồ toàn cảnh VN (center 106.299, 16.0, zoom 4.5), filter Tỉnh/Loại hình/Keyword, marker đỏ, popup thông tin.
- **GIS-4**: `LocationPicker` trong Form Tạo/Sửa làng nghề; Nút "Tìm tọa độ tự động"; `BatchGeocodeJob` chạy Hangfire 1h sáng hàng ngày.
- **Kiến trúc Frontend MapLibre**: Nhúng CDN vào `index.html`, dùng biến toàn cục `window.maplibregl` để triệt tiêu lỗi Vite Worker/White Screen. Ép `map.resize()` trong `setTimeout` để chống xẹp chiều cao trong Ant Form.

### ✅ Submission Attachments & Province Publish (Đợt 12)

**1. Đính kèm tài liệu khi gửi hồ sơ trình duyệt:**
- Thêm API upload tài liệu: `POST /api/v1/uploads/document` (multipart: `file`, `category`) — hỗ trợ **PDF, DOC, DOCX, XLS, XLSX**, tối đa **20MB/file**. Lưu Local qua `IFileStorageService.SaveDocumentAsync` vào `wwwroot/uploads/{category}/{yyyy}/{MM}/{guid}.{ext}`, trả về URL tương đối.
- Lưu danh sách file dạng **JSON** ở cột `Attachments` (NVARCHAR(MAX)) của bảng `Fact_SubmissionWorkflow` (migration `docs/migrations/20261124_add_submission_attachments.sql`). Cấu trúc mỗi phần tử: `{ fileName, fileUrl, fileSize }`.
- `SubmitWorkflowDto` mở rộng thêm `Attachments` (danh sách `SubmissionAttachmentInputDto`); `SubmitWorkflowCommand` serialize sang JSON khi lưu (cả nhánh tạo mới và cập nhật).
- `GetSubmissionByIdQuery` deserialize JSON → `SubmissionDto.Attachments` (bọc try/catch `JsonException`).
- Frontend: Modal "Gửi trình duyệt" (`pages/submissions/List.tsx`) có `<Upload.Dragger>` upload file → nhận URL → gửi kèm payload. Trang Detail (`pages/submissions/Detail.tsx`) hiển thị danh sách file (tên, kích thước, nút Tải/Xem) để cấp trên xác thực trước khi Duyệt/Từ chối.

**2. Mở quyền Publish cho DataScope=2 (Tỉnh):**
- Policy `VillagePublish` (`Program.cs`) đổi sang `RequireAssertion`: cho phép có permission `VILLAGE.PUBLISH` **HOẶC** `dataScope` claim = `1`/`2`.
- `PublishWorkflowCommandHandler` + `PublishVillageCommandHandler`: cho phép DataScope `1` và `2`; khi DataScope=2 **bắt buộc** gọi `ValidateVillageAccessAsync` để đảm bảo Tỉnh A không publish dữ liệu Tỉnh B (ném `ForbiddenException` nếu sai vùng). Không thay đổi luồng Status/Workflow.

**3. Hiển thị đầy đủ 47 chỉ tiêu trong hồ sơ trình duyệt:**
- `SubmissionDto` thêm `PeriodicMetric` (kiểu `MetricDto`). `GetSubmissionByIdQuery` truy vấn `VillagePeriodicMetrics` theo `CraftVillageId` + `ReportPeriod` của hồ sơ, map đầy đủ 47 chỉ tiêu.
- Frontend: component read-only `pages/periodic-metrics/MetricReadOnlyView.tsx` (7 nhóm Descriptions) render trong trang Detail hồ sơ.

**4. Nút "Gửi trình duyệt" ở danh sách Chỉ tiêu định kỳ:**
- `MetricListDto` thêm `WorkflowStatus` (byte) — lấy từ `SubmissionWorkflows` theo (CraftVillageId, ReportPeriod); chưa có workflow → 0 (Draft).
- Frontend `pages/periodic-metrics/List.tsx`: nút "Gửi trình duyệt" chỉ hiện khi `workflowStatus` = 0 (Draft) hoặc 9 (Rejected); gọi `POST /api/v1/submissions/submit`, thông báo + refetch.

## 🐳 Lưu ý Deploy Docker
- Bắt buộc dùng lệnh `docker compose build --no-cache api` khi deploy có thay đổi logic Query/Bảo mật.
