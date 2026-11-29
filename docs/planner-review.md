# Planner review as a new person

Step 3 of the plan. This is a walk through every Planner page as someone who has never seen the app, first from an empty start and then with the demo loaded. The test for the smoothing in step 4: a new person opens the Planner and can add a task, plan their week and find what is due, without help.

The pictures come from the screenshot tool (`tools/Snapshot`, the "Planner as a new person" part), drawn at 1280 × 860 on the demo's data folder. They are in [planner-review/](planner-review/): `empty-*` from a new install, `demo-*` with the demo loaded. Run the tool again to see the pages as they are now.

## What a new person runs into first

1. **Tasks in a project don't show anywhere else.** Home, My tasks and the Calendar only show tasks given to "Me" (`ProjectRules.Mine`). A task added in a project without picking anyone, which is what a new person does, stays inside that project. With the demo loaded, My tasks says "5 to-dos of your own" and none of the 15 project tasks appear, though several are due today or tomorrow. ([demo-my-tasks](planner-review/demo-my-tasks.png), [demo-project-list](planner-review/demo-project-list.png))
2. **Two kinds of thing to do.** A "to-do" (My tasks, Diary, Home) and a "task" (inside a project) are different records, added in different boxes, with different panels. The My tasks box only makes to-dos. Nothing on screen explains the difference. ([empty-my-tasks](planner-review/empty-my-tasks.png))
3. **Four pages show days.** Calendar month, Calendar week, Diary and each project's Calendar tab all lay out days, each with its own way to add something (an event form, nothing, a to-do line, a task). ([empty-calendar-month](planner-review/empty-calendar-month.png), [empty-calendar-week](planner-review/empty-calendar-week.png), [empty-diary](planner-review/empty-diary.png))
4. **Leftovers from a two-person web studio.** "Your partner", "Shared with Partner", Share, Messages, "Just mine", "Tick Shared under Details to add your partner. They see it once you're both signed in under Settings, Account and sync" (that Settings section is gone in Clerkwell), templates for web design and bug tracking, "a website build, an SEO month", "Design, Build, Launch", "Homepage layout". ([demo-project-overview](planner-review/demo-project-overview.png), [empty-templates](planner-review/empty-templates.png))
5. **"Me".** The Planner greets "Good afternoon, Me" and every task shows "ME". There is no step that asks who you are or who you work for. ([empty-home](planner-review/empty-home.png))

## Page by page

### Home ([empty](planner-review/empty-home.png), [demo](planner-review/demo-home.png))

- Two cards, My tasks and Projects. The My tasks card repeats the My tasks page but with less on it.
- Empty, the My tasks card says "Nothing coming up" with no box or button to add one. Projects offers Create project.
- No meetings for today, though the day's meetings are what an assistant plans around.
- "My week" and "0 tasks completed" at the top: not clear what clicking them does.

### Inbox ([empty](planner-review/empty-inbox.png), [demo](planner-review/demo-inbox.png))

- Named the same as Mail's inbox, which is the first thing an assistant thinks of. It holds Planner activity only.
- Its empty text is about "your partner" giving you tasks and liking things. For one person it will stay empty for good: a dead end in the sidebar.

### My tasks ([empty](planner-review/empty-my-tasks.png), [demo](planner-review/demo-my-tasks.png))

- See points 1 and 2 above: only to-dos and tasks given to "Me".
- The empty text says due tasks "show in Week and Calendar too", but Week is now part of Calendar.
- The heading count "5 to-dos of your own" is a different count from "My tasks 0" on the Projects list for the same person.
- Shows to-dos the app raised by itself (renewals, an overdue invoice) next to the person's own, with no way to tell which came from where except the words.
- The folded side panes leave thin "Projects" and "Open task" strips at both edges, and "Projects" and "Open task" chips under the sidebar entry. A new person reads them as links.

### Projects ([empty](planner-review/empty-projects.png), [demo](planner-review/demo-projects.png))

- "My tasks" appears twice: in the sidebar and as the top row of the Projects list.
- Two ways to start a project: the name box with + here, and the + beside WORK in the sidebar. The drop-down beside + hides templates.
- "Just mine" heading over the list (as against shared): means nothing on one PC.
- Empty text: "a website build, an SEO month, anything with steps".
- Each project is also listed in the sidebar under WORK, so the list here repeats the sidebar.

### A project ([list](planner-review/demo-project-list.png), [board](planner-review/demo-project-board.png), [overview](planner-review/demo-project-overview.png), [timeline](planner-review/demo-project-timeline.png), [calendar](planner-review/demo-project-calendar.png))

