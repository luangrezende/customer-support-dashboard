import { toSearchParams } from '@/lib/ticketQuery'
import type { TicketQuery } from '@/types/query'
import type {
  BulkUpdateRequest,
  BulkUpdateResult,
  Comment,
  CreateCommentRequest,
  CreateTicketRequest,
  PagedResult,
  TicketDetail,
  TicketOverview,
  TicketSummary,
  UpdateTicketRequest,
} from '@/types/ticket'
import { request } from './http'

export const ticketsApi = {
  list: (query: TicketQuery, signal?: AbortSignal) =>
    request<PagedResult<TicketSummary>>('/tickets', { query: toSearchParams(query), signal }),

  overview: () => request<TicketOverview>('/tickets/overview'),

  get: (id: number, signal?: AbortSignal) => request<TicketDetail>(`/tickets/${id}`, { signal }),

  create: (body: CreateTicketRequest) => request<TicketDetail>('/tickets', { method: 'POST', body }),

  update: (id: number, body: UpdateTicketRequest) =>
    request<TicketDetail>(`/tickets/${id}`, { method: 'PATCH', body }),

  remove: (id: number) => request<void>(`/tickets/${id}`, { method: 'DELETE' }),

  bulkUpdate: (body: BulkUpdateRequest) =>
    request<BulkUpdateResult>('/tickets/bulk', { method: 'POST', body }),

  addComment: (id: number, body: CreateCommentRequest) =>
    request<Comment>(`/tickets/${id}/comments`, { method: 'POST', body }),
}
