import type { TelemetryEvent } from './types'

export async function emitTelemetry(evt: TelemetryEvent): Promise<void> {
  try {
    await fetch('/telemetry', {
      method: 'POST',
      headers: {
        'content-type': 'application/json',
      },
      body: JSON.stringify({
        ...evt,
        timestamp: evt.timestamp ?? new Date().toISOString(),
      }),
    })
  } catch {
    // best-effort
  }
}

export function newCorrelationId(): string {
  // good enough for demo (stable uniqueness across sessions not required)
  return `${Date.now().toString(16)}-${Math.random().toString(16).slice(2)}`
}
