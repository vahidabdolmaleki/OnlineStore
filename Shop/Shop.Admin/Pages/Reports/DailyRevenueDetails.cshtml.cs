using Microsoft.Extensions.Logging;

namespace Shop.Admin.Pages.Reports;

public sealed class DailyRevenueDetailsModel(IHttpClientFactory factory, ILogger<DailyRevenueDetailsModel> logger)
    : DailyRevenueModel(factory, logger)
{
    public override bool ShowDetails => true;
}
