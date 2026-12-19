# Long Run Questions

**Status: proposed.** Eight questions and a nine tile grid, built on the three signals added alongside this
document: `long-term-drift`, `sharp-change` and `overdrawn`. The signals are built and registered; no question
names them yet, so none of them shows anywhere.

Seven questions back the grid. The eighth sits outside it, because only current accounts can be below zero.

This is a proposal rather than the record. Once built, the questions fold into
[Question Catalogue](question-catalogue.md) and the three tile rows into [Report Types](report-types.md) as
reports 8b, 8f and 8g, both of which stay the record. This document then goes away.

---

## The grid

Three readings of each account type, as tiles, one row each:

| | Savings | Current accounts | Cards |
|---|---|---|---|
| **Direction** *(built)* | Which way it is heading, over the last few months | | |
| **Long term trajectory** | Whether it has crept one way across five years | | |
| **How settled** | Whether it has held one level or moved between levels | | |

**Types are never mixed.** Each cell reads one type and says one thing about it. That is the governing rule of
[Reports and Analysis](reports-and-analysis.md): a total within a type is legitimate, across types is where it
stops, and the verdict is a pattern read across three trajectories rather than one combined figure. A question
asking about "your money" as a whole would have to combine three different meanings of the word into one reading,
which is the thing the rule exists to prevent.

**Each cell is both a tile and a question.** The tile states the reading; the question carries the reasoning. They
are judged from the same dimension declaration, so they can never disagree, which is the rule established when the
tiles stopped being a measurement of their own.

---

## What backs each cell today

Checked against the catalogue, and the answer is not symmetrical:

| Cell | Question backing it |
|---|---|
| Savings, direction | **2. Are my savings actually growing?** |
| Cards, direction | **3. Am I becoming more reliant on credit?** |
| Current accounts, direction | **Nothing.** There is no current accounts question in the catalogue at all |
| Every cell in rows 2 and 3 | Nothing |

So the grid needs **seven** new questions, not nine: six for the two new rows, and one for the gap in the row that
already exists. Adding three direction questions would duplicate questions 2 and 3, which already ask exactly that
of savings and of cards.

---

## What has to change

### The framework

| Change | Why |
|---|---|
| `DimensionMeasure.Settledness` | A dimension judged on whether the figure held one level |
| `VerdictAnalysis.CanVote` | Admit `SharpChange` on a Settledness dimension |
| **`Judge` reads the long run as the settled run for a long run measure** | Without it, rows 2 and 3 can only ever answer that there is not enough to say. See below |
| `DimensionFraming.Level`, `Drift`, `Settledness` | The short answer has no way to speak from these findings |
| `VerdictWording.DimensionSentence` | It branches on Steadiness alone today; each new measure needs its clause |
| `VerdictWording.WordFor` | Words for a Settledness result, so a tile reads "Stepped up" and not "Rising" |

**The long run has to be allowed to decide.** `Judge` groups findings into the recent months, the settled run
(over 3 and up to 12) and the long run (past 12), and only the settled run decides. That is right for a question
about where things are heading now. It is exactly wrong for one that **is** about the long run: `sharp-change`
carries a 60 month horizon, so on a Settledness dimension the settled run comes out empty, `IsEnough` is false,
and the answer is "not enough to say" every time however much was recorded.

So: where a dimension's measure is itself about the long run, its long run findings are its settled run. One
condition, scoped to the two measures that ask about years. `long-term-drift` does not need it, because its
horizons carry the size of the window it averages through rather than a lookback.

### The tiles

`TrendService.GetTiles()` returns three tiles. It becomes `GetRows()`, returning three rows of up to three tiles,
each row naming the measure it reads and each tile the question that backs it, so a tile can link to its card.

A row's dimension comes from the same `QuestionDimensions` factory its question uses. That is what makes tile and
card agree by construction rather than by care.

**Sparklines differ per row.** Direction draws a year of the rolling average. Drift should draw the five years it
reads, and settledness the same with its step marked, or the tile shows a shape that has nothing to do with what
it concluded.

### The dashboard

**Each row is its own panel, and the three are independent.** Any one of them can go anywhere on the dashboard,
so someone can keep direction at the top, put the trajectory row further down, and leave the third off
altogether. They stay grouped under their own heading in the picker, as they are now, so the three read as a set
without being tied together.

**The rows get ids, in `ReportIdDictionary`**, since they are reports in the catalogue's own numbering even though
no builder makes them:

