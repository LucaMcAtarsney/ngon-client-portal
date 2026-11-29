using ClientPortal.Application.Common;

namespace ClientPortal.Application.Invoices;

/// <summary>
/// Billing service. Consultants manage every invoice; clients see only invoices
/// raised against their own engagements, read-only.
/// </summary>
public interface IInvoiceService
{
    Task<PagedResult<InvoiceDto>> GetInvoicesAsync(string userId, bool isConsultant, ListQuery query);

    Task<InvoiceDetailDto?> GetInvoiceAsync(Guid id, string userId, bool isConsultant);

    /// <summary>Creates a draft invoice, or null if the project does not exist.</summary>
    Task<InvoiceDto?> CreateAsync(CreateInvoiceRequest request);

    /// <summary>Transitions an invoice's status, or null if it does not exist.</summary>
    Task<InvoiceDto?> UpdateStatusAsync(Guid id, string status);
}
