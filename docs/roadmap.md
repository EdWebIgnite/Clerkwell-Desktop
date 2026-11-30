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
4. ~~Planner smoothing~~ Done: My day, one kind of task, Undo after every change, one add box, the week from today with hours, drag between days, plain words and routine templates, first run, kept quick with 400 tasks.
5. ~~Planner: people I work for, person and company on every task~~ Done: Settings, People and companies; For and Company on every task, in the add box (@Sam, #company), the task panel, a dot on each row, and filters on My day and in projects.
6. ~~Planner: priority matrix view and waiting on~~ Done: Matrix as a project view and on My day, drag between boxes to change priority; Waiting for on a task, Waiting on others on My day with a chase after 3 days. Meeting requests get the same matrix in step 11.
7. ~~Planner: two weeks ahead, recurring routines, my day~~ Done: the Calendar's Two weeks view (meetings, tasks due, clashes, busy and overloaded days, the busy peaks); routines as repeating templates (Assistant routines, step 4); My day with today's meetings and their diary problems, waiting on others and the matrix. The sweep's alerts join My day in step 9.
8. ~~Two companies in billing and money~~ Done: each company has its own Xero organisation, numbering, branding, mailbox, currency and VAT; a company switch on Quotes, Invoices and Money, a badge on each row, and a company on every quote, invoice, bill and money entry. Card spends get theirs from the card in step 12.
9. ~~Sweeps and alerts~~ Done: a sweep at the times chosen (07:00, 12:00 and 16:00 to start) checks the diaries for two days, receipts past 24 hours, overdue invoices and tasks and chases due; a clash or a call with no link today is told at once; notes in the corner and Windows notifications, kept on Overview and My day; quiet outside the working day. Triage groups, budgets, trip gaps and family dates join it with their steps.
10. ~~Diary checks across three calendars~~ Done: each diary can be read from a Google calendar (Settings, Diaries and hours: Clerkwell's Google app, Connect, a calendar per diary), every 15 minutes; the checks (clashes, no link, nobody invited, no time to travel, no agenda) and the two weeks ahead run over them; a clash or no time to travel gets a proposed move on Overview, made only when clicked, in Google too, with Undo.
11. ~~Inbox triage and the meeting request matrix~~ Done: Sort into groups in Mail puts inbox mail into Wants time, Wants money, Needs a decision, Family or FYI (mail categories on the server); moving one teaches that sender, then their domain; Overview's Meeting requests gives each request for time Accept, Suggest a time (with free times from the diary), Delegate or Decline, each a reply drafted in Mail.
12. ~~Card spends, budgets and receipts~~ Done: Money's Cards tab has each card with its company and holder, card statements (Capital on Tap or bank, CSV or OFX) brought in onto the card, budgets per card and category, the 24 hour receipt clock with a chase to draft, a flag (with Move) when a spend looks like the other company's, and the personal spending sheet; the sweep tells of budgets run over and spends on the wrong company.
13. ~~ClickUp both ways, and voice notes to tasks~~ Done: tasks assigned in ClickUp come into the Planner's ClickUp project every 15 minutes; Send to ClickUp on a task makes it there; ticking a ClickUp task off offers to tick it there too; a voice note (a WAV written out on the PC by Windows, or a phone's words pasted) is split into tasks to tick, change and send to ClickUp.
14. ~~Daily summary and weekly agenda~~ Done: Overview's Draft today's summary (done today, tomorrow's diary and what is due, what needs a decision, worth knowing) and Draft the weekly agenda (for Monday's call: last week, the week ahead with what to sort, decisions, money, who is waited on, anything else), each a mail to the people worked for, opened in Mail to read and send.
15. ~~Travel planner~~ Done: Planner, Trips: each trip day by day with its legs (trains, flights, hotels, taxis, the car and its charges, dinners, venues), the gaps flagged (a night with nowhere to stay, nothing getting you between two places, a connection missed, a long electric drive with no charge), a booking mail pasted in to fill a leg, files kept with a leg, and the travel document as a PDF; the sweep tells of a trip in the next two weeks with gaps.
16. ~~Family~~ Done: Planner, Family: school terms and holidays, clubs each week, appointments, and birthdays each year with the gift to sort; reminders (a birthday two weeks ahead until the gift is bought, a holiday a week ahead, an appointment the day before) on the page and in the sweep; each date put in the family diary on a click. Family mail already has its own group (step 11).
17. ~~Connector tools and routines~~ Done: read tools (my_day, priority_matrix, waiting_on, two_weeks, diary_flags, triage, card_spends, trips, family, waiting_for_eddie) and prepare tools (propose_task, propose_meeting_move, draft_reply, draft_summary, draft_chase); each prepared action waits on Overview under Waiting for you to confirm, with Confirm (Undo for a task or a move; a mail only opens in Mail) or Decline; routines in Instructions (morning sweep, today's summary, weekly agenda, reconcile this week, plan this trip, sort the inbox).
18. ~~Showcase pack~~ Done: `docs/showcase/` holds the one-page PDF mapping each duty to a tool (`duties.pdf`, from `duties.md`), the application note to fit to the ad, and the shot list for the 3 minute recording (made on Windows with the app's Recording tool, on the demo data).

## PA automation

The owner's top goal: the app does the routine steps and the person only checks, approves and sends.

1. ~~Morning sweep~~ Done: once a day at a set time (08:00 on weekdays to start; later the same day if the app wasn't open, never twice) it sorts every inbox into the triage groups, lists sent mail gone quiet with Draft a chase and Stop waiting, checks the diaries with their fixes, and matches receipts in mail to card spends, keeping the sure ones; Your morning on My day says what it did, with Undo; the connector reads it (morning_sweep). Mail has Waiting for a reply and Nudge me.
2. ~~Friday reconcile~~ Done: once a week (Friday 15:00 to start; later that day or the next working day if the app wasn't open, never twice for one week) it goes over every card spend since the last one: receipts matched from the week's mail again, spends on the other company with Move, categories set from the shop's past when sure and suggested otherwise, a receipt chase drafted to each card holder, budgets over or within 10%, overdue invoices with Draft a chase and the payments in, and the weekly summary with a card spends section; Your Friday reconcile on My day, with Undo; the connector reads it (friday_reconcile).
3. ~~Month-end~~ Done: once a month (the first working day at 09:00 to start; later that month if the app wasn't open, never twice for one month) each company gets a pack in its folder (`Month-end/2026-11 November`): every card spend's receipt, the month's bills and card statements copied in, a spends sheet keeping each spend's own words, the personal spending sheet and a one-page summary; the receipts still missing with a chase per card holder, spends on the wrong company and categories with Undo, and a mail to each company's accountant with the pack attached, opened in Mail; Your month-end on My day; the connector reads it (month_end).

## Planner picks

Features the owner picked for the Planner after the plan was done, built on branches of their own.

6. ~~Renewals and important dates~~ Done (branch `planner-b`): Planner, Renewals for what expires or renews (MOT, car, home and travel insurance, passports, driving licences, the TV licence, contracts, memberships, subscriptions, warranties), each with who or which company it is for, the date, how often, cost, provider, notes, files and reminders (30 and 7 days before; a passport six months). Reminders go in the sweep (so the morning card and Overview) with Make a task, Put in diary and Renewed, each with Undo. Webignite's dormant renewals (`Core/Renewals`, the `renewals` table) are the base, with the household's kinds added.
7. ~~Travel profiles~~ Done (`planner-b`): Trips, Travel profiles: per person (passport with its number in Windows' password store and shown masked, issuing country and expiry; frequent flyer, railcard and hotel cards, numbers masked; seat; food; airports, stations; hotels). A trip lists its travellers with their summary and Copy to booking; a passport running out before the trip ends or within six months of coming home is warned of on the trip and in the sweep, and each passport keeps a renewal in step.
8. ~~Time zones~~ Done (`planner-b`): a time zone on contacts (and on diary entries from an invite that names one); the diary, the Calendar's day panel and Overview's Diaries card show the time abroad beside it ("15:00 UK · 10:00 New York"); the diary checks flag a meeting outside 08:00 to 20:00 for anyone whose zone is known. IANA and Windows ids both read.
9. ~~School calendar and kit lists~~ Done (`planner-b`): Family, Import term dates from a school's calendar link (https or webcal) or an .ics file: holidays, half terms, INSET days and term starts and ends, updated on a second import and never added twice, with Undo. Kit and packing lists per club, weekday or trip, ticks starting again each week (or per trip), on My day on the day ("Noah: PE kit: shorts, ...").
10. ~~Tuck the timer away~~ Done (`planner-b`): the work isn't billed by the hour, so Time is off the Planner ribbon (still last under More and in search, its data kept), the timer is off the bar beside the dock and the task panel and isn't offered as a widget; a timer left running still shows in the top bar.

## Fitted to the job

What the PA role in the brief needs on top of the order above, agreed with Eddie. Each goes into the step it belongs to, or a step of its own after 17.

- Done: Overview for an assistant. Three headline cards (diary problems, receipts to get in, needs a decision) in place of the money cards, and a Diaries card to schedule and change all three calendars from the page. Diaries have calendars, the diary checks run two weeks ahead, and times show in the diaries' zone first with the assistant's beside it, the working window following UK summer time.
- Mail groups are the person's own: the five triage groups are only where it starts, and triage learns whatever groups there are.
- The books, for reconciling, not invoicing: a reconcile list per company (what needs a receipt, a category or a match, with the likely match; Xero's API can't press Reconcile, so Clerkwell prepares it and lists what to tick off in Xero), a receipt inbox (dropped, photographed or forwarded, booking mails picked up by themselves, matched by amount, date and shop), the 24 hour receipt clock with draft chases, the wrong-company flag with the fix suggested, card budgets by kind with a warning before one runs out, the personal spending sheet kept as it goes and exported, and a month-end checklist per company. Quotes and invoices stay in the app, out of the way.
- Meeting prep for tomorrow: who, agenda, link, travel time and notes for each meeting, ready for the daily summary.
- Done (Planner pick 7): travel profiles. Still to come: the EV's range and charging card.
- Done (Planner picks 6 and 7): document expiry, on Renewals, with passports checked against trips.
- Children: a card per child with school, clubs, sizes and what they need next. Term dates read in and kit lists are done (Planner pick 9).
- Gifts and occasions: birthdays, who is buying what, the budget, bought and sent.
- Household contacts: school, GP, dentist, cleaner, garage, kept apart from business contacts.
- Holidays and leave: their holidays block the diaries; the assistant's 10 paid days tracked.
- The second business's own diary: deadlines, launches and events, so its busy peaks show.
- The assistant's own side: a monthly invoice to them in rand and an hours log against the 20 a week.

## Looks

The app is getting more than one style to try side by side, so we can see what works. Colours and style are separate choices (Settings, Style), and Classic stays as it is.

- **Airy** covers the whole app: Classic's soft grey page (a white page was tried and was too bright), flat cards, soft boxes, light borderless toolbars, taller sidebar rows, and its own touches on Mail, writing a mail, the Projects list and board, and Chat. Every screen has been drawn in it and looked over. The client page's folding rows, Files' side list and rows, and Settings' side menu have had their own pass too. What's left is whatever shows up in daily use.
- **Light sidebar** works with every style and palette.
- **The menu is a choice too**: a dock along the bottom, which a new install starts with, or the sidebar. The third, a Menu button that opened every page over the one on screen, was taken out on 25 Nov 2026 as nobody used it; the dock's More (or Ctrl+M) opens that same menu, and a PC that had the button gets the dock.
- Still to build: **Compact** (dense, small corners, thin lines) and **Soft** (rounder, pill buttons, tinted panels).
- Later, if styles aren't enough: a density choice, and bigger layout changes such as a top bar.
- Small text sizes now have names every page uses, and Airy makes each a size bigger. Body text and headings are unchanged.
