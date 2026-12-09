import type { AssistReply, AssistSummary, TriageRequest, TriageSuggestion } from '@/types/assist'
import { request } from './http'

export const assistApi = {
  triage: (body: TriageRequest) => request<TriageSuggestion>('/assist/triage', { method: 'POST', body }),

  summarize: (ticketId: number) =>
    request<AssistSummary>(`/tickets/${ticketId}/assist/summary`, { method: 'POST' }),

  draftReply: (ticketId: number) => request<AssistReply>(`/tickets/${ticketId}/assist/reply`, { method: 'POST' }),
}
