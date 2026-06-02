export function elapsedSecondsFrom(startedAtIso: string, now: Date): number {
  const startMs = new Date(startedAtIso).getTime()
  const nowMs = now.getTime()
  return Math.max(0, Math.floor((nowMs - startMs) / 1000))
}
