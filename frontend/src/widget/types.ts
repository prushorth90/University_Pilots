export type AssistAction = 'Rewrite' | 'Shorten' | 'Expand' | 'ImproveClarity'

export type ExperimentAssignment = {
  experimentId: string
  variant: 'A' | 'B'
  assignmentId: string
  debounceMs?: number
}

export type SessionResponse = {
  sessionId: string
  assignments: ExperimentAssignment[]
}

export type AssistRequest = {
  sessionId: string
  correlationId: string
  action: AssistAction
  text: string
  experimentId?: string
  variant?: string
  assignmentId?: string
}

export type AssistChunk = {
  correlationId: string
  chunk: string
}

export type AssistDone = {
  correlationId: string
  timeToFirstTokenMs?: number
  timeToCompleteMs: number
}

export type AssistError = {
  correlationId: string
  errorType: string
  message: string
}

export type TelemetryEvent = {
  timestamp?: string
  eventName: string
  sessionId: string
  correlationId: string
  experimentId?: string
  variant?: string
  assignmentId?: string
  action?: string
  textLength?: number
  suggestionLength?: number
  timeToFirstTokenMs?: number
  timeToCompleteMs?: number
  errorType?: string
}
