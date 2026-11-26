using ClientPortal.Domain.Common;

namespace ClientPortal.Domain.Entities;

/// <summary>A single billable line on an invoice.</summary>
public class InvoiceLineItem : BaseEntity
{
    public Guid InvoiceId { get; set; }

    public Invoice? Invoice { get; set; }

    public string Description { get; set; } = string.Empty;

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal LineTotal => Quantity * UnitPrice;
}
