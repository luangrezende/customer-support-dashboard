import type { TicketCategory, TicketPriority } from './ticket'

/** `model` when the language model answered, `rules` when the local fallback did. */
export type AssistSource = 'model' | 'rules'

export type Sentiment = 'calm' | 'concerned' | 'frustrated'

export interface TriageRequest {
  title: string
  description: string
}

export interface TriageSuggestion {
  priority: TicketPriority
  category: TicketCategory
  sentiment: Sentiment
  rationale: string
  source: AssistSource
}

export interface AssistSummary {
  summary: string
  nextStep: string
  source: AssistSource
}

export interface AssistReply {
  draft: string
  source: AssistSource
}
