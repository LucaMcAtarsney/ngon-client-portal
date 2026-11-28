using ClientPortal.Application.Users;
using ClientPortal.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClientPortal.Api.Controllers;

[Authorize(Roles = Roles.Consultant)]
public class ClientsController : ApiControllerBase
{
    private readonly IClientService _clients;

    public ClientsController(IClientService clients) => _clients = clients;

    /// <summary>Lists all client accounts with their engagement counts.</summary>
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClientListItemDto>>> GetAll() =>
        Ok(await _clients.GetClientsAsync());

    /// <summary>Returns a client and their engagements.</summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<ClientDetailDto>> GetById(string id)
    {
        var client = await _clients.GetClientAsync(id);
        return client is null ? NotFound() : Ok(client);
    }

    /// <summary>Onboards a new client account.</summary>
    [HttpPost]
    public async Task<ActionResult<ClientListItemDto>> Create(CreateClientRequest request)
    {
        var created = await _clients.CreateClientAsync(request);
        if (created is null)
            return Conflict(new { message = "An account with this email already exists." });

        await RecordActivityAsync(new()
        {
            Action = "created",
            EntityType = "Client",
            Summary = $"onboarded client {created.DisplayName}"
                + (string.IsNullOrWhiteSpace(created.CompanyName) ? "" : $" ({created.CompanyName})"),
            ClientUserId = created.Id,
            LinkPath = $"/clients/{created.Id}",
        });
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }
}
