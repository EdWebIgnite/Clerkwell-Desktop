# Showcase tour: shot list

A self-running tour of Clerkwell on the demo, with captions and no voice-over, to screen-record for a prospective employer. It follows a PA's day for Sam and Alex Mercer, their two companies and four children: the morning routine, mail, the diaries, travel, bookkeeping, family and ClickUp. It shows only the bigger features.

- **Length**: about 3 minutes 20 seconds of captions (30 steps, 22 on pages and 8 title cards), about 3 minutes 30 seconds with pages opening. The script is `TourScript` in `src/Clerkwell.Core/Showcase`; the times below come from it.
- **Reading time**: each caption stays up for its words at 150 a minute plus a second, never under 3 seconds. A title card with only a heading holds 2.5 seconds.
- **Invented data only**: the tour plays on the demo (Sam and Alex Mercer, Mercer Sales Systems Ltd, Alex Mercer Books Ltd). It refuses to start on real data and says why. It only shows: nothing is sent, paid, booked or written to Xero, Google or ClickUp. Lists it opens and views it switches are put back when it ends.

## How to record

1. Start the recorder first: OBS (1920 by 1080, 30 fps, display capture) or the Xbox Game Bar (Win+G, then Win+Alt+R).
2. Run `Clerkwell.exe --tour` (add `--clean` to hide the keys in the corner). Clerkwell opens a fresh demo, loaded today and kept only for this run, maximises the window, counts 3, 2, 1 and plays. If Clerkwell is already open, the open copy plays it instead, if it's on demo data.
3. Or, on demo data, Settings, Demo data, Play the showcase tour (no countdown). Untick Show the keys in a corner during the tour there for a clean recording.
4. While it plays: Space pauses and carries on, Right goes to the next step, Left goes back, Esc stops, H hides or shows the keys. Clicks do nothing, so a stray click can't spoil a take.
5. Set the screen to 1920 by 1080 at 100% scaling so the captions sit as in the screenshots. Trim the countdown off the start of the video.

If something a step talks about isn't on screen (a page that took too long, a card the demo hasn't got that day), the caption still shows, without the outline, and the log says which.

## Steps

### Clerkwell

| At | Screen | What happens | Caption | Held |
| --- | --- | --- | --- | --- |
| 0:00 | Title card | "Clerkwell" | A PA's desk for two businesses and a family. Everything here is invented demo data. | 7.4 s |
| 0:07 | Overview | opens the page; outlines `HeadlineCards` | Overview: diary problems, receipts to get in and decisions, across Sam, Alex and both companies. | 7.0 s |
| 0:14 | Overview | opens the page; outlines `card:Waiting for you to confirm` | Claude and ChatGPT can prepare tasks and replies, but each one waits here for you to confirm. | 7.8 s |

### Morning

| At | Screen | What happens | Caption | Held |
| --- | --- | --- | --- | --- |
| 0:22 | Title card | "Morning" | The routine has run before you start. | 4.2 s |
| 0:26 | Planner, My day | opens the gone-quiet, diary and receipts lists; outlines `type:MorningCardView` | Your morning: inbox sorted, mail gone quiet with Draft a chase, diary fixes and receipts matched. | 7.4 s |
| 0:33 | Planner, My day | opens Plan my day for today; outlines `card:Plan for today` | Plan my day fits the tasks due soon into today's free time, clear of meetings and travel. | 7.8 s |

### Mail

| At | Screen | What happens | Caption | Held |
| --- | --- | --- | --- | --- |
| 0:41 | Title card | "Mail" | Anyone wanting time or money goes through you. | 4.6 s |
| 0:46 | Mail | opens the page; outlines `CategoryList` | One click sorts the inbox into Wants time, Wants money, Needs a decision, Family and FYI. | 7.4 s |
| 0:53 | Mail | starts One at a time on Wants time; outlines `type:MailFocusView` | One mail at a time: reply, delegate, snooze or archive with one key until the group is clear. | 8.2 s |
| 1:01 | Mail | starts One at a time on Wants time; outlines `text:Make a task` | Make a task reads the deadline in the mail, such as "by Friday", and sets the due date. | 8.2 s |

