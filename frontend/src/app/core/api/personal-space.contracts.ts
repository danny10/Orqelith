export interface PersonalSpace {
  id: string;
  nombre: string;
  version: string;
}
export interface MyPersonalSpace {
  usuarioId: string;
  espacio: PersonalSpace | null;
}
export function matchesPersonalOwner(data: MyPersonalSpace, owner: string): boolean {
  return (
    !!owner &&
    typeof data?.usuarioId === 'string' &&
    data.usuarioId.toLowerCase() === owner.toLowerCase()
  );
}
