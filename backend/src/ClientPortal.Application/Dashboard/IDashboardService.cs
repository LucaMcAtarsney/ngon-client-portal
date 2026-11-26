namespace ClientPortal.Application.Dashboard;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(string userId, bool isConsultant);
}
