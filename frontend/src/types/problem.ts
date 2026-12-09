export type ServerErrorCode =
  | 'VALIDATION_FAILED'
  | 'TICKET_NOT_FOUND'
  | 'COMMENT_NOT_FOUND'
  | 'TICKET_VERSION_CONFLICT'
  | 'INTERNAL_ERROR'

/** RFC 9457 problem details plus the API's stable `code`. */
export interface ProblemDetails {
  type?: string
  title?: string
  status?: number
  detail?: string
  instance?: string
  code?: ServerErrorCode
  errors?: Record<string, string[]>
  traceId?: string
}
