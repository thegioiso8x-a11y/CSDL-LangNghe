# ⚠️ 43 BUG ĐÃ FIX — TRÁNH LẶP LẠI

| # | Bug | Fix |
|---|---|---|
| 1 | `UserConfiguration.Username` max 50 | → 100 (schema) |
| 2 | `PasswordHash` max 255 | → 500 (schema) |
| 3 | `FullName/Email` max 100 | → 255 |
| 4 | Property `PhoneNumber` | → `Phone` |
| 5 | EF shadow FK `RegionId1` | `.WithMany()` → `.WithMany(x => x.Users)` |
| 6 | EF shadow FK `CraftVillageId1` trên Fact | Xoá collection `VillagePeriodicMetrics` khỏi `ExportCategory` + `OutputUnit` — vì 2 navigation KHÔNG được share 1 collection |
| 7 | `IsEffective` computed SQL trả INT nhưng entity `byte?` | Đổi entity + DTO sang `int?` |
| 8 | `PagedResult<T>` không có constructor | Thêm `(List<T>, page, pageSize, totalCount)` |
| 9 | `GetVillageListQuery` truyền sai thứ tự args | Fix: `(items, filter.Page, filter.PageSize, totalItems)` |
| 10 | Namespace `LangNghe.Application.Exceptions` không tồn tại | Đổi thành `LangNghe.Domain.Exceptions` |
| 11 | Handler truy cập `request.Field` | Đổi thành `request.Dto.Field` |
| 12 | `ApiResponse<XxxDto>.Ok(pagedResult)` | GetList dùng `ApiResponse<PagedResult<XxxDto>>`, GetById dùng `ApiResponse<XxxDto>` |
| 13 | Handler Application dùng `LangNgheDbContext` trực tiếp | Tạo `ILangNgheDbContext` ở Domain, DI đăng ký scoped |
| 14 | `IDateTimeProvider` chưa đăng ký DI | Tạo `DateTimeProvider` + `AddSingleton<IDateTimeProvider, DateTimeProvider>()` |
| 15 | Serilog chỉ ghi file → tưởng API treo | Log ở `src/LangNghe.API/logs/langnghe-YYYYMMDD.log` |
| 16 | `DateTime.Now` trong ArtisanValidators | → `DateTime.UtcNow` |
| 17 | `System.UnauthorizedAccessException` trong Approve/SaveDraft | → `ForbiddenException` / `UnauthorizedException` từ Domain |
| 18 | EF shadow FK `RegionId` trên Import_History | `.WithMany()` → `.WithMany(x => x.ImportHistories)` |
| 19 | EF shadow FK `IndustryGroupId1`/`VillageTypeId1`/`RegionId1` trên Agg | `.WithMany(x => x.Collection)` cho cả 3 |
| 20 | EF shadow FK `ProductId1` trên ProductOcopHistory | `.WithMany(x => x.ProductOcopHistories)` |
| 21 | `SubmitDraftCommand` không tạo SubmissionWorkflow | Tách riêng: Submit API phải gọi `POST /submissions/submit` |
| 22 | 3 SaveChangesAsync rải rác trong Import → partial state | Gộp còn 2 (Failed early + final), rollback tự động |
| 23 | `GetDashboardMetricsQuery` không validate DataScope | Chặn user Tỉnh/Xã xem vùng khác |
| 24 | MapLibre báo lỗi `Worker failed to load` trên Vite | Chuyển sang nhúng thư viện qua CDN (`window.maplibregl`) thay vì import NPM. |
| 25 | Bản đồ xám hoặc xẹp chiều cao 0px trong Ant Form | Gọi `map.resize()` trong `setTimeout` + set `minHeight: 400px` cho container. |
| 26 | White Screen toàn trang do AI tự đổi Named Export thành Default Export | Kiểm tra chéo bằng `grep` giữa file export và file import. |
| 27 | Lỗi AbortError của MapLibre khi React StrictMode unmount | Bọc hàm `map.remove()` trong khối `try/catch`. |
| 28 | Captcha Login bị lặp đuôi `= ?` (VD: "5 + 3 = ? = ?") | Bỏ hậu tố `= ?` khi render — captcha API đã trả sẵn chuỗi câu hỏi. |
| 29 | Dashboard không lên số liệu do hàm Rebuild cũ lọc nhầm `IsEffective == 1` | Bỏ filter `IsEffective` khi tổng hợp — làng "không hiệu quả" vẫn phải cộng doanh thu/lao động. |
| 30 | Dữ liệu năm bị thiếu do hàm Roll-up lỗi "Early Return" và không cộng dồn Tháng lên Năm | Xóa early return; roll-up SUM Tháng/Quý → Năm (`PeriodType = 3`), ưu tiên báo cáo Năm nếu đã có. |
| 31 | API Báo cáo KPI không nhận tham số bộ lọc từ Frontend | `GetVillageStatsQuery` nhận `VillageFilterDto`; endpoint `[FromQuery]`; frontend truyền `filter` + queryKey phụ thuộc filter. |
| 32 | Import Excel lỗi CHECK constraint "CK_Villages_Code" do mã làng nghề > 5 ký tự | Nới lỏng constraint DB (cho phép 5-10 số) |
| 33 | Import Excel lỗi FK constraint do nhập RegionCode bị parse thành Id | Thêm logic map Code -> Id trong ExcelImportService |
| 34 | Rò rỉ dữ liệu (User Tỉnh/Xã thấy dữ liệu tỉnh khác) do Global Query Filter bị cache DataScope | Xóa Global Query Filter, dùng Extension ApplyDataScopeFilter trong tất cả Handler (gồm cả GetById) |
| 35 | Trang danh sách làng nghề hiển thị thừa cột STT, Ảnh, tách Trạng thái/Công bố | Ẩn STT/Ảnh, gộp cột Trạng thái & Công bố |
| 36 | Upload Frontend báo "Vui lòng chọn file" dù đã chọn | Thêm fallback originFileObj hoặc file trong mutation |
| 37 | Dashboard chặn Tỉnh xem Xã thuộc Tỉnh mình | Cập nhật logic check DataScope trong `GetDashboardMetricsQueryHandler`: DataScope=2 được xem RegionId của Tỉnh mình HOẶC các Xã/Phường trực thuộc (kiểm tra qua `ParentId`); DataScope=3 chỉ xem đúng Xã của mình. |
| 38 | Tỉnh không thể Publish hồ sơ | Nới lỏng Policy `VillagePublish` (RequireAssertion: permission HOẶC dataScope 1/2) + Handler cho phép DataScope 1/2 và thêm validate `ValidateVillageAccessAsync` (chỉ publish tỉnh mình). |
| 39 | Lỗi UI khoảng cách nút "Sao chép kì trước" / "Thêm mới" | Thêm `style={{ marginRight: 8 }}` cho nút "Sao chép kỳ trước" trong `List.tsx`. |
| 40 | RBAC thiếu: `ProductsController`/`ArtisansController` không có `[Authorize]`, 4 action đọc của `VillagesController` không có policy | Thêm `[Authorize]` class-level cho Products/Artisans; gắn `[Authorize(Policy = "VillageRead")]` cho các action đọc làng nghề. |
| 41 | IDOR theo địa bàn: Product/Artisan/PeriodicMetric chỉ kiểm tra làng nghề hiện tại, không kiểm tra làng đích khi đổi `CraftVillageId` | Dùng thống nhất `IVillageOwnershipService.ValidateVillageAccessAsync` cho cả nguồn và đích (`UpdateMetricCommand`/`UpdateProductCommand`/`UpdateArtisanCommand`); khi đổi làng nghề thì tính lại `CommuneId`/`ProvinceId`; bỏ alias `ValidateMetricAccessAsync`. |
| 42 | B4: call-site `NotFoundException` truyền message vào ctor `(name, key)` gây sai/lặp nội dung | Thêm ctor `NotFoundException(string message)` và chuẩn hóa call-site theo đúng `(name, key)` hoặc message đã format sẵn. |
| 43 | B5 + Schema: dead code trong `VillageOwnershipService`; `CCI_Fact_Village` sai cú pháp trong `CSDL_LangNghe_Schema_Latest.sql` | Xóa nhánh `myProvince == null` bất khả đạt và `ThenInclude(r => r.Parent)` không dùng; sửa script thành `CREATE NONCLUSTERED COLUMNSTORE INDEX [CCI_Fact_Village] ON ...` (SQL Server 2022). |

