using LangNghe.Application.Features.Village.Dtos;
using LangNghe.Application.Features.Village.Interfaces;
using LangNghe.Application.Features.Village.Services;
using LangNghe.Domain.Entities;
using LangNghe.Domain.Exceptions;
using LangNghe.Domain.Interfaces;
using MediatR;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace LangNghe.Application.Features.Village.Commands;

public record CreateVillageCommand(CreateVillageDto Dto, int? UserRequesting = null) : IRequest<int>;

public class CreateVillageCommandHandler : IRequestHandler<CreateVillageCommand, int>
{
    private readonly ILangNgheDbContext _context;
    private readonly IVillageOwnershipService _ownershipService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IVillageIdentifierGenerator _identifierCodeService;

    public CreateVillageCommandHandler(
        ILangNgheDbContext context,
        IVillageOwnershipService ownershipService,
        ICurrentUserService currentUserService,
        IVillageIdentifierGenerator identifierCodeService)
    {
        _context = context;
        _ownershipService = ownershipService;
        _currentUserService = currentUserService;
        _identifierCodeService = identifierCodeService;
    }

    public async Task<int> Handle(CreateVillageCommand request, CancellationToken cancellationToken)
    {
        var dto = request.Dto;

        // 1. Check VillageCode unique
        var exists = await _context.CraftVillages.AnyAsync(x => x.VillageCode == dto.VillageCode, cancellationToken);
        if (exists)
        {
            throw new BusinessException("Mã làng nghề đã tồn tại");
        }

        // 2. Validate regex ^\d{5,10}$
        if (!Regex.IsMatch(dto.VillageCode, @"^\d{5,10}$"))
        {
            throw new BusinessException("Mã làng nghề phải có từ 5 đến 10 chữ số (Ví dụ: 01001)");
        }

        // 3. Ownership check
        await _ownershipService.ValidateCreateAsync(dto.RegionId, dto.VillageCode, cancellationToken);

        // 4. Set mặc định + Map
        var entity = new CraftVillage
        {
            VillageCode = dto.VillageCode,
            Name = dto.Name,
            RegionId = dto.RegionId,
            Address = dto.Address,
            ImageUrl = dto.ImageUrl,
            Latitude = dto.Latitude,
            Longitude = dto.Longitude,
            RecognitionDecision = dto.RecognitionDecision,
            RecognitionDate = dto.RecognitionDate,
            ClassificationId = dto.ClassificationId,
            VillageTypeId = dto.VillageTypeId,
            IndustryGroupId = dto.IndustryGroupId,
            NeedRestoration = dto.NeedRestoration,
            Status = 0,
            IsPublished = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = _currentUserService.UserId
        };

        _context.CraftVillages.Add(entity);

        const int maxAttempts = 3;
        for (var attempt = 1; ; attempt++)
        {
            entity.IdentifierCode = await _identifierCodeService.GenerateAsync(dto.RegionId, dto.IndustryGroupId, null, cancellationToken);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                break;
            }
            catch (DbUpdateException ex) when (attempt < maxAttempts && VillageIdentifierGenerator.IsIdentifierCodeConflict(ex))
            {
                // Trùng IdentifierCode do request đồng thời → sinh lại STT kế tiếp.
            }
        }

        return entity.Id;
    }
}
