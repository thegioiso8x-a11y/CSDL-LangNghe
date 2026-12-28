using LangNghe.Application.Common;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using AutoMapper;
using AutoMapper.QueryableExtensions;
using LangNghe.Application.Features.Workflow.Dtos;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace LangNghe.Application.Features.Workflow.Queries;

public record GetPendingSubmissionsQuery(PageRequest Filter) : IRequest<ApiResponse<PagedResult<SubmissionDto>>>;

public class GetPendingSubmissionsQueryHandler : IRequestHandler<GetPendingSubmissionsQuery, ApiResponse<PagedResult<SubmissionDto>>>
{
    private readonly ILangNgheDbContext _context;
    private readonly IMapper _mapper;
    private readonly ICurrentUserService _currentUser;

    public GetPendingSubmissionsQueryHandler(ILangNgheDbContext context, IMapper mapper, ICurrentUserService currentUser)
    {
        _context = context;
        _mapper = mapper;
        _currentUser = currentUser;
    }

    public async Task<ApiResponse<PagedResult<SubmissionDto>>> Handle(GetPendingSubmissionsQuery request, CancellationToken cancellationToken)
    {
        var dataScope = _currentUser.DataScope;
        if (dataScope is null)
            throw new BusinessException("Không xác định được phạm vi dữ liệu (DataScope) của tài khoản đang đăng nhập");
        if (dataScope is not (1 or 2 or 3))
            throw new BusinessException("Phạm vi dữ liệu (DataScope) không hợp lệ");

        var query = _context.SubmissionWorkflows
            .AsNoTracking()
            .Include(x => x.CraftVillage!)
            .ThenInclude(x => x.Region!)
            .AsQueryable();

        if (dataScope == 3)
        {
            // Xã has no pending approval list, return empty
            query = query.Where(x => false);
        }
        else
        {
            // TW (1) và Tỉnh (2) cùng thấy hồ sơ chờ duyệt/công bố (status 1, 2) trong phạm vi địa bàn.
            query = query
                .Where(x => x.CurrentStatus == 1 || x.CurrentStatus == 2)
                .ApplyDataScopeFilter(_currentUser);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((request.Filter.Page - 1) * request.Filter.PageSize)
            .Take(request.Filter.PageSize)
            .ProjectTo<SubmissionDto>(_mapper.ConfigurationProvider)
            .ToListAsync(cancellationToken);

        return ApiResponse<PagedResult<SubmissionDto>>.Ok(new PagedResult<SubmissionDto>(items, request.Filter.Page, request.Filter.PageSize, totalCount));
    }
}
