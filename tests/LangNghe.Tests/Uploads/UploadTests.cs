using FluentAssertions;
using LangNghe.API.Controllers;
using LangNghe.Application.Common;
using LangNghe.Domain.Exceptions;
using LangNghe.Infrastructure.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using LangNghe.Tests.TestSupport;

namespace LangNghe.Tests.Uploads;

public class UploadTests
{
    private const long FiveMb = 5 * 1024 * 1024;

    private static string CreateTempRoot()
        => Path.Combine(Path.GetTempPath(), $"langnghe-uploads-{Guid.NewGuid():N}");

    private static (FileStorageService Service, FakeWebHostEnvironment Env, string Root) CreateStorage()
    {
        var root = CreateTempRoot();
        var env = new FakeWebHostEnvironment(root);
        return (new FileStorageService(env), env, root);
    }

    private static MemoryStream StreamOfSize(long size)
    {
        var stream = new MemoryStream();
        stream.Write(new byte[size]);
        stream.Position = 0;
        return stream;
    }

    private static IFormFile CreateFile(string fileName, long size = 3)
    {
        var stream = new MemoryStream();
        stream.Write(new byte[size]);
        stream.Position = 0;
        return new FormFile(stream, 0, size, "file", fileName);
    }

    [Fact]
    public async Task SaveImage_stores_file_under_sanitized_category()
    {
        var (service, _, root) = CreateStorage();
        try
        {
            using var stream = StreamOfSize(10);

            var url = await service.SaveImageAsync(stream, "anh.PNG", "../villages", CancellationToken.None);

            url.Should().StartWith("/uploads/villages/");
            url.Should().EndWith(".png");
            File.Exists(Path.Combine(root, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar))).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveImage_rejects_unsupported_extension()
    {
        var (service, _, root) = CreateStorage();
        try
        {
            using var stream = StreamOfSize(10);
            var act = () => service.SaveImageAsync(stream, "avatar.exe", "villages", CancellationToken.None);

            await act.Should().ThrowAsync<BusinessException>().WithMessage("*Định dạng ảnh không hợp lệ*");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveImage_rejects_file_larger_than_five_mb()
    {
        var (service, _, root) = CreateStorage();
        try
        {
            using var stream = StreamOfSize(FiveMb + 1);
            var act = () => service.SaveImageAsync(stream, "big.jpg", "villages", CancellationToken.None);

            await act.Should().ThrowAsync<BusinessException>().WithMessage("*vượt quá 5 MB*");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveDocument_accepts_pdf_and_rejects_other_extensions()
    {
        var (service, _, root) = CreateStorage();
        try
        {
            using (var okStream = StreamOfSize(10))
            {
                var url = await service.SaveDocumentAsync(okStream, "bao-cao.pdf", "submissions", CancellationToken.None);
                url.Should().StartWith("/uploads/submissions/");
                url.Should().EndWith(".pdf");
            }

            using var badStream = StreamOfSize(10);
            var act = () => service.SaveDocumentAsync(badStream, "anh.jpg", "submissions", CancellationToken.None);

            await act.Should().ThrowAsync<BusinessException>().WithMessage("*Định dạng tài liệu không hợp lệ*");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task SaveDocument_rejects_file_larger_than_twenty_mb()
    {
        var (service, _, root) = CreateStorage();
        try
        {
            using var stream = StreamOfSize(20 * 1024 * 1024 + 1);
            var act = () => service.SaveDocumentAsync(stream, "big.pdf", "submissions", CancellationToken.None);

            await act.Should().ThrowAsync<BusinessException>().WithMessage("*vượt quá 20 MB*");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task Delete_removes_uploaded_file_and_ignores_paths_outside_uploads()
    {
        var (service, _, root) = CreateStorage();
        try
        {
            using var stream = StreamOfSize(10);
            var url = await service.SaveImageAsync(stream, "anh.jpg", "villages", CancellationToken.None);
            var absolutePath = Path.Combine(root, url.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            File.Exists(absolutePath).Should().BeTrue();

            await service.DeleteAsync(url, CancellationToken.None);
            File.Exists(absolutePath).Should().BeFalse();

            // Không được xóa file ngoài /uploads/ (kể cả đường dẫn traversal).
            var outside = Path.Combine(root, "secret.txt");
            await File.WriteAllTextAsync(outside, "x");
            await service.DeleteAsync("/secret.txt", CancellationToken.None);
            File.Exists(outside).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public async Task UploadImage_returns_bad_request_for_empty_file()
    {
        var controller = new UploadsController(new StubFileStorageService());
        var request = new UploadImageRequest { File = CreateFile("anh.jpg", size: 0), Category = "villages" };

        var result = await controller.UploadImage(request, CancellationToken.None);

        var badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        ((ApiResponse<object>)badRequest.Value!).Success.Should().BeFalse();
    }

    [Fact]
    public async Task UploadImage_rejects_category_outside_whitelist()
    {
        var controller = new UploadsController(new StubFileStorageService());
        var request = new UploadImageRequest { File = CreateFile("anh.jpg"), Category = "../etc" };

        var result = await controller.UploadImage(request, CancellationToken.None);

        var badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        ((ApiResponse<object>)badRequest.Value!).Message.Should().Contain("Category");
    }

    [Fact]
    public async Task UploadImage_returns_url_for_valid_file()
    {
        var controller = new UploadsController(new StubFileStorageService());
        var request = new UploadImageRequest { File = CreateFile("anh.jpg"), Category = "villages" };

        var result = await controller.UploadImage(request, CancellationToken.None);

        var ok = result.Result.Should().BeOfType<OkObjectResult>().Subject;
        var response = ((ApiResponse<string>)ok.Value!);
        response.Success.Should().BeTrue();
        response.Data.Should().Be("/uploads/villages/image.png");
    }

    [Fact]
    public async Task UploadDocument_returns_bad_request_for_empty_file()
    {
        var controller = new UploadsController(new StubFileStorageService());
        var request = new UploadDocumentRequest { File = CreateFile("tai-lieu.pdf", size: 0), Category = "submissions" };

        var result = await controller.UploadDocument(request, CancellationToken.None);

        var badRequest = result.Result.Should().BeOfType<BadRequestObjectResult>().Subject;
        ((ApiResponse<object>)badRequest.Value!).Success.Should().BeFalse();
    }
}