| Report | Id | Row |
|---|---|---|
| 8b | `trend-direction` | Direction, which exists today |
| 8f | `trend-trajectory` | The long term trajectory |
| 8g | `trend-settled` | How settled |

`PanelCatalogue` then builds three `PanelKind.Trend` entries carrying those ids rather than the one entry with no
id it builds now, and each one's title and question come from the entry as every other panel's already does.

#### One live-data trap

`PanelCatalogue.Find` matches a stored panel on kind and target together, and the trend entry's target is `null`
today. Giving the rows real ids means **a panel already stored as trend with a null target stops resolving.**
`DashboardLayoutService.TryBuild` returns null for a target that has gone, a row left with no panels is not drawn,
and the tiles would quietly disappear from a dashboard that has them, with nothing said.

**A stored trend panel with no target is read as the direction row**, so anything already saved keeps working. One
line, and it can go once nothing stores a null target.

`DashboardLayoutService` also holds the tiles in a single field, so that one layout drawing two of them measures
once. That becomes one entry per row.

---

## Row 2: the long term trajectory

One question per type. Each has a single lead dimension, measured by Drift, voted by `long-term-drift`, with
`sharp-change` read alongside.

**The step is read alongside, never voted.** A step is not a creep, which is the premise the drift signal rests
on. Read alongside it does the more useful job: it lets a card say that what looks like a long rise was one change
on a date.

| Question | Good news |
|---|---|
| What is the long term trajectory of my savings? | Creeping up |
| What is the long term trajectory of my current accounts? | Not creeping down |
| What is the long term trajectory of what I owe? | Not creeping up |

Readings, the same four shapes per type with their own words:

| # | Drift | Step | Savings reading | Cards reading |
|---|---|---|---|---|
| 1 | Up | | **Building year on year** *(good)* | **Owing more year on year** *(bad)* |
| 2 | Down | | **Draining year on year** *(bad)* | **Clearing year on year** *(good)* |
| 3 | None | Any | **Changed rather than crept** *(neither)* | **Changed rather than crept** *(neither)* |
| 4 | None | None | **Holding across the years** *(neither)* | **Holding across the years** *(neither)* |

Reading 3 is the one the caveat earns its place for, and the most useful thing in this document: *"what you owe
did not creep anywhere. It changed in September 2023 and has held since."* That is a true sentence the
application has never been able to say.

---

## Row 3: how settled

One question per type, measured by Settledness, voted by `sharp-change`, with `steadiness` and `unusual-months`
read alongside.

| Question |
|---|
| How settled have my savings been? |
| How settled have my current accounts been? |
| How settled has what I owe been? |

| # | Step | Also | Reading | Opens with |
|---|---|---|---|---|
| 1 | Up | | **Moved to a higher level** | "Your savings moved up to a new level and stayed there." |
| 2 | Down | | **Moved to a lower level** | "Your savings moved down to a new level and stayed there." |
| 3 | None | Swinging more than a year ago | **Holding, but jumpier** | "Your savings have held their level, though the months are jumpier than they were." |
| 4 | None | | **Settled** | "Your savings have held their level across the years." |

**A level that moved is judged the way any movement is.** Reading 1 is good news for savings and current accounts
and bad for cards, and reading 2 the other way round. It was left neutral at first, on the argument that the
question asks whether the ground moved rather than whether the move was welcome. Seen on the page that was plainly
wrong: fifteen hundred pounds more in savings is good news whatever shape the move took, and draining the colour
out of it to suit the question's framing tells the reader less than the money does.

**Reading 4 is neither**, and that is the one genuine neutral here: a level that did not move is not an outcome to
welcome, it is the absence of one. Reading 3 is neither for the same reason.

**This is not question 5.** Question 5 asks whether the swing is smaller than a year ago, which is about how jumpy
the months are. This asks whether the ground moved. The distinction is real but it is the biggest risk here, and a
reader who misses it sees two cards saying much the same. **Both should be read side by side against real data
before this row is kept**, and it should be dropped rather than reworded if it cannot be told apart.

---

## The gap in row 1

**What direction are my current accounts heading?** A single lead dimension, current accounts, measured by
Direction, voted by the shared `AccountVotes`, exactly as the existing tile judges it. Caveats `steadiness` and
`unusual-months`.

The catalogue has no current accounts question at all, so this is missing whether or not the grid is built.

