# Information Architecture

How Financial Horizon is laid out: what sections exist, what each one is for, and what lives inside
it. Deliberately high level — this settles the shape of the application, not the design of individual
pages.

Out of scope, each needing its own document: how snapshots are recorded and how the user is alerted
about them, the report catalogue itself, projections and scenario modelling, and importing historical
data.

---

## Two shells

The application has two distinct chromes and they share nothing.

The **public shell** is the landing page as it stands: marketing voice, aimed at someone who has not
signed up. Sign-in and registration leave for CAP.

### The landing page

The landing page is also the about page. There is no separate one. It says what Financial Horizon is and what it is
not, and shows each area of the application through static mock-ups: the Dashboard's direction tiles, Record
Snapshot, a verdict, a projection, a recurring payment's rates and History's month strip. Each mock-up is drawn from
the application's own components with made-up figures, rather than screenshots or live charts, so the page loads no
charting library and matches the application as its styles change. They are decorative and hidden from assistive
technology, since the copy beside each says what it shows.

It stays in the public shell when someone is signed in. A visitor is offered **Create your account** and **Sign in**;
someone signed in is offered **Go to my dashboard** instead. Price is not discussed beyond "Sign up, it's free." in
the closing call to action.

The voice is plain and professional: short statements about what the application does, not a conversation with the
reader.

The **app shell** is everything behind authentication. A top bar carrying the sections, a contextual
left rail, and the account avatar. A signed-in user never sees the marketing furniture, and a visitor
never sees the app's.

### The footer

The one thing both shells carry: a slim footer on every page, signed in or not. On the left, "Powered by
JC Foundry", linking to the publisher's site, with the JC Packages version beneath it. On the right, the
**Privacy Policy** and **Terms of Service**.

It is the only route to the policies. They are not entries in any rail, and nothing at sign-up points at
them, since registration happens at CAP.

### Policies

`/privacy` and `/terms` are public pages in the public shell. Each is a Markdown document put in place at
deploy time under the static file root, not something the application stores or edits. The page shows
when the file last changed, and answers not found where the document is missing.

The file read is the one named `-current`, so a previous or upcoming version can sit beside it without
being served. Publishing a new version means renaming which file is current. Edits to the current file
show within the static file cache's ten minutes; a newly added file is only found when the application
starts.

---

## The app shell

### Top bar

Five sections, left to right: **Dashboard**, **Reports**, **Financial Verdicts**, **History**,
**Settings**. After them sits **Record Snapshot** as a hero button, then the account avatar.

Financial Verdicts sits beside Reports because the two are the pair: Reports shows the figures, and
Verdicts answers questions about them. It is a section rather than a page of Reports so that reaching
it is never a drill-down, and because, like the Dashboard, it has nothing to configure.

Record Snapshot is styled as a button rather than another tab because it is the only verb among
nouns. The other four are places; this is the one job the application asks of you, and it should look
like a job. It is always present, so there is always a way in regardless of whether anything is
currently due.

There are no dropdowns in the top bar. Sections grow by gaining rail entries, never by growing menus,
so the bar stays the same width and the same shape however large the application gets.

### The left rail

Reports, History and Settings each own a rail listing the pages within that section. The rail is
contextual: it belongs to the section you are standing in, rather than being permanent furniture.

Neither the Dashboard nor Financial Verdicts has one. Both are a single page with nothing to
configure, and the full width serves them better.

The Dashboard has no rail. It needs no drill-down — that is what Reports is for — and the resulting
reflow is deliberate rather than an inconsistency to be smoothed away. Losing the rail is the shell
saying you have left the workshop and are looking at the thing itself, and it hands the dashboard the
full width for its charts.

### Mobile

The top bar collapses to a burger, which opens a floating panel over a backdrop, following the
pattern the Admin Portal already uses. Inside the panel the sections appear as a list at the
top, and the current section's rail sits beneath them. One panel carries both levels of navigation,
so there is never a second menu to find.

---

## Record Snapshot

