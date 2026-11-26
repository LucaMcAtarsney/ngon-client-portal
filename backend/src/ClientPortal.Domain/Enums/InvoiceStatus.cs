namespace ClientPortal.Domain.Enums;

/// <summary>Lifecycle of an invoice. "Overdue" is derived (Sent + past due), not stored.</summary>
public enum InvoiceStatus
{
    Draft = 0,
    Sent = 1,
    Paid = 2,
    Cancelled = 3
}