- Seven tabs (Overview, List, Messages, Board, Timeline, Calendar, Files). Overview opens first in some projects and List in others, depending on what was last used.
- Assignee shows "No one" on every row, and nothing says that "No one" keeps the task off My tasks.
- "No heading" as a group title on every new project.
- Messages, Share, "Shared with Partner" and the project roles text are sync features with nobody to sync with.
- Board and List are good: Add task is obvious, due dates read as "Today", "Tomorrow", "Friday".
- There's no column or filter for who the task is for (Sam, Alex, family) or which company. Tags carry the company in the demo, as text only.

### Templates ([empty](planner-review/empty-templates.png), [demo](planner-review/demo-templates.png))

- All built for a web or software team: Web design process, Bug tracking, Product & engineering, Sales & CX. None for an assistant's routines (morning sweep, Friday reconcile, month-end receipts, weekly agenda).
- Sits under WORK in the sidebar beside the projects, as if it were one.
- "Operations & PMO", "Sales & CX": ampersands and jargon.

### Calendar, month ([empty](planner-review/empty-calendar-month.png), [demo](planner-review/demo-calendar-month.png))

- The side panel adds an event only. No way to add a task or to-do on a day.
- Events, to-dos and invoice due dates share a day but look nearly alike; project tasks don't show at all (point 1).
- A day with more than two things shows "+4 more", so today's clash can't be seen from the month.

### Calendar, week ([empty](planner-review/empty-calendar-week.png), [demo](planner-review/demo-calendar-week.png))

- "This week" on a Sunday shows the week that is ending, not the one coming. Planning next week takes a click on the arrow every time.
- No hours: meetings are stacked in a list, so the 09:30 call and the 10:00 visit that overlap look fine.
- Empty, each day just says "Free", with no way to add anything from here.
- A large empty area under the days.

### Diary ([empty](planner-review/empty-diary.png), [demo](planner-review/demo-diary.png))

- A two-page day view with hours, to-dos and notes: the clearest view of a day, but a fourth place showing days, with its own "Add a to-do for this day".
- Hours run 07 to 18 with no way to change them; working hours aren't asked for anywhere.
- "Remove" beside every meeting is the only action, in the same weight as Join.

### Time ([empty](planner-review/empty-time.png), [demo](planner-review/demo-time.png))

- Works, and reads well. "Client" and the example "Homepage layout, or Bookkeeping" fit a studio; for an assistant it would be the person or company the time was for.
- Not part of "add a task, plan the week, find what is due", so it can sit lower in the Planner.

### Everywhere

- Undo is offered after deleting (a task, a heading, a comment, a template), but not after other changes such as moving a date, ticking off or changing who a task is for. There's no single shortcut to add a task from anywhere.
- Drag works inside a project (board columns, list order), but not from a day to another day in the Calendar or Diary, nor from a mail onto a day.
- Words differ: "task", "to-do", "event", "item"; "due", "when", "date".

## What step 4 should do, from this list

1. **One kind of thing to do, shown everywhere.** (Done in step 4b: tasks given to nobody are yours, and the screens say "task" throughout.) A task with or without a project. A task nobody was given is the person's own, so it shows in My day, the Calendar and the lists. To-dos keep working, shown and added as tasks with no project, so nothing saved is lost.
2. **Fewer pages.** (My day done in step 4c.) Home and My tasks become one page, **My day**: today's meetings, what is due and overdue, and one add box. Calendar becomes one page with Month, Week and Diary views (done in step 4d: Diary is a view of the Calendar, as Eddie asked). The Planner Inbox goes from the sidebar until there is activity to show. Templates moves under Projects. Old links and saved settings keep working.
3. **One add box.** "Call the school Friday @Sam #Family" fills in the title, the day, the person and the project. The same box on My day, the Calendar, a project and from a shortcut anywhere.
4. **The same task panel and right-click menu** wherever a task is opened.
5. **Week starts from today**, with hours so overlaps show, and a way to add on a day.
6. **Drag and drop** between days, columns and projects, and a mail onto a day.
7. **Undo** after every change, not only deletes; no Save buttons.
8. **Empty pages say what goes there** in one line, with the one button to start.
9. **Plain words, the assistant's own.** No partner, sharing or messages while there's no sync; templates for an assistant's routines; examples about calls, trips and receipts.
10. **First run**: who you are, who you work for, working hours (which the Day view then uses), calendars, and the offer to load the demo.
11. **Fast**: measure opening the Planner, switching views and dragging with a few hundred tasks.

The demo will also give its tasks to "Me" until step 5 adds the people the assistant works for, so the lists aren't empty in the meantime.
