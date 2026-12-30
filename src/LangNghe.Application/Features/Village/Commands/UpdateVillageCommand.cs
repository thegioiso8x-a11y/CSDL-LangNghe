using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Interfaces;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace LangNghe.Application.Features.Village.Commands;

public record UpdateVillageCommand(int Id, UpdateVillageDto Dto) : IRequest<bool>;

public class UpdateVillageCommandHandler : IRequestHandler<UpdateVillageCommand, bool>
{
    private readonly ILangNgheDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly IVillageOwnershipService _ownershipService;
    private readonly IVillageIdentifierGenerator _identifierCodeService;

    public UpdateVillageCommandHandler(
        ILangNgheDbContext context,
        ICurrentUserService currentUserService,
        IVillageOwnershipService ownershipService,
        IVillageIdentifierGenerator identifierCodeService)
    {
        _context = context;
        _currentUserService = currentUserService;
        _ownershipService = ownershipService;
        _identifierCodeService = identifierCodeService;
    }

    public async Task<bool> Handle(UpdateVillageCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;

        // 1. Find AsTracking
        var entity = await _context.CraftVillages.AsTracking()
            .Include(v => v.Region)
            .FirstOrDefaultAsync(v => v.Id == request.Id, cancellationToken);

        if (entity == null)
        {
            throw new NotFoundException("CraftVillage", request.Id);
        }

        // Kiểm tra quyền trên làng nghề hiện tại.
        await _ownershipService.ValidateVillageAccessAsync(entity.Id, cancellationToken);

        // Nếu đổi địa bàn hoặc mã làng nghề, kiểm tra thêm quyền trên địa bàn đích.
        if (dto.RegionId != entity.RegionId || !string.Equals(dto.VillageCode, entity.VillageCode, StringComparison.Ordinal))
        {
            await _ownershipService.ValidateCreateAsync(dto.RegionId, dto.VillageCode, cancellationToken);
        }

        // 2. Optimistic lock check
        var currentRowVersion = entity.RowVersion != null ? Convert.ToBase64String(entity.RowVersion) : string.Empty;
        if (dto.RowVersionBase64 != currentRowVersion)
        {
            throw new BusinessException("Dữ liệu đã bị thay đổi bởi người khác, vui lòng tải lại trang");
        }

        // 3. Check VillageCode unique trừ chính nó
        if (entity.VillageCode != dto.VillageCode)
        {
            var exists = await _context.CraftVillages.AnyAsync(x => x.VillageCode == dto.VillageCode && x.Id != request.Id, cancellationToken);
            if (exists)
            {
                throw new BusinessException("Mã làng nghề đã tồn tại");
            }

            if (!Regex.IsMatch(dto.VillageCode, @"^\d{5,10}$"))
            {
                throw new BusinessException("Mã làng nghề phải có từ 5 đến 10 chữ số (Ví dụ: 01001)");
            }
        }

        // 4. Update các field
        var identifierComboChanged = dto.RegionId != entity.RegionId || dto.IndustryGroupId != entity.IndustryGroupId;
        entity.VillageCode = dto.VillageCode;
        entity.Name = dto.Name;
        entity.RegionId = dto.RegionId;
        entity.Address = dto.Address;
        entity.ImageUrl = dto.ImageUrl;
        entity.Latitude = dto.Latitude;
        entity.Longitude = dto.Longitude;
        entity.RecognitionDecision = dto.RecognitionDecision;
        entity.RecognitionDate = dto.RecognitionDate;
        entity.ClassificationId = dto.ClassificationId;
        entity.VillageTypeId = dto.VillageTypeId;
        entity.IndustryGroupId = dto.IndustryGroupId;
        entity.NeedRestoration = dto.NeedRestoration;
        entity.Status = dto.Status;

        // Chỉ sinh lại IdentifierCode khi đổi tổ hợp (địa bàn/nhóm ngành); Update thường giữ nguyên.
        if (identifierComboChanged)
        {
            entity.IdentifierCode = await _identifierCodeService.GenerateAsync(dto.RegionId, dto.IndustryGroupId, entity.Id, cancellationToken);
        }

        // 5. UpdatedAt = UtcNow
        entity.UpdatedAt = DateTime.UtcNow;
        entity.UpdatedBy = _currentUserService.UserId;

        // 6. Save
        await _context.SaveChangesAsync(cancellationToken);

        return true;
    }
}
