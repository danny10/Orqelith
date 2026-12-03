using System;

namespace OrqelithAuth.Modules.Estructura.Dto;

public sealed record AssignmentsListDto(int Pagina = 1, int TamanoPagina = 25, Guid? Id = null, string? Busqueda = null);
