using LangNghe.Application.Common;
using AutoMapper;
using LangNghe.Application.Features.Workflow.Dtos;
using LangNghe.Domain.Entities;

namespace LangNghe.Application.Features.Workflow.Mappings;

public class WorkflowProfile : Profile
{
    public WorkflowProfile()
    {
        CreateMap<SubmissionWorkflow, SubmissionDto>()
            .ForMember(dest => dest.VillageName, opt => opt.MapFrom(src => src.CraftVillage != null ? src.CraftVillage.Name : null))
            // Cột Attachments là JSON string, không map trực tiếp sang List<SubmissionAttachmentDto> được
            // (ProjectTo sẽ ném AutoMapperMappingException). Chi tiết tự deserialize JSON thủ công.
            .ForMember(dest => dest.Attachments, opt => opt.Ignore())
            .ForMember(dest => dest.PeriodicMetric, opt => opt.Ignore());
    }
}
