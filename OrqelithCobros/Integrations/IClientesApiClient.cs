using System;
using System.Threading.Tasks;
using OrqelithCommon.Contracts.Clientes;

namespace OrqelithCobros.Integrations;

public interface IClientesApiClient
{
    Task<PersonaSummaryDto> GetPersonaAsync(Guid id);
}