Recording a month is the ritual the entire product depends on: without snapshots there is no history,
and without history nothing else in the application has anything to say.

It is reachable two ways, and the two have different jobs.

The **top bar button** is the permanent door. It is always there whether or not anything is due, so
recording early is always possible. It always means the current month, and a month that was missed
cannot be reached from it.

The **call-to-action card** is the interruption. It appears at the top of every application page while
the open window's month is still to record, and is absent entirely once it is not. The absence is the
signal: a card that is always present becomes furniture and stops being read within a fortnight, whereas
one that appears only when there is something to do reads as an alarm every time. Seeing it means act;
not seeing it means you are square.

- **Where.** Every page in the app shell, placed by the layouts above the page's own content. Never on
  the landing page or the policies, and never on Record Snapshot's own pages, which are where it leads.
- **Pinned.** From desktop widths it stays beneath the top bar as the page scrolls, and anything a page
  pins itself, such as the Dashboard editor's header or History's month strip, sits below it. On a phone
  it would hold a third of the screen, so there it scrolls away with the page.
- **What it says.** With nothing recorded for the month, "Time to record your August snapshot" and a
  **Record snapshot** button. With some accounts recorded, "Continue recording your August snapshot", how
  many of the accounts are recorded, and **Continue**. Either way, the last day the month can be recorded
  before the window moves on.
- **Where it leads.** The Record Snapshot overview, as the top bar button does.
- **Not dismissible.** It is an instruction to record the month, not a suggestion, so it stays until the
  month is recorded.
- **Nothing to record, no card.** Someone with no accounts, or none open for the month, is not prompted.

**A snapshot is due** on and after the day configured in preferences, when no snapshot exists for the
month that day refers to. The configured day is clamped to the length of the month, so a preference
of the 31st fires on the 30th in a thirty-day month and on the 28th or 29th in February. Whether the
day refers to the current month or the one before it is a preference in its own right, since a user
paid at the end of a month may naturally record either just before it closes or in the first days of
the next.

**The month a snapshot belongs to is fixed by where the snapshot day falls**, not by when the figures
are typed in. Recording an August snapshot on 2 September still records August.

### The window, and what happens when it closes

A snapshot day opens a window that runs until the same day of the following month, when it closes and
the next window opens in its place. Worked through with a snapshot day of the 20th and no month
offset:

- **20 August.** August becomes due. Reminders and notifications go out and the card appears. August
  can be recorded from the card or the top bar button at any point up to 20 September.
- **20 September, with August still unrecorded.** The window moves on. September is now the month
  being asked for, a fresh round of reminders and notifications goes out, and the card means
  September. August stops being chased and is no longer offered from either entry point.
- **20 October.** The same again for October.

So the application asks for each month once, for exactly one month at a time, and then moves on. It
never accumulates a queue of prompts, and a run of missed months never produces a run of stacked
cards competing for attention.

**Both entry points always mean the current month, and always will.** That is the rule that keeps the
prompt simple enough to stay readable: seeing the card tells you one thing, and acting on it is one
job of known size.

Nothing is lost by missing a window. **History is where a missed month is recovered.** That is the
reason the two surfaces are separate: the card and the button exist to keep the habit and are
deliberately only ever about now, while History exists to make the record complete and is the only
place the past can be filled in.

---

## Dashboard

The home page, and the answer to the question the landing page poses: are you doing okay?

It is an overview and it stays one. Everything on it is the current picture, identical in structure
for every user on every visit — a statement rather than a conversation. Anything that involves
choosing a range, filtering accounts or modelling a change belongs in Reports.

It carries no rail, no drill-down, and nothing configurable.

Its first settled block is **the verdict**: whether savings, debit and credit are each rising, flat or
falling, judged exactly as every answer on Financial Verdicts judges them. It appears nowhere in Reports,
and is repeated at the top of Financial Verdicts, where the same three trajectories are what every answer
below states. See [Report Types](report-types.md).

---

## Financial Verdicts

Plain answers to plain questions: whether wealth is accumulating, whether savings are really growing,
whether credit reliance is rising. Each answer carries the reasoning that produced it, closed until
asked for.

