using System.ComponentModel.DataAnnotations;
using Moq;
using OrqelithCobros.Integrations;
using OrqelithCobros.Modules.Cobros.Dto;
using OrqelithCobros.Modules.Cobros.Entities;
using OrqelithCobros.Modules.Cobros.Repository;
using OrqelithCobros.Modules.Cobros.Services;
using OrqelithCommon.Exceptions;
using Xunit;

namespace OrqelithCobros.Tests;

public sealed class CobroConcurrencyTests
{
    private readonly Mock<ICobroRepository> _repo = new();
    private readonly Guid _owner = Guid.NewGuid();
    private readonly Cobro _entity = new()
    {
        RowVersion = new byte[8],
        Estado = EstadoCobro.Pendiente
    };
    private CobroService Service() => new(_repo.Object, Mock.Of<IIdempotencyRepository>(), Mock.Of<IClientesApiClient>(), new AllowModuleAdmissionForTest());
    private static readonly DateOnly Due = new(2027, 1, 31);

    private UpdateCobroDto Update(byte[]? version) => new()
    {
        RowVersion = version,
        Descripcion = "Descripción nueva",
        FechaVencimiento = Due
    };

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(9)]
    public async Task InvalidVersionDoesNotReachWrite(int? length)
    {
        _repo.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == _entity.Id), _owner, false, CancellationToken.None)).ReturnsAsync(new[] { _entity });
        var dto = Update(length.HasValue ? new byte[length.Value] : null);
        Assert.False(Validator.TryValidateObject(dto, new ValidationContext(dto), new List<ValidationResult>(), true));
        await Assert.ThrowsAsync<BusinessException>(() => Service().UpdateAsync(_entity.Id, dto, _owner, false));
        _repo.Verify(x => x.TryUpdatePendienteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(),
            It.IsAny<string>(), It.IsAny<DateOnly>(), It.IsAny<DateTimeOffset>(), false), Times.Never);
    }

    [Fact]
    public async Task StaleVersionDoesNotReachWrite()
    {
        _repo.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == _entity.Id), _owner, false, CancellationToken.None)).ReturnsAsync(new[] { _entity });
        await Assert.ThrowsAsync<ConflictException>(() => Service().UpdateAsync(_entity.Id, Update(new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 }), _owner, false));
        _repo.Verify(x => x.TryUpdatePendienteAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<byte[]>(),
            It.IsAny<string>(), It.IsAny<DateOnly>(), It.IsAny<DateTimeOffset>(), false), Times.Never);
    }

    [Fact]
    public async Task ConditionalWriteFailureReturnsConflict()
    {
        _repo.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == _entity.Id), _owner, false, CancellationToken.None)).ReturnsAsync(new[] { _entity });
        _repo.Setup(x => x.TryUpdatePendienteAsync(_entity.Id, _owner, _entity.RowVersion,
            "Descripción nueva", Due, It.IsAny<DateTimeOffset>(), false)).ReturnsAsync((Cobro?)null);
        await Assert.ThrowsAsync<ConflictException>(() => Service().UpdateAsync(_entity.Id, Update(_entity.RowVersion), _owner, false));
        _repo.Verify(x => x.TryUpdatePendienteAsync(_entity.Id, _owner, _entity.RowVersion,
            "Descripción nueva", Due, It.IsAny<DateTimeOffset>(), false), Times.Once);
    }

    [Fact]
    public async Task ResponseContainsCommittedVersionWithoutUnprotectedReread()
    {
        _repo.Setup(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == _entity.Id), _owner, false, CancellationToken.None)).ReturnsAsync(new[] { _entity });
        var saved = new Cobro
        {
            Id = _entity.Id,
            Descripcion = "Descripción nueva",
            RowVersion = new byte[] { 0, 0, 0, 0, 0, 0, 0, 1 }
        };
        _repo.Setup(x => x.TryUpdatePendienteAsync(_entity.Id, _owner, _entity.RowVersion,
            "Descripción nueva", Due, It.IsAny<DateTimeOffset>(), false)).ReturnsAsync(saved);
        var response = await Service().UpdateAsync(_entity.Id, Update(_entity.RowVersion), _owner, false);
        Assert.Equal(saved.RowVersion, response.RowVersion);
        Assert.Equal(saved.Descripcion, response.Descripcion);
        _repo.Verify(x => x.GetAsync(It.Is<CobrosListRequestDto>(q => q.Id == _entity.Id), _owner, false, CancellationToken.None), Times.Once);
    }
}
