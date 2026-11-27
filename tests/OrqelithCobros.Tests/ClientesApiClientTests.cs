using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;
using OrqelithCobros.Integrations;
using OrqelithCommon.Contracts.Clientes;
using OrqelithCommon.Dto;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithCobros.Tests;

public class ClientesApiClientTests
{
    private sealed class Handler(Func<HttpRequestMessage, HttpResponseMessage> reply) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(reply(request));
    }

    private static ClientesApiClient Create(Func<HttpRequestMessage, HttpResponseMessage> reply)
    {
        var client = new HttpClient(new Handler(reply)) { BaseAddress = new Uri("http://localhost:5102/") };
        var httpContext = new DefaultHttpContext();
        httpContext.Request.Headers.Authorization = "Bearer token-ficticio-solo-test";
        return new ClientesApiClient(client, new HttpContextAccessor { HttpContext = httpContext });
    }

    [Fact]
    public async Task Consulta_PropagaBearerYValidaIdentificadorDeRespuesta()
    {
        var id = Guid.NewGuid();
        var sut = Create(request =>
        {
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Assert.Equal("token-ficticio-solo-test", request.Headers.Authorization?.Parameter);
            Assert.Equal($"api/personas/{id:D}", request.RequestUri?.PathAndQuery.TrimStart('/'));
            var payload = JsonSerializer.Serialize(ApiResponseDto<PersonaSummaryDto>.Ok(new PersonaSummaryDto
            {
                Id = id,
                NombreDisplay = "Cliente Demo",
                Activo = true,
                TipoPersona = TipoPersona.Natural
            }));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
        });
        Assert.Equal(id, (await sut.GetPersonaAsync(id)).Id);
    }

    [Fact]
    public async Task RespuestaJsonMalformada_SeTraduceAErrorDependencia()
    {
        var sut = Create(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("{json-invalido", Encoding.UTF8, "application/json")
        });
        await Assert.ThrowsAsync<DependencyException>(() => sut.GetPersonaAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task RespuestaSinCliente_SeTraduceANotFound()
    {
        var sut = Create(_ => new HttpResponseMessage(HttpStatusCode.NotFound));
        await Assert.ThrowsAsync<NotFoundException>(() => sut.GetPersonaAsync(Guid.NewGuid()));
    }
}