Where Reports shows the figures and lets someone filter them, this states what the figures amount to.
That is why it is not a page of Reports: it interprets rather than drills down, it takes no filters,
and arriving at it should never require passing through a catalogue first.

It opens with the Dashboard's three direction tiles, then the questions. Read-only, like Reports.
The catalogue of questions, and how each is answered, is in
[Question Catalogue](question-catalogue.md).

---

## Reports

The drill-down: specifics, analysis and, in time, projections. Everything here is read-only.

The **index is a catalogue**, not a second dashboard. It lists the available reports as entries into
particular questions, and exists to help someone find the right one rather than to summarise anything
itself.

The **rail lists pages of reports**, each grouping related ones: Overview, Accounts, Movement, Recurring
Payments, and Projections, which stays disabled until projections are designed. Which report sits on which
page is set out in [Report Types](report-types.md).

Projections and scenario modelling fold into this section when they arrive rather than becoming a
section of their own.

Reports read the record. They never write it.

---

## History

The ledger: what you have recorded, month by month, and where a figure is corrected.

**History holds snapshots only.** It is not a second reports section — no analysis, no charts. Where
Reports interprets the record, History *is* the record, presented plainly enough that a wrong figure
can be found and fixed.

It is also the one surface where a month you never recorded is a visible thing rather than an
absence. A list of months shows a gap in a way no chart can, which makes History the natural place
for missing months to surface.

**Recording a missed month happens here, and only here.** Once a snapshot day's window has closed the
prompt has moved on to the next month, so History is the sole route back to an unrecorded one. It
shows which months have no snapshot and offers to record each of them. See
[The window, and what happens when it closes](#the-window-and-what-happens-when-it-closes).

---

## Settings

Application settings, in the literal sense: the pages you visit when something changes, not day to
day. These pages are allowed to be plain. They are a workshop, not a shop window, and a clear table
and a clear form serve them better than anything more elaborate.

The rail carries:

- **Accounts** — the financial accounts being tracked. A list and a form; deliberately ordinary.
- **Recurring Payments** — a layered table. The row is the subscription; expanding it reveals that
  payment's rate timeline, where price changes are recorded and past rates corrected. The layering
  exists because a recurring payment is not a flat record: it carries a history of what it cost and
  when that changed, and a plain table throws that away.
- **Preferences** — how the application behaves for this user, backed by the per-user application
  settings record: which day of the month prompts for a snapshot, whether that day means the current
  month or the previous one, whether snapshots are taken after payday, and whether email
  notifications are sent.

Then a divider, and **Account Settings**, which leaves for CAP.

That last entry exists because "Settings" collects an expectation it cannot meet on its own: people
look there for their password, their email address and two-factor, none of which this application
owns. The avatar dropdown offers the same destination. Two doors to one room is fine, but they must
carry the same label, so whatever the avatar calls it the rail calls it too.

---

## What a snapshot means

Recorded here because it shapes the wording on several surfaces, not because this document settles
it.

A snapshot answers "where am I *this month*". It does not care when the figures were issued, whether
a card bill has been paid yet, or where the user sits in their pay cycle. The application is not a
transaction tracker and does not attempt to reason about any of that.

What makes the series comparable is the user holding to a consistent convention — always recording
before payday, or always after — and that convention is theirs to choose. It is captured in
preferences so the application can state it back at the point of recording, which guards against the
commonest way the data degrades: not a deliberate change of habit, but forgetting eighteen months
later which convention was picked.

---

## Deferred

- How snapshots are recorded, and how and when the user is alerted. Its own document.
- The report catalogue: which reports exist, how they are grouped, and how they are named.
- What the Dashboard actually shows, block by block.
- Currency. Still implicit throughout, and preferences is the natural home for it.
- The scheduling mechanism behind snapshot notifications. The application has no scheduler, and the
  suite's Hangfire storage package targets SQL Server while this application runs on MySQL, so the
  lightweight hosted-service runner is the likely route.
- Importing historical data.
