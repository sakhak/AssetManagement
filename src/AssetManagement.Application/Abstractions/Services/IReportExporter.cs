using AssetManagement.Application.Contracts.Reports;

namespace AssetManagement.Application.Abstractions.Services;

public interface IReportExporter
{
    byte[] ToExcel(ReportDocument document);
}
