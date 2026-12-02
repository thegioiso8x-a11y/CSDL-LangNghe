# Copilot Instructions — CSDL Làng Nghề

## 1. Quy tắc bắt buộc
- **Không đoán mò:** Đọc file thực tế (Entity, Handler, DTO) trước khi sửa. Không bịa tên property.
- **Giữ chặt phạm vi:** Chỉ sửa đúng file được yêu cầu, không tự thêm thư viện ngoài stack.
- **Nghiệm thu:** Code sửa xong phải pass `dotnet build LangNghe.sln --nologo -v quiet` (0 errors) và `npx tsc -b` + `npm run build` + `npx oxlint` (0 errors).

## 2. Backend (.NET 10 + EF Core 10 + SQL Server 2022)
- Handler dùng `request.Dto.Field` (không dùng `request.Field`); luôn dùng `DateTime.UtcNow`.
- Exceptions: chỉ dùng trong `LangNghe.Domain.Exceptions`.
- DbContext: chỉ inject `ILangNgheDbContext`; cấu hình EF dùng `.WithMany(x => x.Collection)` tránh shadow FK.
- Response: `ApiResponse<PagedResult<Dto>>` cho GetList; `ApiResponse<Dto>` cho GetById.
- **Bảo mật & DataScope:**
  - Tuyệt đối KHÔNG dùng Global Query Filter trong DbContext.
  - Mọi Query (kể cả `GetById`) phải gọi `ApplyDataScopeFilter(_currentUserService)`.
  - Mọi Command ghi trên Làng nghề, Sản phẩm, Nghệ nhân, Chỉ tiêu định kỳ phải gọi `IVillageOwnershipService.ValidateVillageAccessAsync` (Update có đổi làng/địa bàn phải kiểm tra cả nguồn lẫn đích).
- **DB & Migration:** Quản lý bằng script SQL tay (không tạo EF Migration). Schema gốc là `SQL/CSDL_LangNghe_Schema_Latest.sql`; script nâng cấp đặt trong `docs/migrations/` và phải idempotent.
- **Import Excel:** Cột địa bàn có thể là `RegionCode` (`"01576"`) hoặc `Id` (`1576`) → phải map Code → ID trước khi lưu, không để văng 500 FK.

## 3. Frontend (React 19 + TypeScript Strict + Ant Design 6 + Vite + Oxlint)
- TypeScript strict mode; 6 API danh mục tách riêng trong `frontend/src/api/categories/`.
- Bản đồ: KHÔNG dùng `react-map-gl` và KHÔNG `import maplibregl from 'maplibre-gl'`; dùng `const maplibregl = (window as any).maplibregl;`, container có `style={{ minHeight: '400px' }}` và gọi `setTimeout(() => map.current?.resize(), 200)`.
- Axios Interceptor: gặp `401 Unauthorized` phải tự xóa token và điều hướng về `/login`.

## 4. Docker & Deploy
- Khi có thay đổi về Query hoặc Bảo mật, bắt buộc build lại bằng `docker compose build --no-cache api`.
