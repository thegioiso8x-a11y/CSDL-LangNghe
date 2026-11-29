-- ============================================================
-- Bổ sung cột Attachments (JSON) cho bảng Fact_SubmissionWorkflow
-- Lưu danh sách văn bản/tài liệu đính kèm của đợt báo cáo.
-- Idempotent: chạy nhiều lần không lỗi.
-- ============================================================
IF COL_LENGTH('dbo.Fact_SubmissionWorkflow', 'Attachments') IS NULL
BEGIN
    ALTER TABLE dbo.Fact_SubmissionWorkflow
        ADD Attachments NVARCHAR(MAX) NULL;
END
GO
