import type { ExperimentAssignment, SessionResponse } from './types'

const SESSION_KEY = 'wa.sessionId'
const ASSIGNMENTS_KEY = 'wa.assignments'

export function loadSessionId(): string | null {
  return localStorage.getItem(SESSION_KEY)
}

export function saveSessionId(sessionId: string): void {
  localStorage.setItem(SESSION_KEY, sessionId)
}

export function loadAssignments(): ExperimentAssignment[] | null {
  const raw = localStorage.getItem(ASSIGNMENTS_KEY)
  if (!raw) return null
  try {
    return JSON.parse(raw) as ExperimentAssignment[]
  } catch {
    return null
  }
}

export function saveAssignments(assignments: ExperimentAssignment[]): void {
  localStorage.setItem(ASSIGNMENTS_KEY, JSON.stringify(assignments))
}

export async function getOrCreateSession(): Promise<SessionResponse> {
  const existing = loadSessionId()
  const url = existing ? `/session?sessionId=${encodeURIComponent(existing)}` : '/session'

  const res = await fetch(url)
  if (!res.ok) {
    throw new Error(`Session request failed: ${res.status}`)
  }

  const data = (await res.json()) as SessionResponse
  saveSessionId(data.sessionId)
  saveAssignments(data.assignments ?? [])
  return data
}
