# Clerkwell Desktop: where we are (handover, 29 Nov 2026)

For the next working session. Read this with `CLAUDE.md` (the house rules), `docs/architecture.md` (the map of the app, kept up to date in every PR), `docs/adding-things.md` (recipes) and `docs/roadmap.md` (the order of work).

## Who and how we work

- Eddie is applying for a remote PA job supporting two business owners and their two companies (Xero, Google Workspace, ClickUp, Capital on Tap, Zoom). Clerkwell is what he shows to get the job and what he uses to do it. It runs on his PC only, on demo data until he is hired.
- Standing rules from Eddie:
  - One PR per step. Merge it as soon as CI is green, then start the next.
  - Before and after screenshots of UI changes.
  - Plain British English, short and to the point, no em dashes, no AI-sounding writing.
  - Ask when a choice is his to make; otherwise pick the sensible default and say so.
  - Never push to `EdWebIgnite/Webignite-Desktop`. Anything useful for Webignite goes in `docs/for-webignite.md`.
- Security, not negotiable:
  - No secrets, bank details or real names from the job in the repo (it is public).
  - Claude and ChatGPT only ever draft or suggest. They never approve, send, pay, book or delete.
  - Xero writes are drafts; approving and sending happen only on Eddie's click.

## Commands

```bash
dotnet build Clerkwell.slnx
dotnet test --solution Clerkwell.slnx --no-build
dotnet run --project tools/Snapshot --no-build -- shots > snap.log 2>&1
dotnet run --project tools/Measure --no-build
```

- Snapshot: grep the log for `^FAIL`, `check(s) failed` and `Unhandled`.
- Measure limits are in `tools/Measure/limits.json`. CI fails on them, so run it before pushing anything that touches styles or animations.
- Don't rebuild while a snapshot run is going: it uses the built files.

## Done

- Step 1 (copy, rename and trim): Webignite's `main` at `4d620d7` copied in; everything renamed to Clerkwell (projects, namespaces, data folder, `CLERKWELL_DATA_DIR`, update feed, release pack `ClerkwellDesktop`, connector `clerkwell`, icon); Site check, Site crawler, DNS records, Web helpers and Screen ruler taken off with what only they used; no built-in sync server and no sign-in screen at start; the sync server image workflow removed.
- Step 2 (demo data and banner): Settings, Demo data switches and restarts; the demo has its own folder (`Demo` inside the real one), keeps secrets in memory and stays off Xero, sync, backups, mail and sending; `DemoData` in Core, `DemoLoader` in Desktop. The connector also opens the demo while it is switched on, so Claude and ChatGPT can be shown working on it.

- Step 3 (Planner review): [planner-review.md](planner-review.md). The screenshot tool draws every Planner page empty and with the demo under `review/`. Main finding: tasks nobody is given stay inside their project, so My tasks, Home and the Calendar miss them.

- Menu: no side tray. The tabs across the top open a drawer of their pages on hover. Eddie wants to change the dock later, so it stays as it is for now.
- Overview for an assistant (PR 18): Diary problems, Receipts to get in and Needs a decision in place of the money cards, and a Diaries card to add and change appointments in every diary.
- Menu fixes: the drawer no longer flickers (drawn in the overlay layer); the middle button opens a page in a window of its own; the dock is off by default, with Settings, Menu offering the tabs, the dock or both; the top bar has My pages, the bell, Settings and More (version, Check for updates).

## Still open

