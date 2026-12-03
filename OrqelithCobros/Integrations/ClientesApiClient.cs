using System;
using System.Net;
using System.Net.Http;
using OrqelithCommon.Helpers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;

namespace OrqelithCobros.Integrations;

public sealed class ClientesApiClient : IClientesApiClient
{
    private readonly HttpClient _client;
    private readonly IHttpContextAccessor _context;
    public ClientesApiClient(HttpClient client, IHttpContextAccessor context)
    {
        _client = client;
        _context = context;
    }

    public async Task<PersonaSummaryDto> GetPersonaAsync(Guid id)
    {
        var bearer = _context.HttpContext?.Request.Headers.Authorization.ToString();
        if (string.IsNullOrWhiteSpace(bearer) || !bearer.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            throw new UnauthorizedAppException("No se recibió un token de acceso.");
        if (id == Guid.Empty)
            throw new BusinessException("Identificador de cliente inválido.");
        using var request = BearerRequest.Create(HttpMethod.Get, $"api/personas/{id:D}/cobro", bearer[7..].Trim());
        HttpResponseMessage response;
        var abort = _context.HttpContext?.RequestAborted ?? CancellationToken.None;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(abort);
        timeout.CancelAfter(_client.Timeout);
        var cancellationToken = timeout.Token;
        try
        {
            response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        }
        catch (HttpRequestException)
        {
            throw new DependencyException("No hay comunicación con el microservicio Clientes.");
        }
        catch (OperationCanceledException) when (abort.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            throw new DependencyException("Tiempo de espera agotado al consultar Clientes.");
        }
        using (response)
        {
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new NotFoundException("El cliente del cobro no existe.");
            if (response.StatusCode == HttpStatusCode.Forbidden)
                throw new ForbiddenAppException("No tienes permiso para crear el cobro.");
            if (response.StatusCode == HttpStatusCode.Unauthorized)
                throw new UnauthorizedAppException("Sesión no disponible.");
            if (!response.IsSuccessStatusCode)
                throw new DependencyException($"Clientes respondió con estado {(int)response.StatusCode}.");
            try
            {
                var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseDto<PersonaSummaryDto>>(
                    cancellationToken: cancellationToken);
                cancellationToken.ThrowIfCancellationRequested();
                if (wrapper?.Success != true || wrapper.Data is not { } persona || persona.Id != id)
                    throw new DependencyException("Clientes devolvió una respuesta inválida.");
                return persona;
            }
            catch (OperationCanceledException) when (abort.IsCancellationRequested)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                throw new DependencyException("Tiempo de espera agotado al leer Clientes.");
            }
            catch (JsonException)
            {
                throw new DependencyException("Clientes devolvió JSON inválido.");
            }
            catch (NotSupportedException)
            {
                throw new DependencyException("Clientes devolvió un formato no admitido.");
            }
        }
    }
}
