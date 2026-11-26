using System.ComponentModel.DataAnnotations;

namespace ClientPortal.Application.Invoices;

public record InvoiceLineDto(Guid Id, string Description, decimal Quantity, decimal UnitPrice, decimal LineTotal);

public record InvoiceDto(
    Guid Id,
    string Number,
    Guid ProjectId,
    string ProjectName,
    string ClientUserId,
    string ClientName,
    string Status,
    bool IsOverdue,
    DateOnly IssueDate,
    DateOnly DueDate,
    decimal Total,
    int LineCount,
    DateTimeOffset CreatedAt);

public record InvoiceDetailDto(InvoiceDto Invoice, string Notes, IReadOnlyList<InvoiceLineDto> Lines);

public record CreateInvoiceLineRequest
{
    [Required, MaxLength(500)]
    public string Description { get; init; } = string.Empty;

    [Range(0.01, 1_000_000)]
    public decimal Quantity { get; init; } = 1;

    [Range(0, 10_000_000)]
    public decimal UnitPrice { get; init; }
}

public record CreateInvoiceRequest
{
    [Required]
    public Guid ProjectId { get; init; }

    [Required]
    public DateOnly DueDate { get; init; }

    [MaxLength(2000)]
    public string Notes { get; init; } = string.Empty;

    [Required, MinLength(1)]
    public IReadOnlyList<CreateInvoiceLineRequest> Lines { get; init; } = new List<CreateInvoiceLineRequest>();
}

public record UpdateInvoiceStatusRequest
{
    [Required]
    public string Status { get; init; } = string.Empty;
}
