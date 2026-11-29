using ClientPortal.Domain.Common;

namespace ClientPortal.Domain.Entities;

/// <summary>
/// A client company. Groups several client contacts (users) who share
/// visibility of the organisation's engagements, tickets and invoices.
/// </summary>
public class Organization : BaseEntity
{
    public string Name { get; set; } = string.Empty;
}
