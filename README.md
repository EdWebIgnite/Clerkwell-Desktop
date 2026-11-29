# Clerkwell Desktop

Native Windows software for remote personal assistant work: a planner for every request, mail, meeting and trip, plus quotes, invoices, money and Xero for the businesses being supported. It runs on your PC and keeps your data there. No browser engine, no Electron, no server.

Clerkwell is built from [Webignite Desktop](https://github.com/EdWebIgnite/Webignite-Desktop), with the website-business tools taken off. It has its own data folder, update feed and connector, so both apps can sit on one PC. What is planned is in [docs/roadmap.md](docs/roadmap.md).

![New invoice](docs/screenshot-invoice.png)

## What it does

**Billing.** Quotes and invoices with totals that fill in as you type, a price list for one-click lines, copy a document or make an invoice from a quote, search and filters. Documents go to Xero as drafts, you approve them in the app, and the invoice is emailed from your own mailbox with Xero's PDF. Payments are read back from Xero so money owed is right. Monthly statements, overdue reminders and quote follow-ups are drafted for you.

**Clients.** One page per client: contact details, notes and linked files, their documents, mail, people, to-dos, projects, time, site logins (encrypted, never shown to assistants) and a new-site checklist. Contacts holds everyone, linked both ways with clients, with vCard and CSV import and export. Retainers draft their invoice on the day. Domains and hosting renewals raise a to-do and, if the client pays, the renewal invoice.

**Money.** Money received and expenses month by month, recurring expenses added on their day, an income projection (expected against came in, 12 months, with a chart) and reports for the tax year (1 March to February).

**Planner.** Projects laid out like Asana: Home, My tasks (project tasks and to-dos together), and each project with Overview, List, Board, Timeline, Calendar and Files tabs; sections, subtasks, assignees, priority, tags, custom fields, dependencies, milestones, comments, attachments, repeating tasks and templates. Also the calendar, a week planner and time tracking (a timer or typed-in hours, for a client, a project or nobody). My pages are pages you build from widgets.

**Computer.** An explorer for the whole PC with tags, search inside files, Quick Look and a copy queue; PDF tools (join, split, reorder, fill in and sign); notebooks with checklists and tables; screenshots and screen recording from any program; a picture viewer with crop, resize and convert; clipboard history and a colour picker.

**Mail.** Both mailboxes over IMAP and SMTP (MailKit), read in a native HTML viewer with scripts off and remote images blocked. Write with bold, lists, links, signature pictures and drag-and-drop attachments. Mail is checked in the background and new mail is announced. Address suggestions come from clients and past mail. Organise it with your own categories (coloured dots, kept on the server as IMAP keywords so Thunderbird and phones see them), an Important mark, quick filters, your own folders, Archive, a right-click menu, several messages at once, drag onto a folder, and keys.

**Pictures and pages.** A mark-up tool for screenshots, image resizing and WebP, logos and brand sheets, social images, QR codes, a browser and phone preview, and Page to PDF or picture.

**Assistants.** `Clerkwell.Connector` is an MCP server that Claude Desktop and ChatGPT start locally. They can work in Planner (projects, tasks, sections, fields, dependencies, comments), keep the to-do list, look after clients and their history, Contacts, notes, the calendar, time and renewals, search and read mail and draft replies, and prepare quotes and invoices. They never delete, send or approve, and never see site logins. The open app shows their changes within a few seconds.

**Everything else.** Encrypted daily backups, Ctrl+K search across everything, a morning summary, keyboard shortcuts, Undo after removing, light and dark looks with a motion setting, in-app updates from GitHub releases.

## Connecting Xero

1. At [developer.xero.com/app/manage](https://developer.xero.com/app/manage), create a new app of type **Mobile or desktop app (PKCE)**, with redirect URI `http://localhost:47310/callback`.
2. Copy its Client ID into Settings in the app and click Connect Xero.

Sign-in opens in your own browser; the app never sees your Xero password. The refresh token is kept in Windows Credential Manager.

## Building

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). The SDK version is pinned in `global.json`.

```
dotnet build Clerkwell.slnx                        # build everything, warnings are errors
dotnet test --solution Clerkwell.slnx             # run the tests
dotnet run --project src/Clerkwell.Desktop        # open the app
dotnet run --project tools/Snapshot -- shots       # save screenshots of each screen (works on Linux too)
```

CI builds and tests every pull request on Windows. Every merge to `main` publishes a release that installed copies pick up on their next start (`.github/workflows/release.yml`).

To add a page, a setting, a table, a background check, an assistant tool or a test, see [docs/adding-things.md](docs/adding-things.md).

## Layout

| Project | What it holds |
|---|---|
| `src/Clerkwell.Core` | The rules: documents, money, clients, retainers, renewals, time, mail models and formatting, small tools. No UI, no network, no packages. Everything here has tests. |
| `src/Clerkwell.Data` | The local SQLite database (`LocalStore`), encryption (`Vault`, key under DPAPI), backups, secrets, the app log, and what assistants are allowed to read and write. |
| `src/Clerkwell.Xero` | Xero sign-in (PKCE), the accounting API calls, draft creation and the check that Xero saved what was sent. |
| `src/Clerkwell.Mail` | IMAP and SMTP through MailKit, syncing into the local store, sending, and the assistant mail tools. |
| `src/Clerkwell.Services` | The services pages call and the checks that run on their own: payments, clients, quotes and invoices read from Xero. No UI; each takes its connections in its constructor so tests can hand it fakes. |
| `src/Clerkwell.Desktop` | The Avalonia app. View models under `ViewModels`, views under `Views`, custom controls under `Controls`, colours and styles under `Styles`. Each sidebar entry is a `Module`. |
| `src/Clerkwell.Connector` | The MCP server Claude Desktop and ChatGPT start. Talks over stdin and stdout; logs go to stderr. |
| `tests/Clerkwell.Tests` | xUnit tests for Core, Data, Xero, Mail and Services. Xero and mail are tested against fake HTTP handlers. |
| `tests/Clerkwell.Desktop.Tests` | xUnit tests for the app's own view models, with no window shown. |
| `tools/Snapshot` | Renders every screen to PNG without opening a window, using a throwaway database with sample data. |

Colours live in `src/Clerkwell.Desktop/Styles/Palette.axaml`, `Palette.Light.Asana.axaml` and the four `Palette.Dark.*.axaml` files, which all hold the same names. The only other colours are inside mail itself: mail is shown on white paper in every look, so its base text colour is written into the mail's own HTML.

## Where things live on the PC

| What | Where |
|---|---|
| Database, vault key, settings | `%LOCALAPPDATA%\Clerkwell` (`CLERKWELL_DATA_DIR` overrides it) |
| Log files, kept 14 days | `%LOCALAPPDATA%\Clerkwell\logs` |
| Backups | The folder chosen in Settings, by default `Clerkwell backups` in OneDrive or Documents |
| Mailbox passwords, Xero token, backup password | Windows Credential Manager |
| The installed app | `%LOCALAPPDATA%\ClerkwellDesktop` (Velopack) |

## Ground rules

- Drafts only. The app never sends, approves, emails or records payments in Xero without a person clicking.
- Assistants can prepare documents and replies, but only a person can approve them.
- Money is always `decimal`, rounded half away from zero to the cent. Currency and VAT belong to each company (GBP for the demo companies).
- Never retry a write to Xero when the outcome is unclear. Check what Xero has first.
- Business rules go in `Clerkwell.Core` with a test, never in a view model.
- Records are JSON inside encrypted blobs, read with `StoredJson`: a new field needs no migration, and a field this version doesn't know is skipped. Assistant input is read strictly with `DocumentJson`.
- Plain British English in the UI, no em dashes. Red means a problem and green means done, nothing else.
