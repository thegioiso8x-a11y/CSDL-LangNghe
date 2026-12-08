using System.Text.Json;
using FluentAssertions;
using LangNghe.API.Middleware;
using LangNghe.Application.Common;
using LangNghe.Domain.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;

namespace LangNghe.Tests.Security;

public class GlobalExceptionMiddlewareTests
{
    private static async Task<(int StatusCode, ApiResponse<object>? Body)> InvokeAsync(Exception exception)
    {
        var context = new DefaultHttpContext();
        context.Response.Body = new MemoryStream();

        var middleware = new GlobalExceptionMiddleware(
            _ => throw exception,
            NullLogger<GlobalExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var json = await new StreamReader(context.Response.Body).ReadToEndAsync();
        var body = JsonSerializer.Deserialize<ApiResponse<object>>(
            json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        return (context.Response.StatusCode, body);
    }

    [Fact]
    public async Task System_unauthorized_access_exception_maps_to_401()
    {
        var (statusCode, body) = await InvokeAsync(new UnauthorizedAccessException("Không xác định được người dùng hiện tại"));

        statusCode.Should().Be(StatusCodes.Status401Unauthorized);
        body!.Success.Should().BeFalse();
        body.Message.Should().Contain("người dùng hiện tại");
    }

    [Fact]
    public async Task Domain_unauthorized_exception_maps_to_401()
    {
        var (statusCode, body) = await InvokeAsync(new UnauthorizedException("Phiên đã hết hạn"));

        statusCode.Should().Be(StatusCodes.Status401Unauthorized);
        body!.Success.Should().BeFalse();
        body.Message.Should().Be("Phiên đã hết hạn");
    }

    [Fact]
    public async Task Business_exception_maps_to_400()
    {
        var (statusCode, body) = await InvokeAsync(new BusinessException("Dữ liệu không hợp lệ"));

        statusCode.Should().Be(StatusCodes.Status400BadRequest);
        body!.Success.Should().BeFalse();
        body.Message.Should().Be("Dữ liệu không hợp lệ");
    }

    [Fact]
    public async Task Forbidden_exception_maps_to_403()
    {
        var (statusCode, _) = await InvokeAsync(new ForbiddenException("Không có quyền"));

        statusCode.Should().Be(StatusCodes.Status403Forbidden);
    }

    [Fact]
    public async Task Unhandled_exception_maps_to_500_without_leaking_details()
    {
        var (statusCode, body) = await InvokeAsync(new InvalidOperationException("Chi tiết nội bộ"));

        statusCode.Should().Be(StatusCodes.Status500InternalServerError);
        body!.Message.Should().NotContain("Chi tiết nội bộ");
    }
}
