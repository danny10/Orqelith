export type MergeScalar = string | number | boolean | null;

/** A group is atomic: dependent fields must be compared and selected together. */
export interface MergeGroup<K extends string> {
  readonly key: K;
  readonly label: string;
  readonly original: readonly MergeScalar[];
  readonly draft: readonly MergeScalar[];
  readonly current: readonly MergeScalar[];
  readonly requireChoice?: boolean;
  readonly originalDisplay?: string;
  readonly draftDisplay?: string;
  readonly currentDisplay?: string;
}

export type MergeChoice = 'current' | 'draft';

export interface MergePlan<K extends string> {
  readonly groups: readonly MergeGroup<K>[];
  readonly conflicts: readonly K[];
}

function same(left: readonly MergeScalar[], right: readonly MergeScalar[]): boolean {
  return left.length === right.length && left.every((value, index) => value === right[index]);
}

/** Only pass explicitly allowed, normalized editable fields; never versions or secrets. */
export function planMerge<K extends string>(groups: readonly MergeGroup<K>[]): MergePlan<K> {
  const seen = new Set<K>();
  const snapshot = groups.map((group) => {
    if (
      seen.has(group.key) ||
      group.original.length === 0 ||
      group.original.length !== group.draft.length ||
      group.original.length !== group.current.length
    ) {
      throw new Error('Invalid concurrency merge group.');
    }
    seen.add(group.key);
    return Object.freeze({
      ...group,
      original: Object.freeze([...group.original]),
      draft: Object.freeze([...group.draft]),
      current: Object.freeze([...group.current]),
    });
  });
  const conflicts = snapshot
    .filter(
      (group) =>
        !same(group.draft, group.current) &&
        (group.requireChoice === true ||
          (!same(group.original, group.draft) && !same(group.original, group.current))),
    )
    .map((group) => group.key);
  return Object.freeze({ groups: Object.freeze(snapshot), conflicts: Object.freeze(conflicts) });
}

/** Resolve into a new editable draft, not a request. A write must be separately authorized. */
export function resolveMerge<K extends string>(
  plan: MergePlan<K>,
  choices: ReadonlyMap<K, MergeChoice>,
): ReadonlyMap<K, readonly MergeScalar[]> {
  const required = new Set(plan.conflicts);
  for (const [key, choice] of choices) {
    if (!required.has(key) || (choice !== 'current' && choice !== 'draft')) {
      throw new Error('Unexpected concurrency merge choice.');
    }
  }
  for (const key of required) {
    if (!choices.has(key)) throw new Error('Unresolved concurrency merge conflict.');
  }
  return new Map(
    plan.groups.map((group) => {
      const takeDraft = required.has(group.key)
        ? choices.get(group.key) === 'draft'
        : !same(group.original, group.draft) && same(group.original, group.current);
      return [group.key, takeDraft ? group.draft : group.current] as const;
    }),
  );
}
