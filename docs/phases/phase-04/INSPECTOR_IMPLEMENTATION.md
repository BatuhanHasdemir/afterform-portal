# Security Inspector implementation

The Inspector uses the existing ES-module frontend and theme. Registration, sign-in, forgot-password and reset-password attach an optional disclosure to the existing form layout. In an expanded desktop layout the content grid allocates 55% to the existing form and 45% to the Inspector. On narrow viewports the disclosure follows the form. The Security page offers all four lessons independently of account activity.

Opening the disclosure enables capture for the next operation. Closing it synchronously removes live content from the DOM, invalidates its recorder and cancels its timers. A later response still reaches the form. When a successful registration, sign-in or reset has an open, functioning Inspector, the normal destination becomes a Continue link immediately after the real request completes. The completed form is cleared and hidden. With the panel closed or unavailable the same success redirects immediately, as before. The forgot-password page keeps its existing generic confirmation.

| Module | Responsibility |
|---|---|
| `web/js/inspector/events.js` | Version 1 event allowlist, safe clones and frozen educational recipes. |
| `web/js/inspector/observe.js` | Coarse classification and an exception-safe consumer callback. |
| `web/js/inspector/timeline.js` | Tab-local capture, stream ordering, time limit, stale-operation invalidation and pure playback state. |
| `web/js/inspector/panel.js`, `mount.js` | Optional lazy mount, rendered panel, playback, focus handling, recovery when rendering fails and synthetic instructor dialog. |
| `web/js/inspector/examples.js`, `detail.js`, `copy.js` | Verified synthetic computations, expandable formula views and Turkish/English labels. |
| `web/css/pages/inspector.css` | Responsive layout, source labels, viewport-scoped modal and keyboard focus through the existing site styles. |
| `web/js/core/api.js`, `web/js/services/auth.js` | Observer notification at existing request boundaries, CSRF refresh and session acceptance. |

Use the timeline list or Previous and Next. Arrow keys and Home/End move within the focused timeline. A single Play/Pause button changes its label and keeps keyboard focus while controlling the presentation timer. Restart returns to the first item. Detailed view expands formula panels and the Instructor view opens an enlarged synthetic-only dialog. Escape closes it and restores focus to its launcher. People who prefer reduced motion retain manual controls. Replay never calls the API.

To demonstrate the runtime and example boundary, open the Inspector before submitting a disposable form. Compare a browser-labeled HTTP outcome with the distinct educational steps. The server badge explains the absence of an approved auth event. For a projector view, use Instructor view from Security or from the form. For real Local recovery, an authorized operator handles the private mail fixture outside the projected view. [Event contract](EVENT_SCHEMA_AND_PRIVACY.md) · [Phase 3 Local flow](../phase-03/AUTH_IMPLEMENTATION.md)
