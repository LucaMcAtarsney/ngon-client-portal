using ClientPortal.Application.Common;
using ClientPortal.Application.Invoices;
using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using ClientPortal.Infrastructure.Persistence;
using ClientPortal.Infrastructure.Users;
using Microsoft.EntityFrameworkCore;

namespace ClientPortal.Infrastructure.Invoices;

public class InvoiceService : IInvoiceService
{
    private readonly AppDbContext _db;

    public InvoiceService(AppDbContext db) => _db = db;

    public async Task<PagedResult<InvoiceDto>> GetInvoicesAsync(string userId, bool isConsultant, ListQuery query)
    {
        var q = _db.Invoices
            .Include(i => i.Project)
            .Include(i => i.Lines)
            .AsQueryable();

        if (!isConsultant)
        {
            var visibleIds = await ClientScope.VisibleClientIdsAsync(_db, userId);
            q = q.Where(i => visibleIds.Contains(i.ClientUserId));
        }

        if (query.Trimmed is { } search)
            q = q.Where(i => EF.Functions.Like(i.Number, $"%{search}%") || EF.Functions.Like(i.Project!.Name, $"%{search}%"));

        if (Enum.TryParse<InvoiceStatus>(query.Status, ignoreCase: true, out var status))
            q = q.Where(i => i.Status == status);

        var invoices = (await q.ToListAsync())
            .OrderByDescending(i => i.CreatedAt)
            .ToList();

        var names = await GetClientNamesAsync(invoices.Select(i => i.ClientUserId));
        return invoices.ToPagedResult(query, i => Map(i, Lookup(names, i.ClientUserId)));
    }

    public async Task<InvoiceDetailDto?> GetInvoiceAsync(Guid id, string userId, bool isConsultant)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Project)
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice is null || !await ClientScope.CanAccessAsync(_db, invoice.ClientUserId, userId, isConsultant))
            return null;

        var names = await GetClientNamesAsync(new[] { invoice.ClientUserId });
        var lines = invoice.Lines
            .OrderBy(l => l.CreatedAt)
            .Select(l => new InvoiceLineDto(l.Id, l.Description, l.Quantity, l.UnitPrice, l.LineTotal))
            .ToList();

        return new InvoiceDetailDto(Map(invoice, Lookup(names, invoice.ClientUserId)), invoice.Notes, lines);
    }

    public async Task<InvoiceDto?> CreateAsync(CreateInvoiceRequest request)
    {
        var project = await _db.Projects.FirstOrDefaultAsync(p => p.Id == request.ProjectId);
        if (project is null)
            return null;

        var invoice = new Invoice
        {
            Number = await NextNumberAsync(),
            ProjectId = project.Id,
            ClientUserId = project.ClientUserId,
            Status = InvoiceStatus.Draft,
            IssueDate = DateOnly.FromDateTime(DateTime.UtcNow),
            DueDate = request.DueDate,
            Notes = request.Notes,
            Project = project,
        };

        foreach (var line in request.Lines)
        {
            invoice.Lines.Add(new InvoiceLineItem
            {
                Description = line.Description,
                Quantity = line.Quantity,
                UnitPrice = line.UnitPrice,
            });
        }

        _db.Invoices.Add(invoice);
        await _db.SaveChangesAsync();

        var names = await GetClientNamesAsync(new[] { invoice.ClientUserId });
        return Map(invoice, Lookup(names, invoice.ClientUserId));
    }

    public async Task<InvoiceDto?> UpdateStatusAsync(Guid id, string status)
    {
        var invoice = await _db.Invoices
            .Include(i => i.Project)
            .Include(i => i.Lines)
            .FirstOrDefaultAsync(i => i.Id == id);

        if (invoice is null)
            return null;

        if (!Enum.TryParse<InvoiceStatus>(status, ignoreCase: true, out var parsed))
            throw new ArgumentException($"Unknown invoice status '{status}'.");

        invoice.Status = parsed;
        await _db.SaveChangesAsync();

        var names = await GetClientNamesAsync(new[] { invoice.ClientUserId });
        return Map(invoice, Lookup(names, invoice.ClientUserId));
    }

    private async Task<string> NextNumberAsync()
    {
        var count = await _db.Invoices.CountAsync();
        return $"INV-{count + 1:D4}";
    }

    private async Task<Dictionary<string, string>> GetClientNamesAsync(IEnumerable<string> userIds)
    {
        var ids = userIds.Distinct().ToList();
        return await _db.Users
            .Where(u => ids.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
    }

    private static string Lookup(IReadOnlyDictionary<string, string> names, string userId) =>
        names.TryGetValue(userId, out var name) ? name : "Unknown client";

    private static InvoiceDto Map(Invoice i, string clientName)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var isOverdue = i.Status == InvoiceStatus.Sent && i.DueDate < today;

        return new InvoiceDto(
            i.Id,
            i.Number,
            i.ProjectId,
            i.Project?.Name ?? string.Empty,
            i.ClientUserId,
            clientName,
            i.Status.ToString(),
            isOverdue,
            i.IssueDate,
            i.DueDate,
            i.Total,
            i.Lines.Count,
            i.CreatedAt);
    }
}
