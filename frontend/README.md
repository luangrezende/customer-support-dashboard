# Support Desk – frontend

Vue 3, TypeScript (strict), Vite, Tailwind CSS v4, Vue Router and Pinia.

## Commands

```bash
npm ci
npm run dev        # http://localhost:5173, proxies /api to http://localhost:5080
npm run test       # Vitest
npm run typecheck  # vue-tsc
npm run build      # type check + production build
npm run e2e        # Playwright against a throwaway API + dev server; E2E_BASE_URL=https://host runs it against a deployed instance instead (raise its RateLimiting limits first)
```

## Structure

| Folder            | Responsibility                                                                 |
| ----------------- | ------------------------------------------------------------------------------ |
| `src/types`       | Shapes of the REST contract, one-to-one with the API                           |
| `src/api`         | `fetch` wrapper (ProblemDetails → `ApiError`, `X-Actor` header) and endpoints  |
| `src/lib`         | Pure logic: URL ↔ query mapping, SLA and time formatting, form rules, activity |
| `src/stores`      | Pinia: ticket list, ticket detail, session (acting user), toasts               |
| `src/composables` | Routing, debouncing, shared clock, keyboard shortcuts, async tasks             |
| `src/components`  | `ui` primitives, `app` shell, `tickets` list, `detail` drawer                  |
| `src/views`       | `TicketsView`, the only page; the drawer is its child route                    |

## Design notes

- **The URL owns list state.** Filters, search, sort, page and the open ticket live in the route.
  The view parses the route into a `TicketQuery` and hands it to the list store, which fetches;
  components only ever change the URL. Search typing uses `router.replace` (debounced 300 ms),
  everything else `router.push`, and any filter change resets the page to 1.
- **Stale responses are dropped.** List, overview and detail requests abort the previous one and
  check a generation counter, so a slow response never overwrites a newer one.
- **One write per ticket.** The detail store keeps the last server copy and at most one optimistic
  change laid over it. While a write for a ticket is on the wire, its property controls, edit form
  and comment composer are disabled and the drawer shows "Saving…". The write sends the version
  of the copy on screen, and only that ticket's own responses advance it. A failed change is
  dropped, which rolls the UI back to the server copy.
- **The server decides what the list shows.** Rows and the open ticket update at once, then the
  list and the overview are refetched (debounced 250 ms, one refetch after the last pending write
  settles), so filters, sorting, paging and counts stay true. The latest-request guard keeps an
  older response from overwriting that refetch. Deleting or bulk-changing tickets works the same way.
- **Reads cannot overwrite newer writes.** A fetched ticket older than the one on screen is
  ignored, and each opening of the drawer has its own session id, so a late response from an
  earlier opening is dropped.
- **Conflicts are surfaced, never retried.** A 409 rolls the change back and shows "This ticket
  changed since you opened it" with a Reload action; editing stays off until the fresh copy has
  loaded, and text typed in the edit form is kept. The alert scrolls into view and takes focus;
  after Reload a notice names what the teammate changed and offers a rejected inline change again.
  Bulk changes are all or nothing; a 409 names the tickets that changed. The success toast offers
  Undo: tickets are grouped by their previous value and restored with one bulk request per group,
  using the versions the change returned, so a ticket touched since answers 409 and is left alone.
  Undo restores the field, not an SLA deadline the API already shortened or an original
  resolution time.
- **Fresh data.** The list and the overview refetch every 60 s while the tab is visible, and at
  once when it becomes visible again. The refresh pauses during a write, while a dialog is open
  and while a form has unsaved input. "Updated … ago" in the header shows how old the numbers are,
  and the keyboard icon beside it pauses the refresh (resuming refreshes at once).
- **Hardened URLs.** Page numbers are safe integers clamped to 1-10000, page sizes are 10/25/50/100,
  dates must be real calendar days (a range that runs backwards is dropped) and unknown values
  fall back to the defaults.
- **One clock.** A single shared timer ticking every 60 s drives every SLA countdown and relative
  time on screen.
- **Colour carries meaning.** Neutrals for structure, one teal accent for what can be clicked, and
  red and amber only for breached and at-risk SLAs, so the eye lands on the tickets that need it.
  The SLA bar shows how much of each ticket's window is used.

## Keyboard

`/` focuses search, `N` opens a new ticket, `Esc` closes dialogs and the drawer (or clears the
selection), `Ctrl+Enter` posts a comment. The single-key shortcuts (`/`, `N`) can be turned off from
the keyboard icon in the header (remembered in the browser); `Esc` keeps working.

Toasts pause while hovered or focused, and error toasts stay until dismissed.
