using FluentValidation;
using LangNghe.Application.Features.PeriodicMetric.Commands;

namespace LangNghe.Application.Features.PeriodicMetric.Validators;

public class CreateMetricCommandValidator : AbstractValidator<CreateMetricCommand>
{
    public CreateMetricCommandValidator()
    {
        RuleFor(x => x.Dto.CraftVillageId)
            .GreaterThan(0).WithMessage("CraftVillageId phải lớn hơn 0.");

        RuleFor(x => x.Dto.ReportPeriod)
            .NotEmpty().WithMessage("Kỳ báo cáo không được để trống.")
            .MaximumLength(20).WithMessage("Kỳ báo cáo không được vượt quá 20 ký tự.");

        RuleFor(x => x.Dto.PeriodType)
            .InclusiveBetween((byte)1, (byte)4).WithMessage("Loại kỳ báo cáo không hợp lệ (1: Quý, 2: 6 tháng, 3: Năm).");

        RuleFor(x => x.Dto.ProductionProcess)
            .MaximumLength(50).WithMessage("Quy trình sản xuất không được vượt quá 50 ký tự.");

        RuleFor(x => x.Dto.ExportRate)
            .InclusiveBetween(0, 100).WithMessage("Tỷ lệ xuất khẩu phải nằm trong khoảng 0 đến 100.");

        RuleFor(x => x.Dto.ImportMaterialRate)
            .InclusiveBetween(0, 100).WithMessage("Tỷ lệ nhập khẩu phải nằm trong khoảng 0 đến 100.");

        RuleFor(x => x)
            .Must(x => x.Dto.ExportRate + x.Dto.ImportMaterialRate <= 100)
            .WithMessage("Tổng tỷ lệ xuất khẩu và tỷ lệ nhập khẩu nguyên liệu không được vượt quá 100%.");

        RuleFor(x => x.Dto.HouseholdCount)
            .GreaterThanOrEqualTo(0).WithMessage("Số hộ sản xuất không được âm.");

        RuleFor(x => x.Dto.EnterpriseCount)
            .GreaterThanOrEqualTo(0).WithMessage("Số doanh nghiệp không được âm.");

        RuleFor(x => x.Dto.ProductionArea)
            .GreaterThanOrEqualTo(0).WithMessage("Diện tích sản xuất không được âm.");

        RuleFor(x => x.Dto.ActiveMonths)
            .InclusiveBetween((byte)0, (byte)12).WithMessage("Số tháng hoạt động trong năm phải nằm trong khoảng 0 đến 12.");

        RuleFor(x => x.Dto.Output)
            .GreaterThanOrEqualTo(0).WithMessage("Sản lượng không được âm.");

        RuleFor(x => x.Dto.Revenue)
            .GreaterThanOrEqualTo(0).WithMessage("Doanh thu không được âm.");

        RuleFor(x => x.Dto.TotalLabor)
            .GreaterThanOrEqualTo(0).WithMessage("Tổng số lao động không được âm.");

        RuleFor(x => x.Dto.TrainedLaborRate)
            .InclusiveBetween(0, 100).WithMessage("Tỷ lệ lao động qua đào tạo phải nằm trong khoảng 0 đến 100.");

        RuleFor(x => x.Dto.ArtisanCount)
            .GreaterThanOrEqualTo(0).WithMessage("Số nghệ nhân không được âm.");

        RuleFor(x => x)
            .Must(x => x.Dto.ArtisanCount <= x.Dto.TotalLabor)
            .WithMessage("Số lượng nghệ nhân không được vượt quá tổng số lao động.");

        RuleFor(x => x.Dto.AvgIncome)
            .GreaterThanOrEqualTo(0).WithMessage("Thu nhập bình quân không được âm.");

        RuleFor(x => x.Dto.DataSource)
            .MaximumLength(50).WithMessage("Nguồn dữ liệu không được vượt quá 50 ký tự.");
    }
}

public class UpdateMetricCommandValidator : AbstractValidator<UpdateMetricCommand>
{
    public UpdateMetricCommandValidator()
    {
        RuleFor(x => x.Dto.CraftVillageId)
            .GreaterThan(0).WithMessage("CraftVillageId phải lớn hơn 0.");

        RuleFor(x => x.Dto.ReportPeriod)
            .NotEmpty().WithMessage("Kỳ báo cáo không được để trống.")
            .MaximumLength(20).WithMessage("Kỳ báo cáo không được vượt quá 20 ký tự.");

        RuleFor(x => x.Dto.PeriodType)
            .InclusiveBetween((byte)1, (byte)4).WithMessage("Loại kỳ báo cáo không hợp lệ (1: Quý, 2: 6 tháng, 3: Năm).");

        RuleFor(x => x.Dto.ProductionProcess)
            .MaximumLength(50).WithMessage("Quy trình sản xuất không được vượt quá 50 ký tự.");

        RuleFor(x => x.Dto.ExportRate)
            .InclusiveBetween(0, 100).WithMessage("Tỷ lệ xuất khẩu phải nằm trong khoảng 0 đến 100.");

        RuleFor(x => x.Dto.ImportMaterialRate)
            .InclusiveBetween(0, 100).WithMessage("Tỷ lệ nhập khẩu phải nằm trong khoảng 0 đến 100.");

        RuleFor(x => x)
            .Must(x => x.Dto.ExportRate + x.Dto.ImportMaterialRate <= 100)
            .WithMessage("Tổng tỷ lệ xuất khẩu và tỷ lệ nhập khẩu nguyên liệu không được vượt quá 100%.");

        RuleFor(x => x.Dto.HouseholdCount)
            .GreaterThanOrEqualTo(0).WithMessage("Số hộ sản xuất không được âm.");

        RuleFor(x => x.Dto.EnterpriseCount)
            .GreaterThanOrEqualTo(0).WithMessage("Số doanh nghiệp không được âm.");

        RuleFor(x => x.Dto.ProductionArea)
            .GreaterThanOrEqualTo(0).WithMessage("Diện tích sản xuất không được âm.");

        RuleFor(x => x.Dto.ActiveMonths)
            .InclusiveBetween((byte)0, (byte)12).WithMessage("Số tháng hoạt động trong năm phải nằm trong khoảng 0 đến 12.");

        RuleFor(x => x.Dto.Output)
            .GreaterThanOrEqualTo(0).WithMessage("Sản lượng không được âm.");

        RuleFor(x => x.Dto.Revenue)
            .GreaterThanOrEqualTo(0).WithMessage("Doanh thu không được âm.");

        RuleFor(x => x.Dto.TotalLabor)
            .GreaterThanOrEqualTo(0).WithMessage("Tổng số lao động không được âm.");

        RuleFor(x => x.Dto.TrainedLaborRate)
            .InclusiveBetween(0, 100).WithMessage("Tỷ lệ lao động qua đào tạo phải nằm trong khoảng 0 đến 100.");

        RuleFor(x => x.Dto.ArtisanCount)
            .GreaterThanOrEqualTo(0).WithMessage("Số nghệ nhân không được âm.");

        RuleFor(x => x)
            .Must(x => x.Dto.ArtisanCount <= x.Dto.TotalLabor)
            .WithMessage("Số lượng nghệ nhân không được vượt quá tổng số lao động.");

        RuleFor(x => x.Dto.AvgIncome)
            .GreaterThanOrEqualTo(0).WithMessage("Thu nhập bình quân không được âm.");

        RuleFor(x => x.Dto.DataSource)
            .MaximumLength(50).WithMessage("Nguồn dữ liệu không được vượt quá 50 ký tự.");
    }
}

