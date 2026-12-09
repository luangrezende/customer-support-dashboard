import type {
  AssistReply,
  AssistSummary,
  TriageRequest,
  TriageSuggestion,
} from "@/types/assist";
import { request } from "./http";

/** The language model can take a while server-side. */
export const ASSIST_TIMEOUT_MS = 30_000;

export const assistApi = {
  triage: (body: TriageRequest) =>
    request<TriageSuggestion>("/assist/triage", {
      method: "POST",
      body,
      timeoutMs: ASSIST_TIMEOUT_MS,
    }),

  summarize: (ticketId: number) =>
    request<AssistSummary>(`/tickets/${ticketId}/assist/summary`, {
      method: "POST",
      timeoutMs: ASSIST_TIMEOUT_MS,
    }),

  draftReply: (ticketId: number) =>
    request<AssistReply>(`/tickets/${ticketId}/assist/reply`, {
      method: "POST",
      timeoutMs: ASSIST_TIMEOUT_MS,
    }),
};
