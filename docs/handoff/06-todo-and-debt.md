# TECH DEBT

## Tech debt còn lại (Giai đoạn 2)

- **NU1903/NU1902**: Không nâng cấp AutoMapper/Newtonsoft/Pkcs ở giai đoạn này để tránh rủi ro.
- **Email notification**: Chờ SMTP server từ Bộ.
- **Kiểm thử**: Unit, integration, security và E2E đã có trong `tests/LangNghe.Tests/` và `tests/run_e2e_test.py`; còn cần duy trì trong CI và mở rộng theo nghiệp vụ mới.
- **Đã xóa**: `DevMigrationController` trước khi bàn giao production.

## Tồn đọng nhẹ (đợt sau)

- **UNIQUE constraints**: `SQL/CSDL_LangNghe_Schema_Latest.sql` chưa có đầy đủ UNIQUE constraint như `01_schema_v3.sql` — cần bổ sung khi dựng DB mới (tránh trùng `VillageCode`, `Username`, `RoleCode`...).
- **`[Authorize]` các controller phụ**: rà soát và bổ sung `[Authorize]`/policy còn thiếu cho các controller chưa được kiểm tra trong đợt vá RBAC.
- **`IUnitOfWork`/`Repository`**: kiểm tra còn được dùng không; nếu không còn reference thì xóa để giảm dead code.
