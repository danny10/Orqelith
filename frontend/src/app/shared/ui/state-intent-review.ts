import { MergePlan, planMerge } from './concurrency-merge';

/** A state change must be explicitly reconfirmed against the latest eligible record. */
export function stateIntentPlan(
  label: string,
  original: boolean,
  current: boolean,
  activeLabel: string,
  inactiveLabel: string,
): MergePlan<string> | null {
  const desired = !original;
  if (current === desired) return null;
  const display = (value: boolean) => (value ? activeLabel : inactiveLabel);
  return planMerge<string>([
    {
      key: 'state',
      label,
      original: [display(original)],
      draft: [display(desired)],
      current: [display(current)],
      requireChoice: true,
    },
  ]);
}
