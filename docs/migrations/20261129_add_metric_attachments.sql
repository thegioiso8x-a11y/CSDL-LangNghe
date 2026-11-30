-- ============================================================
-- Bổ sung cột Attachments (JSON) cho bảng Fact_Village_PeriodicMetrics
-- Lưu danh sách tài liệu đính kèm của chỉ tiêu định kỳ.
-- Idempotent: chạy nhiều lần không lỗi.
-- ============================================================
IF COL_LENGTH('dbo.Fact_Village_PeriodicMetrics', 'Attachments') IS NULL
BEGIN
    ALTER TABLE dbo.Fact_Village_PeriodicMetrics
        ADD Attachments NVARCHAR(MAX) NULL;
END
GO