- Amounts show in the currency picked in Settings, Quotes and invoices (GBP by default, `Money.Show`); a quote or invoice shows in its company's currency (`Money.Show(amount, currency)`). Money's month totals add every company's amounts as they are, so two companies in different currencies would mix.
- Background reads from Xero (payments, documents, clients, bills) still use the organisation connected in Settings; reading each company's organisation in turn is still to do.
- The first release on the Clerkwell repo (0.2.1) was built from Webignite's code before the rename, so it is named Webignite. Clerkwell's updater ignores it; Eddie can delete it under Releases.
- Dependabot came across with the copy and opened package PRs on Clerkwell. Leave them until step 1 is merged, then let them rebase.
- Clerkwell needs its own Xero app (Client ID typed in Settings, never in the repo).
- Big screens: scrolling pages are a centred column (1440 at most, forms 1040), My day's list a reading width.
- Dusk: a dark look with muted pastels, in Settings, Light and dark.
- Drawers: no light-dismiss (it shut the drawer the moment it opened); `DrawerHoverTests` moves the mouse as a person would.
- Files: tabs along the top, as in File Explorer.
- Mark-up: no gap above the picture; any pen colour from a wheel, with recent colours, hex and pastels.
- Undo after every change: a note and Ctrl+Z for task changes, appointments and every delete (`UndoJournal`, `TaskUndo`).
- One add box: My day and a project's Add task read "Call the school Friday at 3pm @Sam #Family !" (`TaskTyping`).
- Week from today with hours: meetings placed by time, clashes side by side and outlined, + on a day to add a task.
- Drag between days in the week and the month, and to a time in the week's hours, with Undo.
- Plain words in the Planner, sync-only bits hidden, and templates for an assistant's routines.
- First run: a card asks your name, who you work for, the time zones and your hours; Settings, Diaries and hours opens it again.
- Speed: Measure fills the Planner with 400 tasks and 60 meetings and holds opening My day, each Calendar view and a move to 1.5 s (`plannerMilliseconds`); it found the week at 51 MB, now 31.5 MB. Step 4 is done.
- Step 5: people I work for and companies, on every task, with dots, filters and Settings.
- Step 6: the priority matrix and waiting on, with chases.
- The light look is built on Nord, each area's icons have its colour, and the ribbon has depth.
- Step 7: the two weeks ahead view, and today's meetings with their problems on My day.
- Step 8: two companies in billing and money (`CompanyBilling` in Core). Each company's Xero organisation is used when its quotes, invoices, credit notes and bills are written or sent; the background reads (payments, documents, clients, bills from Xero) still read the organisation connected in Settings only, so a second organisation's payments aren't picked up yet.
- Studio and Domains and hosting are off (Eddie: not for the PA job). The image tools in Tools stay. Renewals' rules (`Core/Renewals`, the store's `renewals` table, `AssistantBusiness.ListRenewals` and the rest) are left in but nothing reaches them (search and the diary no longer lead there); take them out in a cleanup PR.
- Step 9: sweeps and alerts (`Core/Alerts/Sweep.cs`, `SweepWatch`). Steps 11, 12, 15 and 16 add their checks to `SweepFacts` and `Sweeps.Check`: triage groups, budgets, trip gaps and family dates.
- Step 10: Google diaries (`GoogleCalendarSession` in Services, `GoogleDiaries` in Desktop, `GoogleEvents` and `DiaryProposals` in Core). Clerkwell needs its own Google app (Google Cloud console: a Desktop app OAuth client with the Calendar API on); its ID and secret are typed in Settings, never in the repo. Untested against Google itself yet: try it with the spare Google account the brief names. The sign-in listens on port 53682.
- Step 11: inbox triage (`Core/Mail/Triage.cs`, Sort into groups in Mail, learning in setting `triage-learned`, shared) and meeting requests (`Core/Mail/MeetingRequests.cs`, `MailTriage`, Overview's Meeting requests). Who matters is everyone in Contacts and every client; a VIP list could come later.
- Step 12: cards, budgets and receipts (`Core/Finance/Cards.cs`, `CardsViewModel`, setting `cards`, shared). Personal spends are a Personal category, which the books file under Other expenses; ask the accountant whether they should go to a director's loan account instead.
- Step 13: ClickUp (`Core/Projects/ClickUp.cs`, `Services/ClickUp/ClickUpClient.cs`, `ClickUpSync`; token in the secret store as `clickup-token`, setting `clickup`) and voice notes (`Core/Projects/VoiceNotes.cs`, `Clerkwell.Tools/VoiceNoteReader.cs` with System.Speech, Windows only, WAV only). Untested against ClickUp itself: try it with the free ClickUp account the brief names. Windows' dictation is rough; a phone's own written-out words are better when there are any.
- Step 14: the daily summary and weekly agenda (`Core/Overview/Briefs.cs`, `BriefDrafts`). The call is taken to be on Mondays; make it a setting if the job's call is another day.
- Step 15: the travel planner (`Core/Travel/Trips.cs`, `TripsViewModel`, `Clerkwell.Tools/TravelPdfMaker.cs`, setting `trips`, shared). Booking mails are pasted in; a Make a leg from this mail on Mail's right-click menu would be the next step.
- Step 16: family (`Core/Family/FamilyDates.cs`, `FamilyViewModel`, setting `family`, shared). The demo's children, Ella and Noah, are invented.
- Step 17: connector tools and routines (`Services/AssistantPa.cs`, `Connector/PaTools.cs`, `Core/Assistants/Proposals.cs`, `AssistantProposals`, Instructions). Prepared actions wait in setting `assistant-proposals` (30 at most).
- Step 18: the showcase pack in `docs/showcase/`: `duties.pdf` (one page, from `duties.md`), `application-note.md` and `recording-script.md`. The brief carried no copy of the job ad, so the duties are worked from the brief; check them against the ad before sending. The recording is still to be made on Windows, on the demo data.
- All 18 steps of the plan are done.
- The menu is a ribbon as in Word: tabs Mail, Planner, Accounts (was Business), Computer, Tools, with the top bar's buttons on the same row and the tab's pages beneath; the hover drawers are gone.
- Tidy (group 4): the side tray's UI, Ctrl+B and its pane chips are gone; `SidebarViewModel` stays as the model of what is on the menus, its groups now the ribbon's tabs, so More and the dock match the ribbon. Contacts is on the Mail tab only; Mark-up sits with the screen tools on Computer. Website and South African leftovers are out of the copy (the PayFast link and setting show only for documents in Rand). One word per action (Remove; Mail keeps Delete, documents Xero's words, files the Recycle Bin's). Every typed font size is a named one (`Styles/Sizes.axaml`). Settings has Account and sync back and its sections in order.
- The eight smaller headings typed as `Text14` on Trips, Family and Projects never had a size (the name wasn't defined), so they showed at the heading's own 16; the name is gone from them so they look as they did. Give them `Text14` if they should be smaller.
- PA automation 1, the morning sweep (`Core/Alerts/MorningSweep.cs` for the schedule, result and card lines; `Core/Mail/Unanswered.cs`; `Core/Finance/ReceiptMatching.cs`; `MorningSweeper`, `InboxSorting`, `MailWaiting` in Desktop; `MorningCardPart` and `MorningCardView` on My day; `SettingsMorningSweepViewModel`). Settings `morning-sweep-settings`, `morning-sweep` (today's result), `morning-sweep-last` (yyyy-MM-dd), `reply-waiting` (nudges and stopped waiting) and `receipt-matches` (Not this), all on this PC. Untested against real mail: sorting goes through the same `SetCategoryAsync` as the button but has only run on the demo; receipt matching has only seen the demo's two mails, so expect to tune `ReceiptMatching`'s words and the shop matching (a sender such as "Amazon Marketplace" or a payment provider's address won't match the shop by name); PDF text is read with Pdfium off the screen's thread, scanned receipts have no text and fall back to the subject, sender and body; mail not yet on this PC is fetched (20 at most) only when its subject or preview reads like a receipt. The Nudge me tick works for Send only, not Send later (the Message-ID is made when it goes). Receipt finding now lives in `ReceiptFinding`, shared with the Friday reconcile.
- PA automation 2, the Friday reconcile (`Core/Alerts/FridayReconcile.cs` for the schedule, the spends covered, budgets, chase groups, the summary's spends section, the result and card lines; `Core/Finance/CategorySuggestions.cs`; `Cards.ChaseAll`; `FridayReconciler` and `ReceiptFinding` in Desktop; `FridayCardPart` and `FridayCardView` on My day; `SettingsFridayReconcileViewModel`). Settings `friday-reconcile-settings`, `friday-reconcile` (the latest result, shown for a week) and `friday-reconcile-last` (yyyy-MM-dd), all on this PC. Untested against real data: the payments in are the money-in entries recorded since the last run (from a statement or Record payment), not a separate record of statement imports; the overdue invoice chase needs Xero connected (it reads the invoice first, as Overview's does) and only covers invoices in Xero; receipt matching over the week has only seen the demo's mail. A missed run catches up on the next working day only (Monday to Friday, not the diaries' working days). Month-end is done (next bullet).
- PA automation 3, the month-end (`Core/Alerts/MonthEnd.cs` for the schedule, names, pack contents, copy plan, sheet, summary, accountant's mail, result and card lines; `CardStatementFile` in `Core/Finance/Cards.cs`; `MonthEndRunner` and `CardStatementKeeping` in Desktop; `MonthEndPdfMaker` in Tools; `MonthEndCardPart` and `MonthEndCardView` on My day; `SettingsMonthEndViewModel`; accountant and folder on `CompanyBillingEdit`). Settings `month-end-settings`, `month-end` (the last result, shown until dismissed), `month-end-last` (yyyy-MM) and `card-statements`, all on this PC. Untested against real data: the packs have only been made from the demo's text receipts and on Linux (Windows paths, OneDrive folders and long names untested; names are cut at 60 characters); the Shop column, summary and receipt names use the saved shop's name through `MonthEnd.ShopOf` (`Shops.NameFor`), so changing a shop changes the names the next run copies (a file already copied under the old name stays, and the new one is copied beside it); card statements are only kept from now on (ones brought in before this have no copy); a statement whose days straddle two months goes in both; the summary PDF reuses the travel document's plain drawing and runs over a page when there are many missing receipts; files are never deleted from a pack, so a receipt copied in and later taken off its spend stays in the folder and the zip (made again each run from what is in the folder); the accountant mail goes from the everyday mailbox, not a company's own. A missed month catches up only within the same month.
- Shop names with several spellings (`Core/Finance/Shops.cs`; `ShopEditing`, `ShopNameFlyout`, `SettingsShopsViewModel` and `ShopsSettingsView` in Desktop). Setting `shops`, shared. Every shop comparison goes through `Shops.Key` (category suggestions, receipt matching, the other company check); the shops are an optional last argument, so callers that don't pass them get only the fallback (text before the first digit). A spend's `Party` (the bank's text) is never rewritten: the name is worked out on show. Untested against real statements: the whole-word rule means "PRETAMANGER" needs a spelling with stars (PRET*A*MANGER); "This is the same shop as…" keeps the bank's text up to its first number as the spelling; the look-alike list joins texts with the same start or one inside the other (four letters at least) and may group unrelated short names. There is no search over spends yet; `Shops.Finds` (the name or the bank's text) is ready for one. Rematching after a change sets categories and keeps receipts that become sure, with the card's Undo, but never takes back what was set before.
- Branches `shop-names` and `month-end` joined in `money-join`. The bank's own text is now kept: `MoneyEntry.Original` (JSON `original`, null when it equals `Party`) is written by `BankImport.Apply` and `Cards.FromStatement` whenever the line gets another name, and read through `MoneyEntry.AsOnStatement`, `Shops.Raw`/`Both` and the records the Friday, morning and month-end cards keep. Entries brought in before this have no original, so a spend a bank rule renamed earlier still shows only its name (its text may be in its note). Bank statement lines with no name typed now take the statement's text as the party instead of leaving it empty with the text in the note. Matching (shop keys, bank rules, receipts) still goes by the party, not the original. The demo's bank rules (`DemoData.BankSetup`) rename three card texts so the feature shows.
