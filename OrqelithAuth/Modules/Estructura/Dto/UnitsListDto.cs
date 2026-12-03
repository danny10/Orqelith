using System;

namespace OrqelithAuth.Modules.Estructura.Dto;

public sealed record UnitsListDto([param: System.ComponentModel.DataAnnotations.Required] string Tipo, int Pagina = 1, int TamanoPagina = 50, Guid? Id = null, string? Busqueda = null, bool? Activa = null);
