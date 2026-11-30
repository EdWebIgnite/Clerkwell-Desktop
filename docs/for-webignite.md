# For Webignite

Things done in Clerkwell that may be worth carrying back to Webignite. Each line says what it is and where to find it (PR or files), so it can be copied across by hand. Webignite is never changed from this repo.

| What | Where | Notes |
| --- | --- | --- |
| `PageCapture.Address` and `PageCapture.StatusWords` no longer lean on `SiteCrawl` | `Core/Web/PageCapture.cs`, step 1 PR | Only matters if Webignite ever drops the crawler. |
| Planner review findings that apply to Webignite as much | [planner-review.md](planner-review.md) | Tasks given to nobody never reach My tasks, Home or the Calendar; "This week" on a Sunday shows the week ending; Week has no hours, so overlapping meetings look fine; My tasks' empty text still mentions Week. |
| A currency setting: `Money.Show` and `Currencies` instead of `Money.Rand` | `Core/Documents/Currencies.cs`, Settings, Quotes and invoices | Webignite would keep ZAR as its default; the rename makes the one place amounts are formatted obvious. |
| Tasks given to nobody count as mine, and "task" instead of "to-do" on screen | `ProjectRules.IsMine`, step 4b PR | For Webignite with a partner, "given to nobody" might better stay strict; the plates widget already keeps it strict for the partner. |
| My day: Home and My tasks as one page, with today's meetings | `ProjectsViewModel` `myDay`, `MyDayMeeting`, step 4c PR | Webignite's Home widgets would be lost; it may want My day as a widget instead. |
| Diary as a third view of the Calendar | `CalendarViewModel.IsDiary`, step 4c/4d PR | Same as Week was folded in; `NowIn` sends the old Diary page to the Calendar. |
| My tasks groups show their first six with Show more | `ProjectsViewModel.GroupFirst`, `MyMoreRow` | Webignite's My tasks draws every row too; worth it with a long list. |
| Drawers under the top tabs, in place of a side tray | `MainWindow.Drawer.cs`, `MainDrawerPart`, `AreaBar.Hovered` | Eddie wanted the app not to look like every other one with a side tray. |
| Middle button opens a page in a window of its own, and the dock as a choice (top tabs, dock or both) | `BarTab.PopOut`, `DrawerItem.PopOut`, `MenuPlaces`, `MenuBarView` | In Webignite the middle button on the dock opens a new tab; a window of its own may suit there too. |
| Dusk: a dark look with muted pastels, not as dark as the others | `Styles/Palette.Dark.Dusk.axaml`, `DarkPalette.Dusk` | Only colours; drop in the file and the Settings button. |
| Tabs inside Files, as File Explorer has them | `Core/Files/FolderTabs.cs`, `FilesViewModel.Tabs.cs` | A middle click on a folder now opens a tab inside Files rather than a second Files page. |
| Mark-up: any pen colour from a colour wheel, recent colours, hex and pastels; the picture at the top of its box | `MarkColour`, `Controls/ColourWheel.cs`, `MarkupView` | The gap above the picture is in Webignite too (a fixed-height box centred in a taller row, and the picture centred in the box). |
| Undo after every task change, and Ctrl+Z for the newest change anywhere | `Core/UndoJournal.cs`, `Core/Projects/TaskUndo.cs`, `ProjectService.Undoable` | Webignite offers Undo after deletes only. |
| A ribbon under the tabs, as Word's, in place of hover drawers | `MainDrawerPart.RibbonItems`, `MainWindow.axaml` | Clerkwell renamed Business to Accounts for the PA job; Webignite would keep Business. |
| An add box that reads the day, time, person, project and priority from the line | `Core/Projects/TaskTyping.cs` | Works the same for Webignite's to-dos and project tasks. |
| Week from today with hours, clashes side by side | `Core/Calendar/DayHours.cs`, `Controls/HoursColumn.cs`, `PlannerView` | Planner review: the old Week stacked meetings in a list, so overlaps looked fine. |
| Share, Messages and Inbox hidden until signed in to sync | `ProjectsViewModel.CanShare`, `MainDrawerPart` | Webignite has a partner, so it may want them always. |
| A first-run card on empty real data | `Core/Calendar/FirstRun.cs`, `MainFirstRunPart`, `FirstRunView` | Webignite would ask different things (the business, Xero), but the shape carries over. |
| Who a task is for and its company, with filters and colours | `Core/People/Companies.cs`, `ProjectTask.For`, `CompanyId` | Webignite could use For for the client contact a task is for. |
| A cool light look built on Nord (grey page, steel-blue buttons), and one colour per area for its icons | `Styles/Palette.Light.Clerkwell.axaml`, the `Area*` brushes in every palette | Webignite could take the area colours with its own palette. |
| A priority matrix view, and waiting on someone outside with a chase | `Core/Projects/Matrix.cs`, `ProjectsViewModel.Matrix.cs` | Waiting on a client's reply or content fits Webignite as well. |
| Companies that bill their own way: Xero organisation, currency, VAT, numbering, branding and mailbox, with a company switch on the billing pages | `Core/Documents/CompanyBilling.cs`, `AppServices.XeroApiFor`, `MailDrafts.InvoiceMailboxFor`, `AppSettings.BrandFor` | Webignite bills as one business; the VAT on documents (worked out line by line, as Xero does) is what it would need if it registers. |
| Studio and Domains and hosting taken off | removal PR | Clerkwell only: both stay in Webignite, where they belong. |
| A sweep at chosen times, urgent things told at once, quiet outside working hours | `Core/Alerts/Sweep.cs`, `SweepWatch`, Overview's From the sweep | Webignite could sweep for sites down, renewals and overdue invoices the same way. |
| Diaries read from Google Calendar, and proposed fixes made on a click | `Core/Calendar/GoogleEvents.cs`, `DiaryProposals.cs`, `Services/Google/GoogleCalendarSession.cs`, `GoogleDiaries` | Webignite's calendar is on this PC only; the same reader would bring Eddie's Google calendar in. `LoopbackReceiver` now names the service it waits for. |
| Inbox triage groups that learn from corrections, and a meeting request matrix with drafted replies | `Core/Mail/Triage.cs`, `MeetingRequests.cs`, `MailTriage`, `MailViewModel.Triage.cs` | Webignite could triage into its own groups (Quotes wanted, Support, Invoices) the same way. |
| Cards with budgets, a 24 hour receipt clock and chases, a wrong-company flag, and card statements brought in onto a card | `Core/Finance/Cards.cs`, `CardsViewModel`, `BankStatements` (merchant and type columns) | Webignite has one card; the receipt clock and budgets would still help. |
| ClickUp both ways, and voice notes split into tasks | `Core/Projects/ClickUp.cs`, `VoiceNotes.cs`, `ClickUpSync`, `VoiceNotePart`, `Clerkwell.Tools/VoiceNoteReader.cs` | Webignite uses its own Planner with a partner; the voice note splitting would still save typing. |
| A daily summary and a weekly agenda drafted from what is in the app | `Core/Overview/Briefs.cs`, `BriefDrafts` | Webignite could draft a week's update for its partner the same way. |
| A travel planner with gaps and a travel document | `Core/Travel/Trips.cs`, `TripsViewModel`, `Clerkwell.Tools/TravelPdfMaker.cs` | Clerkwell only; Webignite doesn't plan travel. |
| Family dates with reminders | `Core/Family/FamilyDates.cs`, `FamilyViewModel` | Clerkwell only. |
| Prepared actions from Claude and ChatGPT confirmed or declined in the app, and routines by name | `Core/Assistants/Proposals.cs`, `AssistantProposals`, `Connector/PaTools.cs`, `Instructions.cs` | Webignite's assistants write straight to drafts; a Confirm step for tasks and calendar moves would suit it too. |
