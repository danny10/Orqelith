using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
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
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> reply) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            reply(request, cancellationToken);
    }

    private static ClientesApiClient Create(Func<HttpRequestMessage, HttpResponseMessage> reply)
    {
        var client = new HttpClient(new Handler((request, _) => Task.FromResult(reply(request))))
        {
            BaseAddress = new Uri("http://localhost:5102/")
        };
        return Create(client, CancellationToken.None);
    }

    private static ClientesApiClient Create(HttpClient client, CancellationToken abort)
    {
        var httpContext = new DefaultHttpContext { RequestAborted = abort };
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
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal($"api/personas/{id:D}/cobro", request.RequestUri?.PathAndQuery.TrimStart('/'));
            Assert.Null(request.Content);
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

    [Fact]
    public async Task CabecerasLentas_SeTraducenAErrorDependencia()
    {
        using var client = new HttpClient(new Handler(async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        }))
        {
            BaseAddress = new Uri("http://localhost:5102/"),
            Timeout = TimeSpan.FromSeconds(1)
        };
        using var safety = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var sut = Create(client, safety.Token);

        var exception = await Assert.ThrowsAsync<DependencyException>(() =>
            sut.GetPersonaAsync(Guid.NewGuid()).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal("Tiempo de espera agotado al consultar Clientes.", exception.Message);
    }

    [Fact]
    public async Task CuerpoLento_SeTraduceAErrorDependenciaYLiberaRespuesta()
    {
        using var stream = new PendingReadStream();
        using var client = CreateStreamingClient(stream, TimeSpan.FromSeconds(1));
        using var safety = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var sut = Create(client, safety.Token);

        var exception = await Assert.ThrowsAsync<DependencyException>(() =>
            sut.GetPersonaAsync(Guid.NewGuid()).WaitAsync(TimeSpan.FromSeconds(5)));

        Assert.Equal("Tiempo de espera agotado al leer Clientes.", exception.Message);
        Assert.True(stream.ReadStarted.Task.IsCompletedSuccessfully);
        Assert.True(stream.IsDisposed);
    }

    [Fact]
    public async Task CancelacionDelSolicitanteDuranteLectura_NoSeTraduceAErrorDependencia()
    {
        using var stream = new PendingReadStream();
        using var client = CreateStreamingClient(stream, TimeSpan.FromSeconds(30));
        using var abort = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var sut = Create(client, abort.Token);
        var operation = sut.GetPersonaAsync(Guid.NewGuid());

        await stream.ReadStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        abort.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            operation.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.True(stream.IsDisposed);
    }

    private static HttpClient CreateStreamingClient(Stream stream, TimeSpan timeout)
    {
        return new HttpClient(new Handler((_, _) =>
        {
            var content = new StreamContent(stream);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }))
        {
            BaseAddress = new Uri("http://localhost:5102/"),
            Timeout = timeout
        };
    }

    private sealed class PendingReadStream : Stream
    {
        public TaskCompletionSource ReadStarted { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool IsDisposed
        {
            get; private set;
        }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            ReadStarted.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return 0;
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken) =>
            ReadAsync(buffer.AsMemory(offset, count), cancellationToken).AsTask();

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                IsDisposed = true;
            base.Dispose(disposing);
        }
    }
}