### Diaries

| At | Screen | What happens | Caption | Held |
| --- | --- | --- | --- | --- |
| 1:10 | Title card | "Diaries" | Three diaries, two weeks ahead. | 3.4 s |
| 1:13 | Planner, Calendar | switches to Week; outlines `type:PlannerView` | Sam, Alex and the family in one week. Clashes are outlined, and a call with no link is flagged. | 8.6 s |
| 1:22 | Planner, Calendar | switches to Two weeks; outlines `FortnightList` | Two weeks ahead, a line a day, with the busy peaks named so nothing creeps up. | 7.4 s |
| 1:29 | Planner, Find a time | picks every diary, 30 minutes; outlines `card:Times to offer` | Find a time looks in every diary picked and drafts "Would any of these suit?" for you to send. | 8.6 s |

### Travel

| At | Screen | What happens | Caption | Held |
| --- | --- | --- | --- | --- |
| 1:38 | Title card | "Travel" | Booked end to end, in one travel document. | 4.6 s |
| 1:42 | Planner, Trips | opens the Cornwall trip; outlines `card:Still to sort` | Christmas in Cornwall, day by day. The long electric drive home has no charge stop yet, so it's flagged. | 8.6 s |
| 1:51 | Planner, Trips | opens the Cornwall trip; outlines `text:Travel document (PDF)` | Travel document makes the whole trip into one PDF to send or print. | 6.2 s |

### Bookkeeping

| At | Screen | What happens | Caption | Held |
| --- | --- | --- | --- | --- |
| 1:57 | Title card | "Bookkeeping" | Two companies, Capital on Tap cards and Xero. | 4.6 s |
| 2:01 | Accounts, Money (Cards) | opens the Cards tab; outlines `card:Receipts to get in` | Card spends for both companies. Each receipt is on a 24 hour clock, with Draft a chase ready. | 8.2 s |
| 2:10 | Accounts, Money (Cards) | opens the Cards tab; outlines `card:On the wrong company?` | A spend at a shop that's usually the other company's is flagged, with Move it and Undo. | 7.8 s |
| 2:18 | Accounts, Money (Cards) | opens the Cards tab; outlines `card:Budgets this month` | Budgets per card and category, with what is left this month. | 5.4 s |
| 2:23 | Planner, My day | opens the other-company and chase lists; outlines `type:FridayCardView` | Every Friday the week is reconciled: receipts matched, categories set, one chase per card holder. | 7.0 s |
| 2:30 | Planner, My day | opens the page; outlines `type:MonthEndCardView` | At month-end each company's receipts are packed and the accountant's mail waits for you to send. | 7.4 s |

### Family

| At | Screen | What happens | Caption | Held |
| --- | --- | --- | --- | --- |
| 2:37 | Title card | "Family" | Four children, school and clubs. | 3.4 s |
| 2:41 | Planner, My day | opens the page; outlines `text:Kit for today` | On the day it's needed, My day says what is still to pack for each child. | 7.4 s |
| 2:48 | Planner, Family | opens the page; outlines `card:Reminders` | Isla's birthday is ten days away. The reminder stays until Gift bought is clicked. | 6.6 s |

### ClickUp

| At | Screen | What happens | Caption | Held |
| --- | --- | --- | --- | --- |
| 2:55 | Title card | "Tasks and ClickUp" | Voice notes into tasks. | 3.8 s |
| 2:59 | Planner, My day | pastes Sam's voice note and splits it; outlines `card:Tasks from a voice note` | Sam's voice note becomes one task per request, each ready to send to ClickUp with a tick. | 7.8 s |
| 3:06 | Planner, Projects | opens the ClickUp project as a board; outlines `Board` | Projects as boards, lists or the priority matrix. Once connected, ClickUp tasks come in every 15 minutes. | 7.8 s |

### Done

| At | Screen | What happens | Caption | Held |
| --- | --- | --- | --- | --- |
| 3:14 | Title card | "Inbox sorted, diaries checked, receipts matched" | Nothing is sent, paid or booked without you. | 6.6 s |
