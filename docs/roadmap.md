# The plan

The order Clerkwell is built in, one PR per step. When a step is done, mark it here and add what it made to [architecture.md](architecture.md) in the same PR. The full brief for each step is in the project's first message; the Planner comes first because every request, mail, meeting, trip, receipt and family date ends up as something to do.

## The browser rule

The app has no browser engine of its own, to stay small and light on memory. WebView2 is allowed for the web tools below that need a page drawn as a browser draws it, on these terms:

- It uses the WebView2 that Windows already has and keeps up to date. None is shipped with the app. A PC without it is told so, with where to get it, and the rest of the app carries on.
- It starts when one of those tools' windows opens and is shut down when the window closes. While open it costs roughly 200 to 400 MB in its own `msedgewebview2.exe` processes; closed, nothing.
- Nothing at start-up touches it. `WebView2Tests` checks on Windows that no WebView2 process is left after it is closed (`tools/Measure` runs on Linux, where there is no WebView2).
- Mail keeps its own light renderer. Nothing outside the web tools uses WebView2.
- The Browser and phone preview tool is one of the web tools: a window of its own under Web tools, on the same terms. It is for looking at and testing sites, not a replacement for the PC's browser, so links elsewhere in the app still open in that.
- WebView2 is Windows only, so `tools/Snapshot` (which runs on Linux) needs a stand-in, as `IVideoTools` is for video.

How it is hosted (built in step 4): Microsoft's own small wrapper (`Microsoft.Web.WebView2`, only its `Core` library and loader, under 1 MB) drawing in a plain pane of the tool's window. A tool asks `services.NewBrowser()` for an `IWebEngine` and disposes it when its window closes; see Page to PDF or picture in [architecture.md](architecture.md). Avalonia's own `Avalonia.Controls.WebView` was looked at and left: it is free now, but the tools need the browser's developer tools (whole-page pictures, pretending to be a phone), which Microsoft's wrapper gives directly.

## Order

1. ~~Copy, rename and trim~~ Done: Clerkwell is its own app; Site check, Site crawler, DNS records, Web helpers and Screen ruler are off.
2. ~~Demo data and banner~~ Done: Settings, Demo data. Two companies, three calendars, mail, quotes and invoices, card spends, in a folder of their own, off everything real. The trip and the voice note join the demo with steps 15 and 13.
3. ~~Planner review as a new person~~ Done: [planner-review.md](planner-review.md), with what step 4 should do.
4. Planner smoothing: fewer places, one way to do each thing, quick add, drag and drop, Undo, empty states, first run.
5. Planner: people I work for, person and company on every task.
6. Planner: priority matrix view and waiting on.
7. Planner: two weeks ahead, recurring routines, my day.
8. Two companies in billing and money, each with its own Xero organisation, numbering, branding, mailbox, currency and VAT.
9. Sweeps and alerts.
10. Diary checks across three calendars.
11. Inbox triage and the meeting request matrix.
12. Card spends, budgets and receipts.
13. ClickUp both ways, and voice notes to tasks.
14. Daily summary and weekly agenda.
15. Travel planner.
16. Family.
17. Connector tools and routines for anything not yet covered.
18. Showcase pack: a short screen recording, a one-page PDF mapping each duty to a tool, and the application note.

## Looks

The app is getting more than one style to try side by side, so we can see what works. Colours and style are separate choices (Settings, Style), and Classic stays as it is.

- **Airy** covers the whole app: Classic's soft grey page (a white page was tried and was too bright), flat cards, soft boxes, light borderless toolbars, taller sidebar rows, and its own touches on Mail, writing a mail, the Projects list and board, and Chat. Every screen has been drawn in it and looked over. The client page's folding rows, Files' side list and rows, and Settings' side menu have had their own pass too. What's left is whatever shows up in daily use.
- **Light sidebar** works with every style and palette.
- **The menu is a choice too**: a dock along the bottom, which a new install starts with, or the sidebar. The third, a Menu button that opened every page over the one on screen, was taken out on 25 Nov 2026 as nobody used it; the dock's More (or Ctrl+M) opens that same menu, and a PC that had the button gets the dock.
- Still to build: **Compact** (dense, small corners, thin lines) and **Soft** (rounder, pill buttons, tinted panels).
- Later, if styles aren't enough: a density choice, and bigger layout changes such as a top bar.
- Small text sizes now have names every page uses, and Airy makes each a size bigger. Body text and headings are unchanged.
