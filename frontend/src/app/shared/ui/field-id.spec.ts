import { describe, expect, it } from 'vitest';
import { createFieldIdPrefix } from './field-id';

describe('Accessible field identifiers', () => {
  it('allocates distinct identifiers for repeated groups and dialogs', () => {
    const ids = Array.from({ length: 100 }, () => createFieldIdPrefix('personal'));
    expect(new Set(ids).size).toBe(ids.length);
    expect(ids.every((id) => /^orq-personal-\d+$/.test(id))).toBe(true);
  });
});
