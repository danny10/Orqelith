using System;
using System.ComponentModel.DataAnnotations;

namespace OrqelithAuth.Modules.Personal.Dto;

public sealed record EspacioPersonalDto(Guid Id, string Nombre, Guid Version);
public sealed record MiEspacioDto(Guid UsuarioId, EspacioPersonalDto? Espacio);
public sealed record CrearEspacioDto([param: Required, StringLength(100)] string Nombre);
public sealed record ActualizarEspacioDto(Guid Version, [param: Required, StringLength(100)] string Nombre);
