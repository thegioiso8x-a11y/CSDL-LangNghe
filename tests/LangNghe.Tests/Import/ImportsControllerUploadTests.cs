using FluentAssertions;
using LangNghe.API.Controllers;
using LangNghe.Application.Common;
using LangNghe.Application.Features.Import.Constants;
using LangNghe.Application.Features.Import.Dtos;
using LangNghe.Application.Features.Import.Interfaces;
using LangNghe.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace LangNghe.Tests.Import;

public class ImportsControllerUploadTests
{
    [Fact]
    public async Task Upload_returns_failure_response_when_import_exceeds_error_threshold()
    {
        var failedResult = new ImportResultDto(
            Guid.NewGuid(), 10, 0, 10, 0, ImportStatus.Failed, "Import thất bại do vượt ngưỡng lỗi 10%");
        var controller = CreateController(failedResult);

        var actionResult = await controller.Upload(CreateRequest(), CancellationToken.None);

        var okResult = actionResult.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse<ImportResultDto>>().Subject;

        response.Success.Should().BeFalse();
        response.Message.Should().Be("Import thất bại do vượt ngưỡng lỗi 10%");
        response.Errors.Should().Contain("Import thất bại do vượt ngưỡng lỗi 10%");
        response.Data.Should().BeSameAs(failedResult);
    }

    [Fact]
    public async Task Upload_returns_success_response_when_import_completes()
    {
        var completedResult = new ImportResultDto(
            Guid.NewGuid(), 10, 10, 0, 0, ImportStatus.Completed, null);
        var controller = CreateController(completedResult);

        var actionResult = await controller.Upload(CreateRequest(), CancellationToken.None);

        var okResult = actionResult.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<ApiResponse<ImportResultDto>>().Subject;

        response.Success.Should().BeTrue();
        response.Message.Should().Be("Import thành công");
        response.Data.Should().BeSameAs(completedResult);
    }

    [Fact]
    public async Task Upload_rejects_empty_file()
    {
        var controller = CreateController(new ImportResultDto(Guid.NewGuid(), 0, 0, 0, 0, ImportStatus.Completed, null));
        var request = CreateRequest(fileName: "empty.xlsx", length: 0);

        var act = () => controller.Upload(request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*File không được trống*");
    }

    [Fact]
    public async Task Upload_rejects_file_larger_than_20mb()
    {
        var controller = CreateController(new ImportResultDto(Guid.NewGuid(), 0, 0, 0, 0, ImportStatus.Completed, null));
        var request = CreateRequest(length: 20 * 1024 * 1024 + 1);

        var act = () => controller.Upload(request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*20MB*");
    }

    [Fact]
    public async Task Upload_rejects_non_excel_extension()
    {
        var controller = CreateController(new ImportResultDto(Guid.NewGuid(), 0, 0, 0, 0, ImportStatus.Completed, null));
        var request = CreateRequest(fileName: "data.csv");

        var act = () => controller.Upload(request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Chỉ hỗ trợ file Excel*");
    }

    [Fact]
    public async Task Upload_rejects_unknown_template_code()
    {
        var controller = CreateController(new ImportResultDto(Guid.NewGuid(), 0, 0, 0, 0, ImportStatus.Completed, null));
        var request = CreateRequest(templateCode: "UNKNOWN");

        var act = () => controller.Upload(request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Template code không hợp lệ*");
    }

    [Fact]
    public async Task Upload_rejects_unknown_import_mode()
    {
        var controller = CreateController(new ImportResultDto(Guid.NewGuid(), 0, 0, 0, 0, ImportStatus.Completed, null));
        var request = CreateRequest(importMode: "UPSERT_ALL");

        var act = () => controller.Upload(request, CancellationToken.None);

        await act.Should().ThrowAsync<BusinessException>().WithMessage("*Import mode không hợp lệ*");
    }

    private static ImportsController CreateController(ImportResultDto result)
        => new(null!, new StubExcelImportService(result), null!);

    private static UploadImportRequest CreateRequest(
        string fileName = "import.xlsx",
        long length = 3,
        string templateCode = ImportTemplateCode.V1_MINIMAL,
        string importMode = ImportMode.MERGE)
    {
        var file = new FormFile(new MemoryStream([1, 2, 3]), 0, length, "file", fileName);
        return new UploadImportRequest
        {
            File = file,
            TemplateCode = templateCode,
            ImportMode = importMode,
        };
    }

    private sealed class StubExcelImportService : IExcelImportService
    {
        private readonly ImportResultDto _result;

        public StubExcelImportService(ImportResultDto result) => _result = result;

        public Task<List<Dictionary<string, object?>>> ParseAsync(Stream stream, string templateCode, CancellationToken ct)
            => throw new NotSupportedException();

        public Task<ImportResultDto> ImportAsync(
            Stream stream,
            string fileName,
            long fileSizeBytes,
            string templateCode,
            string importMode,
            CancellationToken ct)
            => Task.FromResult(_result);

        public Task<List<ImportPreviewRowDto>> PreviewAsync(Guid batchId, CancellationToken ct)
            => throw new NotSupportedException();
    }
}
