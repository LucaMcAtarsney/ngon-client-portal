using ClientPortal.Domain.Common;
using ClientPortal.Domain.Enums;

namespace ClientPortal.Domain.Entities;

/// <summary>
/// A bill raised against an engagement. Owned by the project's client (copied to
/// <see cref="ClientUserId"/> for scoping) and managed by consultants.
/// </summary>
public class Invoice : BaseEntity
{
    /// <summary>Human-readable reference, e.g. "INV-0007".</summary>
    public string Number { get; set; } = string.Empty;

    public Guid ProjectId { get; set; }

    public Project? Project { get; set; }

    /// <summary>Identity id of the client being billed (denormalised from the project).</summary>
    public string ClientUserId { get; set; } = string.Empty;

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    public DateOnly IssueDate { get; set; }

    public DateOnly DueDate { get; set; }

    public string Notes { get; set; } = string.Empty;

    public ICollection<InvoiceLineItem> Lines { get; set; } = new List<InvoiceLineItem>();

    /// <summary>Sum of all line totals.</summary>
    public decimal Total => Lines.Sum(l => l.LineTotal);
}
