import { HubConnectionBuilder, LogLevel, type HubConnection } from '@microsoft/signalr'
import { useEffect, useMemo, useRef, useState } from 'react'
import './WritingAssistWidget.css'
import type { AssistAction, AssistChunk, AssistDone, AssistError, AssistRequest, ExperimentAssignment } from './types'
import { emitTelemetry, newCorrelationId } from './telemetry'
import { getOrCreateSession, loadAssignments } from './session'

const EXP_ID = 'ui_latency_debounce_ms'

type Status = 'idle' | 'connecting' | 'streaming' | 'error'

export function WritingAssistWidget() {
  const [status, setStatus] = useState<Status>('idle')
  const [sessionId, setSessionId] = useState<string>('')
  const [assignment, setAssignment] = useState<ExperimentAssignment | null>(null)

  const [text, setText] = useState<string>(
    'Designed and built an embedded experience using React and ASP.NET Core that provides real-time AI writing assistance.\n\nTry typing and watch suggestions stream in.'
  )
  const [suggestion, setSuggestion] = useState<string>('')
  const [lastAction, setLastAction] = useState<AssistAction>('Rewrite')
  const [lastError, setLastError] = useState<string | null>(null)

  const connectionRef = useRef<HubConnection | null>(null)
  const activeCorrelationIdRef = useRef<string | null>(null)
  const autoDebounceTimerRef = useRef<number | null>(null)

  const textRef = useRef<string>(text)
  const suggestionRef = useRef<string>(suggestion)
  const lastActionRef = useRef<AssistAction>(lastAction)
  const assignmentRef = useRef<ExperimentAssignment | null>(assignment)

  useEffect(() => {
    textRef.current = text
  }, [text])

  useEffect(() => {
    suggestionRef.current = suggestion
  }, [suggestion])

  useEffect(() => {
    lastActionRef.current = lastAction
  }, [lastAction])

  useEffect(() => {
    assignmentRef.current = assignment
  }, [assignment])

  const debounceMs = assignment?.debounceMs ?? 500

  const hubUrl = useMemo(() => {
    // Vite dev server proxies /hub/* to backend.
    return `${window.location.origin}/hub/writingAssist`
  }, [])

  useEffect(() => {
    let canceled = false

    async function init() {
      setStatus('connecting')

      const sess = await getOrCreateSession()
      if (canceled) return

      setSessionId(sess.sessionId)

      const local = loadAssignments() ?? sess.assignments ?? []
      const exp = local.find((a) => a.experimentId === EXP_ID) ?? null
      setAssignment(exp)

      await emitTelemetry({
        eventName: 'ui_loaded',
        sessionId: sess.sessionId,
        correlationId: 'ui',
        experimentId: exp?.experimentId,
        variant: exp?.variant,
        assignmentId: exp?.assignmentId,
      })

      const conn = new HubConnectionBuilder()
        .withUrl(hubUrl)
        .withAutomaticReconnect()
        .configureLogging(LogLevel.Information)
        .build()

      conn.on('aiChunk', (msg: AssistChunk) => {
        if (activeCorrelationIdRef.current && msg.correlationId !== activeCorrelationIdRef.current) return
        setSuggestion((prev) => prev + (msg.chunk ?? ''))
      })

      conn.on('aiDone', async (msg: AssistDone) => {
        if (activeCorrelationIdRef.current && msg.correlationId !== activeCorrelationIdRef.current) return
        setStatus('idle')

        const currentAssignment = assignmentRef.current
        const currentAction = lastActionRef.current
        const currentText = textRef.current
        const currentSuggestion = suggestionRef.current

        await emitTelemetry({
          eventName: 'ui_stream_done',
          sessionId: sess.sessionId,
          correlationId: msg.correlationId,
          experimentId: currentAssignment?.experimentId,
          variant: currentAssignment?.variant,
          assignmentId: currentAssignment?.assignmentId,
          action: currentAction,
          textLength: currentText.length,
          suggestionLength: currentSuggestion.length,
          timeToFirstTokenMs: msg.timeToFirstTokenMs,
          timeToCompleteMs: msg.timeToCompleteMs,
        })
      })

      conn.on('aiError', async (msg: AssistError) => {
        if (activeCorrelationIdRef.current && msg.correlationId !== activeCorrelationIdRef.current) return
        setStatus('error')
        setLastError(`${msg.errorType}: ${msg.message}`)

        const currentAssignment = assignmentRef.current
        const currentAction = lastActionRef.current

        await emitTelemetry({
          eventName: 'ui_stream_error',
          sessionId: sess.sessionId,
          correlationId: msg.correlationId,
          experimentId: currentAssignment?.experimentId,
          variant: currentAssignment?.variant,
          assignmentId: currentAssignment?.assignmentId,
          action: currentAction,
          errorType: msg.errorType,
        })
      })

      await conn.start()
      if (canceled) return

      connectionRef.current = conn
      setStatus('idle')
    }

    init().catch((err) => {
      setStatus('error')
      setLastError(err instanceof Error ? err.message : String(err))
    })

    return () => {
      canceled = true
      if (autoDebounceTimerRef.current) {
        window.clearTimeout(autoDebounceTimerRef.current)
      }

      const conn = connectionRef.current
      connectionRef.current = null
      void conn?.stop()
    }
  }, [hubUrl])

  async function runAssist(action: AssistAction, reason: 'button' | 'auto') {
    const conn = connectionRef.current
    if (!conn || status === 'connecting') return

    setLastAction(action)
    setLastError(null)
    setSuggestion('')
    setStatus('streaming')

    const correlationId = newCorrelationId()
    activeCorrelationIdRef.current = correlationId

    const req: AssistRequest = {
      sessionId,
      correlationId,
      action,
      text,
      experimentId: assignment?.experimentId,
      variant: assignment?.variant,
      assignmentId: assignment?.assignmentId,
    }

    await emitTelemetry({
      eventName: 'ui_action',
      sessionId,
      correlationId,
      experimentId: assignment?.experimentId,
      variant: assignment?.variant,
      assignmentId: assignment?.assignmentId,
      action,
      textLength: text.length,
    })

    await conn.invoke('StartAssist', req)

    // If this was auto-triggered, log it separately for analysis.
    if (reason === 'auto') {
      await emitTelemetry({
        eventName: 'ui_auto_triggered',
        sessionId,
        correlationId,
        experimentId: assignment?.experimentId,
        variant: assignment?.variant,
        assignmentId: assignment?.assignmentId,
        action,
      })
    }
  }

  function onTextChanged(next: string) {
    setText(next)

    if (autoDebounceTimerRef.current) {
      window.clearTimeout(autoDebounceTimerRef.current)
    }

    // A/B latency experiment: different debounce values for auto “Improve clarity”.
    autoDebounceTimerRef.current = window.setTimeout(() => {
      if (next.trim().length < 20) return
      if (status === 'streaming' || status === 'connecting') return
      void runAssist('ImproveClarity', 'auto')
    }, debounceMs)
  }

  async function acceptSuggestion() {
    if (!suggestion.trim()) return

    setText(suggestion)
    setSuggestion('')

    await emitTelemetry({
      eventName: 'ui_accept',
      sessionId,
      correlationId: activeCorrelationIdRef.current ?? 'accept',
      experimentId: assignment?.experimentId,
      variant: assignment?.variant,
      assignmentId: assignment?.assignmentId,
      action: lastAction,
      suggestionLength: suggestion.length,
    })
  }

  return (
    <div className="wa-root">
      <div className="wa-header">
        <h2 className="wa-title">Embedded Writing Assist (Demo)</h2>
        <div className="wa-meta">
          <div className="wa-pill">Session: {sessionId ? sessionId.slice(0, 8) : '...'}</div>
          <div className="wa-pill">
            Variant: {assignment?.experimentId ? `${assignment.variant} (${debounceMs}ms debounce)` : '...'}
          </div>
        </div>
      </div>

      <div className="wa-grid">
        <div className="wa-card">
          <h3>Editor</h3>
          <textarea
            className="wa-textarea"
            value={text}
            onChange={(e) => onTextChanged(e.target.value)}
            placeholder="Type here..."
          />

          <div className="wa-actions">
            <button disabled={status !== 'idle'} onClick={() => void runAssist('Rewrite', 'button')}>
              Rewrite
            </button>
            <button disabled={status !== 'idle'} onClick={() => void runAssist('Shorten', 'button')}>
              Shorten
            </button>
            <button disabled={status !== 'idle'} onClick={() => void runAssist('Expand', 'button')}>
              Expand
            </button>
            <button disabled={status !== 'idle'} onClick={() => void runAssist('ImproveClarity', 'button')}>
              Improve clarity
            </button>
          </div>

          {lastError ? <div className="wa-pill">Error: {lastError}</div> : null}
        </div>

        <div className="wa-card">
          <h3>Suggestion (streams in real time)</h3>
          <div className="wa-suggestion">{suggestion || (status === 'streaming' ? '...' : '—')}</div>

          <div className="wa-row">
            <button disabled={!suggestion.trim()} onClick={() => void acceptSuggestion()}>
              Accept
            </button>
            <div className="wa-pill">Status: {status}</div>
          </div>
        </div>
      </div>
    </div>
  )
}
