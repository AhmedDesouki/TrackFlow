export const COLOR_ACCENTS = ['violet', 'amber', 'emerald', 'sky', 'rose', 'slate'] as const;

export type ColorAccent = typeof COLOR_ACCENTS[number];

export function isColorAccent(value: string): value is ColorAccent {
  return (COLOR_ACCENTS as readonly string[]).includes(value);
}
