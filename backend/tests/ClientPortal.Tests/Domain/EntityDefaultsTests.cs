using ClientPortal.Domain.Entities;
using ClientPortal.Domain.Enums;
using Xunit;

namespace ClientPortal.Tests.Domain;

public class EntityDefaultsTests
{
    [Fact]
    public void BaseEntity_assigns_identity_and_timestamp_on_construction()
    {
        var before = DateTimeOffset.UtcNow.AddSeconds(-1);

        var project = new Project();

        Assert.NotEqual(Guid.Empty, project.Id);
        Assert.True(project.CreatedAt >= before);
    }

    [Fact]
    public void New_project_starts_in_planning_with_empty_child_collections()
    {
        var project = new Project();

        Assert.Equal(ProjectStatus.Planning, project.Status);
        Assert.Empty(project.Documents);
        Assert.Empty(project.Tickets);
    }

    [Fact]
    public void New_ticket_defaults_to_open_and_medium_priority()
    {
        var ticket = new SupportTicket();

        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Equal(TicketPriority.Medium, ticket.Priority);
        Assert.Empty(ticket.Comments);
    }
}
