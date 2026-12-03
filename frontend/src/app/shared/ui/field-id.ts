let nextFieldGroup = 0;

/** Unique within the browser document, including repeated forms and dialogs. */
export function createFieldIdPrefix(scope: string): string {
  return `orq-${scope}-${++nextFieldGroup}`;
}
