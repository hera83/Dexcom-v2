namespace api.Services.Sms.Dtos.Cost;

public sealed class GetUsageReportCostResponseDto
{
    public Guid? ApiKeyId { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public decimal TotalUsageDkk { get; set; }
    public List<GetUsageReportCostItemResponseDto> Items { get; set; } = [];
}
