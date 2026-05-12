import { useEffect, useRef, useState } from 'react'
import { Play, Square } from 'lucide-react'
import type { ActiveTimer } from '../types'

function fmtTime(s: number): string {
  const h = Math.floor(s / 3600)
  const m = Math.floor((s % 3600) / 60)
  const sec = s % 60
  return `${String(h).padStart(2, '0')}:${String(m).padStart(2, '0')}:${String(sec).padStart(2, '0')}`
}

interface TimerCardProps {
  activeTimer: ActiveTimer | null
  onTimerStart?: () => void
  onTimerStop?: () => void
}

export function TimerCard({ activeTimer, onTimerStart, onTimerStop }: TimerCardProps) {
  const [elapsed, setElapsed] = useState(activeTimer?.elapsedSeconds ?? 0)
  const intervalRef = useRef<ReturnType<typeof setInterval> | null>(null)

  useEffect(() => {
    if (activeTimer) {
      setElapsed(activeTimer.elapsedSeconds)
      intervalRef.current = setInterval(() => setElapsed(e => e + 1), 1000)
    } else {
      setElapsed(0)
      if (intervalRef.current) clearInterval(intervalRef.current)
    }
    return () => { if (intervalRef.current) clearInterval(intervalRef.current) }
  }, [activeTimer?.id])

  const earnings = activeTimer
    ? ((elapsed / 3600) * activeTimer.hourlyRate).toFixed(2)
    : '0.00'

  return (
    <div className="relative overflow-hidden rounded-2xl bg-slate-950 min-h-52 flex flex-col justify-between p-6">
      {/* Ambient background */}
      <div className="absolute inset-0 pointer-events-none overflow-hidden">
        <div
          className="absolute -top-24 -left-24 w-96 h-96 rounded-full"
          style={{
            background: 'radial-gradient(circle, rgba(139,92,246,0.25) 0%, transparent 70%)',
            animation: 'glow-pulse 5s ease-in-out infinite',
          }}
        />
        <div
          className="absolute -bottom-16 right-0 w-72 h-72 rounded-full"
          style={{
            background: 'radial-gradient(circle, rgba(167,139,250,0.12) 0%, transparent 70%)',
            animation: 'glow-pulse 7s ease-in-out infinite reverse',
          }}
        />
        <svg className="absolute inset-0 w-full h-full opacity-[0.05]" xmlns="http://www.w3.org/2000/svg">
          <defs>
            <pattern id="mesh" width="48" height="48" patternUnits="userSpaceOnUse">
              <path d="M 48 0 L 0 0 0 48" fill="none" stroke="white" strokeWidth="0.6" />
            </pattern>
          </defs>
          <rect width="100%" height="100%" fill="url(#mesh)" />
        </svg>
      </div>

      {/* Content */}
      <div className="relative z-10">
        {/* Status row */}
        <div className="flex items-center justify-between mb-5">
          <div>
            {activeTimer ? (
              <div className="flex items-center gap-1.5 mb-1">
                <span
                  className="w-2 h-2 rounded-full bg-red-500"
                  style={{ animation: 'blink-dot 1.4s ease-in-out infinite' }}
                />
                <span className="text-[11px] font-semibold text-red-400 tracking-widest uppercase">Live</span>
              </div>
            ) : (
              <span className="text-[11px] font-medium text-slate-600 tracking-widest uppercase">Timer</span>
            )}
            <p
              className="text-base font-bold text-white leading-tight"
              style={{ fontFamily: "'Space Grotesk', sans-serif" }}
            >
              {activeTimer ? activeTimer.projectName : 'No active timer'}
            </p>
            {activeTimer && (
              <p className="text-xs text-slate-500 mt-0.5">{activeTimer.clientName}</p>
            )}
          </div>
          {activeTimer?.billable && (
            <div className="flex flex-col items-end">
              <span className="text-xs font-semibold text-violet-400 bg-violet-500/15 px-2.5 py-1 rounded-lg">
                ${activeTimer.hourlyRate}/hr
              </span>
            </div>
          )}
        </div>

        {/* Time display */}
        <p
          className="text-5xl sm:text-6xl font-bold text-white tracking-tight tabular-nums leading-none mb-2"
          style={{ fontFamily: "'JetBrains Mono', monospace" }}
        >
          {fmtTime(elapsed)}
        </p>
        {activeTimer && (
          <p className="text-sm text-slate-500 line-clamp-1 mb-5">{activeTimer.description}</p>
        )}
        {!activeTimer && <div className="mb-5" />}

        {/* Bottom row */}
        <div className="flex items-center justify-between">
          {activeTimer ? (
            <div>
              <p className="text-[11px] text-slate-600 mb-0.5">Session earnings</p>
              <p
                className="text-xl font-bold text-violet-400 tabular-nums"
                style={{ fontFamily: "'JetBrains Mono', monospace" }}
              >
                ${earnings}
              </p>
            </div>
          ) : (
            <p className="text-sm text-slate-600">Start tracking your work time</p>
          )}

          <button
            onClick={activeTimer ? onTimerStop : onTimerStart}
            className={`flex items-center gap-2 px-5 py-2.5 rounded-xl text-sm font-semibold transition-all duration-200 ${
              activeTimer
                ? 'bg-red-500/15 text-red-400 hover:bg-red-500/25 border border-red-500/25'
                : 'bg-violet-600 hover:bg-violet-500 text-white shadow-lg shadow-violet-900/40'
            }`}
          >
            {activeTimer
              ? <><Square className="w-3.5 h-3.5" strokeWidth={0} fill="currentColor" />Stop</>
              : <><Play className="w-3.5 h-3.5" strokeWidth={0} fill="currentColor" />Start</>
            }
          </button>
        </div>
      </div>

      <style>{`
        @keyframes glow-pulse {
          0%, 100% { transform: scale(1); opacity: 1; }
          50% { transform: scale(1.08); opacity: 0.7; }
        }
        @keyframes blink-dot {
          0%, 100% { opacity: 1; }
          50% { opacity: 0.2; }
        }
      `}</style>
    </div>
  )
}
