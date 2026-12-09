# Support Desk – frontend

Vue 3, TypeScript (strict), Vite, Tailwind CSS v4, Vue Router and Pinia.

## Commands

```bash
npm install
npm run dev        # http://localhost:5173, proxies /api to http://localhost:5080
npm run test       # Vitest
npm run typecheck  # vue-tsc
npm run build      # type check + production build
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
- **Optimistic edits with exact rollback.** The detail store keeps the last server copy and a list
  of pending changes; the UI shows one laid over the other. A failed change is removed from the
  list, which rolls back only that change. Saves to the same ticket run one at a time and each
  sends the version the previous save returned.
- **Conflicts are surfaced, never retried.** A 409 shows "This ticket changed since you opened it"
  with a Reload action. Bulk changes are all or nothing; a 409 names the tickets that changed.
- **One clock.** A single shared timer ticking every 60 s drives every SLA countdown and relative
  time on screen.

## Keyboard

`/` focuses search, `N` opens a new ticket, `Esc` closes dialogs and the drawer (or clears the
selection), `Ctrl+Enter` posts a comment.