## Cập nhật sau danh mục 43 bug

| Hạng mục | Trạng thái hiện tại |
|---|---|
| Fail-closed RBAC/IDOR | Bảo vệ import, workflow, query theo DataScope và ownership làng nghề; dữ liệu thiếu hoặc DataScope không hợp lệ không được mặc định cấp quyền TW. |
| Audit identity | Nhận diện tác nhân audit nhất quán qua HTTP context; không phụ thuộc luồng cũ dễ mất user identity. |
| FileHash | Import lưu SHA-256 để truy vết/tính nhất quán file đã xử lý; các test import kiểm tra hash. |
| GIS feature flag | `GIS_MAP_ENABLED` điều khiển route `/map`, menu và landing page để có thể ẩn/hiện GIS an toàn. |
| Validation chỉ tiêu | Kiểm tra giới hạn theo ràng buộc PeriodicMetric và tránh HTTP 500 khi dữ liệu form không hợp lệ. |
| Xóa làng nghề | Command xóa bổ sung kiểm tra ràng buộc dữ liệu liên quan, tránh lỗi 500 do trạng thái con/trạng thái không hợp lệ. |
| Test suite | Đã có unit, integration, security và E2E trong `tests/LangNghe.Tests/` cùng `tests/run_e2e_test.py`. |

## Nguyên tắc rút ra

1. **KHÔNG share collection** giữa 2 navigation property → EF sinh shadow FK.
2. **Computed column SQL trả INT** — entity phải dùng `int?` không phải `byte?`.
3. **`PagedResult` thứ tự args** phải đúng `(items, page, pageSize, total)`.
4. **Clean Architecture:** Application chỉ dùng interface từ Domain.
5. **Serilog ghi file** — khi debug API, xem `logs/`.


