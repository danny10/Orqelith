using System;

namespace OrqelithAuth.Modules.Flujos.Dto;

public sealed record RulesListDto(int Pagina = 1, int TamanoPagina = 50, string? Busqueda = null, string? Codigo = null, bool? Activa = null);
public sealed record RequestsListDto(int Pagina = 1, int TamanoPagina = 50, string? Busqueda = null, string? Estado = null, Guid? Id = null);
public sealed record ReviewersListDto(int Pagina = 1, int TamanoPagina = 50, Guid? UsuarioId = null, string? Busqueda = null);
