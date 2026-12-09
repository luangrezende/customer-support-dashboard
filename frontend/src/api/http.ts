import type { ProblemDetails, ServerErrorCode } from '@/types/problem'

export type ApiErrorCode = ServerErrorCode | 'NETWORK_ERROR' | 'UNKNOWN_ERROR'

const SERVER_CODES: readonly ServerErrorCode[] = [
  'VALIDATION_FAILED',
  'TICKET_NOT_FOUND',
  'COMMENT_NOT_FOUND',
  'TICKET_VERSION_CONFLICT',
  'INTERNAL_ERROR',
]

export class ApiError extends Error {
  readonly status: number
  readonly code: ApiErrorCode
  readonly fieldErrors: Record<string, string[]>
  readonly traceId: string | undefined
  readonly conflictIds: number[]

  constructor(
    status: number,
    code: ApiErrorCode,
    message: string,
    details: Pick<ProblemDetails, 'errors' | 'traceId' | 'conflicts'> = {},
  ) {
    super(message)
    this.name = 'ApiError'
    this.status = status
    this.code = code
    this.fieldErrors = details.errors ?? {}
    this.traceId = details.traceId
    this.conflictIds = details.conflicts ?? []
  }

  get isConflict(): boolean {
    return this.code === 'TICKET_VERSION_CONFLICT'
  }

  static fromProblem(status: number, problem: ProblemDetails): ApiError {
    const code = problem.code && SERVER_CODES.includes(problem.code) ? problem.code : codeForStatus(status)
    const message = problem.detail ?? problem.title ?? `Request failed with status ${status}`
    return new ApiError(status, code, message, problem)
  }
}

function codeForStatus(status: number): ApiErrorCode {
  if (status === 400) return 'VALIDATION_FAILED'
  if (status === 409) return 'TICKET_VERSION_CONFLICT'
  if (status >= 500) return 'INTERNAL_ERROR'
  return 'UNKNOWN_ERROR'
}

export function isAbortError(error: unknown): boolean {
  return hasName(error, 'AbortError')
}

const BASE_URL = '/api'
export const DEFAULT_ACTOR = 'Support Manager'

let resolveActor: () => string = () => DEFAULT_ACTOR

/** The session store owns the current user; main.ts wires it in so this module stays store-agnostic. */
export function setActorResolver(resolver: () => string): void {
  resolveActor = resolver
}

type HttpMethod = 'GET' | 'POST' | 'PATCH' | 'DELETE'

interface RequestOptions {
  method?: HttpMethod
  body?: unknown
  query?: URLSearchParams
  signal?: AbortSignal
  /** Overrides the default for calls that legitimately take longer server-side. */
  timeoutMs?: number
}

export const DEFAULT_TIMEOUT_MS = 15_000

export async function request<T>(path: string, options: RequestOptions = {}): Promise<T> {
  const { method = 'GET', body, query, signal: callerSignal, timeoutMs = DEFAULT_TIMEOUT_MS } = options
  const search = query?.toString()
  const url = `${BASE_URL}${path}${search ? `?${search}` : ''}`

  const headers: Record<string, string> = { Accept: 'application/json', 'X-Actor': resolveActor() }
  if (body !== undefined) headers['Content-Type'] = 'application/json'

  const timeout = AbortSignal.timeout(timeoutMs)
  const signal = callerSignal ? AbortSignal.any([callerSignal, timeout]) : timeout

  let response: Response
  try {
    response = await fetch(url, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      signal,
    })
  } catch (error) {
    if (isTimeoutError(error)) throw timeoutError()
    if (isAbortError(error)) throw error
    throw new ApiError(0, 'NETWORK_ERROR', 'Cannot reach the server. Check your connection and try again.')
  }

  try {
    if (!response.ok) throw await toApiError(response)
    if (response.status === 204) return undefined as T
    return (await response.json()) as T
  } catch (error) {
    // The deadline also covers reading the body.
    if (isTimeoutError(error)) throw timeoutError()
    throw error
  }
}

// By name, not instanceof: the reason of an aborted signal can come from another realm's DOMException.
function hasName(error: unknown, name: string): boolean {
  return typeof error === 'object' && error !== null && (error as { name?: unknown }).name === name
}

function isTimeoutError(error: unknown): boolean {
  return hasName(error, 'TimeoutError')
}

function timeoutError(): ApiError {
  return new ApiError(0, 'NETWORK_ERROR', 'The server took too long to answer.')
}

async function toApiError(response: Response): Promise<ApiError> {
  const problem = await response.json().catch(() => ({}) as ProblemDetails)
  return ApiError.fromProblem(response.status, isRecord(problem) ? problem : {})
}

function isRecord(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null && !Array.isArray(value)
}

export function asApiError(error: unknown): ApiError {
  return error instanceof ApiError ? error : new ApiError(0, 'UNKNOWN_ERROR', 'Something unexpected happened.')
}

/** Message suitable for a toast or an inline error, without leaking server internals. */
export function userMessage(error: unknown): string {
  const apiError = asApiError(error)
  if (apiError.code === 'INTERNAL_ERROR') {
    const reference = apiError.traceId ? ` Reference: ${apiError.traceId}.` : ''
    return `Something went wrong on our side.${reference}`
  }
  return apiError.message
}

/** Second line of a "could not load" state: what the user can do about it. */
export function loadFailureHint(error: unknown): string {
  const apiError = asApiError(error)
  if (apiError.code === 'NETWORK_ERROR') return 'Check that the API is running, then retry.'
  const reference = apiError.traceId ? ` Reference: ${apiError.traceId}.` : ''
  return `The server could not answer.${reference} Retry in a moment.`
}
