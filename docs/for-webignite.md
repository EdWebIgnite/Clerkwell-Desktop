# For Webignite

Things done in Clerkwell that may be worth carrying back to Webignite. Each line says what it is and where to find it (PR or files), so it can be copied across by hand. Webignite is never changed from this repo.

| What | Where | Notes |
| --- | --- | --- |
| `PageCapture.Address` and `PageCapture.StatusWords` no longer lean on `SiteCrawl` | `Core/Web/PageCapture.cs`, step 1 PR | Only matters if Webignite ever drops the crawler. |
| Planner review findings that apply to Webignite as much | [planner-review.md](planner-review.md) | Tasks given to nobody never reach My tasks, Home or the Calendar; "This week" on a Sunday shows the week ending; Week has no hours, so overlapping meetings look fine; My tasks' empty text still mentions Week. |
