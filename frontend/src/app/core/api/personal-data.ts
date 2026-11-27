export interface PersonalData {
  primerNombre: string | null;
  segundoNombre: string | null;
  primerApellido: string | null;
  segundoApellido: string | null;
  paisDocumento: string | null;
  tipoDocumento: string | null;
  numeroDocumento: string | null;
  sexo: string | null;
  fechaNacimiento: string | null;
  telefono: string | null;
  paisResidencia: string | null;
  departamento: string | null;
  ciudad: string | null;
  direccion: string | null;
}
export function newPersonal(source?: Partial<PersonalData> | null): PersonalData {
  return {
    primerNombre: source?.primerNombre ?? null,
    segundoNombre: source?.segundoNombre ?? null,
    primerApellido: source?.primerApellido ?? null,
    segundoApellido: source?.segundoApellido ?? null,
    paisDocumento: source === undefined ? 'CO' : (source?.paisDocumento ?? null),
    tipoDocumento: source?.tipoDocumento ?? null,
    numeroDocumento: source?.numeroDocumento ?? null,
    sexo: source?.sexo ?? null,
    fechaNacimiento: source?.fechaNacimiento ?? null,
    telefono: source?.telefono ?? null,
    paisResidencia: source?.paisResidencia ?? null,
    departamento: source?.departamento ?? null,
    ciudad: source?.ciudad ?? null,
    direccion: source?.direccion ?? null,
  };
}
export function fullName(p: PersonalData): string {
  return [p.primerNombre, p.segundoNombre, p.primerApellido, p.segundoApellido]
    .map((v) => v?.trim())
    .filter(Boolean)
    .join(' ');
}
export function documentNumber(value: string | null): string {
  return (value ?? '').trim().toUpperCase().replace(/[ .-]/g, '');
}
export function normalizePersonal(p: PersonalData): PersonalData {
  const data = { ...newPersonal(p), paisDocumento: p.paisDocumento };
  for (const key of Object.keys(data) as (keyof PersonalData)[])
    data[key] = data[key]?.trim() || null;
  data.numeroDocumento = documentNumber(data.numeroDocumento) || null;
  return data;
}
function localTodayIso(): string {
  const d = new Date();
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}`;
}
export function personalErrors(p: PersonalData): Partial<Record<keyof PersonalData, string>> {
  const errors: Partial<Record<keyof PersonalData, string>> = {};
  for (const k of ['primerNombre', 'primerApellido'] as const)
    if (!p[k]?.trim()) errors[k] = 'Campo obligatorio.';
  for (const k of ['primerNombre', 'segundoNombre', 'primerApellido', 'segundoApellido'] as const)
    if ((p[k]?.trim().length ?? 0) > 60) errors[k] = 'Máximo 60 caracteres.';
  if (fullName(p).length > 180) errors.primerNombre = 'El nombre completo supera 180 caracteres.';
  if (!/^[A-Z]{2}$/.test(p.paisDocumento ?? ''))
    errors.paisDocumento = 'Selecciona el país del documento.';
  if (!['CC', 'CE', 'PP', 'PPT', 'DNI', 'CURP', 'OTRO'].includes(p.tipoDocumento ?? ''))
    errors.tipoDocumento = 'Selecciona el tipo de identificación.';
  if (
    !/^[A-Z0-9]{1,50}$/.test(documentNumber(p.numeroDocumento)) ||
    (p.numeroDocumento?.length ?? 0) > 50
  )
    errors.numeroDocumento = 'Ingresa un documento válido.';
  if (p.sexo && !['M', 'F', 'OTRO', 'NO_INDICA'].includes(p.sexo))
    errors.sexo = 'Selecciona un valor válido.';
  if (p.fechaNacimiento) {
    const dt = new Date(p.fechaNacimiento + 'T00:00:00Z');
    if (
      !/^\d{4}-\d{2}-\d{2}$/.test(p.fechaNacimiento) ||
      !Number.isFinite(dt.getTime()) ||
      dt.toISOString().slice(0, 10) !== p.fechaNacimiento ||
      p.fechaNacimiento < '1900-01-01' ||
      p.fechaNacimiento > localTodayIso()
    )
      errors.fechaNacimiento = 'Ingresa una fecha válida, no futura.';
  }
  if (p.paisResidencia && !/^[A-Z]{2}$/.test(p.paisResidencia))
    errors.paisResidencia = 'Selecciona un país válido.';
  if (p.telefono && !/^[+0-9 ()-]{3,30}$/.test(p.telefono))
    errors.telefono = 'Ingresa un teléfono válido.';
  for (const [k, max] of [
    ['telefono', 30],
    ['departamento', 100],
    ['ciudad', 100],
    ['direccion', 250],
  ] as const)
    if ((p[k]?.length ?? 0) > max) errors[k] = `Máximo ${max} caracteres.`;
  return errors;
}
export function validPersonal(p: PersonalData): boolean {
  return Object.keys(personalErrors(p)).length === 0;
}
export function passwordRules(p: string): readonly { label: string; ok: boolean }[] {
  return [
    { label: 'Entre 12 y 128 caracteres', ok: p.length >= 12 && p.length <= 128 },
    { label: 'Una letra mayúscula', ok: /[A-Z]/.test(p) },
    { label: 'Una letra minúscula', ok: /[a-z]/.test(p) },
    { label: 'Un número', ok: /[0-9]/.test(p) },
    { label: 'Un carácter especial', ok: /[^A-Za-z0-9]/.test(p) },
    { label: 'Al menos cuatro caracteres diferentes', ok: new Set(p.split('')).size >= 4 },
  ];
}
export function validPasswordPair(
  password: string | null,
  confirmation: string | null,
  optional: boolean,
): boolean {
  const p = password ?? '',
    c = confirmation ?? '';
  return (!p && !c && optional) || (p === c && passwordRules(p).every((r) => r.ok));
}
