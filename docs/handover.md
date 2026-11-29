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

## Still open

- Money is still shown as Rand on the older screens. Per-company currency (GBP for the demo companies) comes with demo data (step 2) and two companies (step 8).
- The first release on the Clerkwell repo (0.2.1) was built from Webignite's code before the rename, so it is named Webignite. Clerkwell's updater ignores it; Eddie can delete it under Releases.
- Dependabot came across with the copy and opened package PRs on Clerkwell. Leave them until step 1 is merged, then let them rebase.
- Clerkwell needs its own Xero app (Client ID typed in Settings, never in the repo).
