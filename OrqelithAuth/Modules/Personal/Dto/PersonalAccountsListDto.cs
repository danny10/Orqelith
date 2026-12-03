using System;

namespace OrqelithAuth.Modules.Personal.Dto;

public sealed record PersonalAccountsListDto(int Pagina = 1, int TamanoPagina = 20, string? Busqueda = null, Guid? UsuarioId = null, bool? Activo = null);
