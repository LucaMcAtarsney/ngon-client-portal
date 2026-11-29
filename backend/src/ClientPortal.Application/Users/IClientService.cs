using ClientPortal.Application.Common;

namespace ClientPortal.Application.Users;

/// <summary>Consultant-facing management of client accounts.</summary>
public interface IClientService
{
    Task<PagedResult<ClientListItemDto>> GetClientsAsync(ListQuery query);

    /// <summary>A client and their engagements, or null if the id is not a client.</summary>
    Task<ClientDetailDto?> GetClientAsync(string id);

    /// <summary>Creates a client account, or null if the email is already taken.</summary>
    Task<ClientListItemDto?> CreateClientAsync(CreateClientRequest request);
}
