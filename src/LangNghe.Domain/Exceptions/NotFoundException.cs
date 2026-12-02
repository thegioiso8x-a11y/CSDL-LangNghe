namespace LangNghe.Domain.Exceptions;

/// <summary>
/// Bắn ra khi không tìm thấy entity trong database.
/// Trả về HTTP 404 Not Found.
/// </summary>
public class NotFoundException : Exception
{
    public NotFoundException(string name, object key)
        : base($"Không tìm thấy {name} với định danh ({key}).")
    {
    }

    /// <summary>
    /// Khởi tạo với thông điệp tùy chỉnh đã định dạng sẵn (dùng cho các trường hợp
    /// cần diễn đạt thêm điều kiện, ví dụ "hoặc không thuộc quyền sở hữu").
    /// </summary>
    public NotFoundException(string message)
        : base(message)
    {
    }
}