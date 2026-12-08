using LangNghe.Application.Common;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using LangNghe.Application.Features.Draft.Dtos;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Draft.Queries;

public record GetDraftByIdQuery(long Id) : IRequest<ApiResponse<DraftDto>>;

public class GetDraftByIdQueryHandler : IRequestHandler<GetDraftByIdQuery, ApiResponse<DraftDto>>
{
    private readonly ILangNgheDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;

    public GetDraftByIdQueryHandler(ILangNgheDbContext context, IMapper mapper, ICurrentUserService currentUser)
    {
        _context = context;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    public async Task<ApiResponse<DraftDto>> Handle(GetDraftByIdQuery request, CancellationToken cancellationToken)
    {
        // Chống IDOR: bản nháp là dữ liệu cá nhân chưa công bố, chỉ chủ sở hữu được đọc.
        var userId = _currentUser.UserId
            ?? throw new UnauthorizedException("Không xác định được người dùng hiện tại");

        var entity = await _context.VillageDrafts
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.CreatedByUserId == userId, cancellationToken);

        if (entity == null)
            throw new NotFoundException($"Không tìm thấy bản nháp hoặc bạn không có quyền sở hữu ({request.Id}).");

        return ApiResponse<DraftDto>.Ok(_mapper.Map<DraftDto>(entity));
    }
}