| # | Direction | Also | Reading |
|---|---|---|---|
| 1 | Rising | | **Building up** *(good)* |
| 2 | Flat | Swinging more | **Holding, less settled** *(neither)* |
| 3 | Flat | | **Holding steady** *(good)* |
| 4 | Falling | Recently turned up | **Running down, but turning** *(neither)* |
| 5 | Falling | | **Running down** *(bad)* |

---

## Outside the grid: am I consistently overdrawn?

Whether current accounts sit below zero as a habit rather than as a dip before payday. A single lead dimension,
required, measured by Level, voted by `overdrawn`, with `direction` and `unusual-months` read alongside.

**Not a grid row.** Savings and what is owed on a card cannot be below zero, so the other two columns could only
ever say that they never were. It reads current accounts alone, as questions 3 and 4 read cards alone. With no
current accounts tracked the question does not apply.

**Persistence, not depth.** How far below zero is not comparable, because the snapshot convention decides whether
a figure is taken before or after payday, and someone recording before payday may sit a little under every month
quite comfortably. How often is a different claim: every month below zero means the account never recovers even at
the fullest point of its own cycle.

**The direction caveat is what makes it more than a count.** Below zero throughout while rising is a different
answer from below zero throughout and falling further.

| # | Below zero | Also | Reading | Opens with |
|---|---|---|---|---|
| 1 | Every month | Rising | **Overdrawn, but climbing out** *(neither)* | "Your current accounts have been below zero every month, though they are climbing." |
| 2 | Every month | | **Consistently overdrawn** *(bad)* | "Your current accounts have been below zero every month recorded." |
| 3 | Some months | Rising | **Overdrawn at times, improving** *(neither)* | "Your current accounts dip below zero, though they are climbing." |
| 4 | Some months | | **Overdrawn at times** *(neither)* | "Your current accounts dip below zero some months." |
| 5 | Never | | **Never overdrawn** *(good)* | "Your current accounts have stayed above zero throughout." |

Readings 1 and 3 are neither good nor bad deliberately: being overdrawn is bad and climbing out is good, and one
badge cannot say both. Reading 4 is neither, since dipping below zero before payday is a recording convention
rather than a difficulty.

---

## Building them without writing the same class three times

Three questions per row differ only in subject and wording. Written as three full classes they would be three
copies of one `Read()`.

**One abstract base per row**, holding the dimension, the readings and the `Read()`, with three thin subclasses
each declaring an id, a subject and the words for its readings. `VerdictQuestion` is already a base of that shape,
so this is another layer of the same idea rather than a new pattern.

The catalogue's rule that a question declares "only its definition, dimensions, readings and `Read()`" still
holds. The base is where the shared declaration lives, not a rules engine.

---

## Order

1. **Row 2, savings only.** Fewest new pieces, and the signal behind it has been checked hardest. Read against real
   data before anything else is written.
2. **Row 2, current accounts and cards**, once savings reads correctly.
3. **Row 1's gap**, which needs no new framework at all.
4. **The overdraft question**, self-contained, and the only one that needs the Level measure.
5. **Row 3**, which forces the `Judge` change and carries the overlap risk.
6. **The three tile rows and their panels**, once the questions behind them are known to be right. The
   compatibility shim for a stored trend panel goes in with them, not after.

Questions before tiles throughout: a tile takes its reading from its question, so a wrong question is a wrong tile
as well, and the card is where the reasoning can actually be checked.

---

## Open questions

1. **Whether row 3 survives contact with question 5.** Decided by reading them side by side, not by argument.
2. **Whether the three direction tiles link to questions 2 and 3.** Savings and cards already have their question;
   current accounts gets one here. Linking each tile to its card is what makes the grid navigable.
3. **Sentiment on "moved to a higher level". Settled:** judged as any movement is, good for savings and current
   accounts, bad for cards, and reversed for a level that moved down. Only holding one level is neutral.
4. **Whether the long run should decide anywhere else.** The `Judge` change is scoped to the two long run
   measures. `PeriodComparison` at 24 and 36 months still cannot affect any answer on any card, which may be right
   and is at least now a deliberate choice rather than an unnoticed one.
5. **Nine cards plus fifteen.** The Verdicts page would carry 22 question cards and a nine tile grid. Whether the
   page needs grouping, and whether the grid belongs above the questions or on the Dashboard alone.
6. **Months of cover.** The strongest question the level signal points at needs a savings level set against the
   commitments total, which compares across types without summing them. A rule to settle first, and not here.
