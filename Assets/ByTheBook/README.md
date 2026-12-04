# By the Book: code guide

You are a Warden at the gate of Highspire, a walled city of mages in the kingdom of Eldmoor.
Travelers show a **Traveler's Seal** (passport), a **Writ of Passage** (visa) and sometimes an
**Oath of Sponsorship** (sponsor letter). Each traveler mirrors a real immigration situation,
shown as an "In our world" note after each decision and on the end screen.

## Running it
1. Menu bar: **By the Book > Set Up Game Data**. This creates the 15 travelers in
   `Assets/Resources/Applicants`, replacing the earlier test applicants.
2. Menu bar: **By the Book > Build Game Scene**. This creates `Assets/Scenes/Game` with every screen.
3. Open `Assets/Scenes/Game` and press Play.

## Editing the screens
Every screen is a real object under **By the Book Canvas** in the Hierarchy:
Title Screen, Day Intro Screen, Desk Screen, Outcome Popup, End of Day Screen, Dismissed Screen and End Screen.
Only the Title Screen is switched on while you edit. To work on another screen, tick the checkbox
next to its name at the top of the Inspector. You don't need to switch it off again, because the game
shows the right screen when you press Play.

- Move, resize or recolor anything in the Scene view and Inspector.
- Swap in art: select a panel and drag a sprite into its Image component's *Source Image*.
- Change a font: select a text and set its *Font Asset*.
- The code only fills in the text and pictures that change (names, documents, rules, outcomes).
  Those objects are listed on **By the Book Canvas** in the *Game UI* component. If you replace one,
  drag the new object into the same slot.
- **Careful:** running *Build Game Scene* again rebuilds the scene from scratch and loses your layout edits.

## Editing the content
| What | Where |
|---|---|
| A traveler's words, documents, outcomes, real-world note | Select their asset in `Assets/Resources/Applicants` |
| Real portraits | Traveler asset: *Portrait* (and *Seal Portrait* for glamour/fraud cases) |
| End-screen real-world facts | *Game UI* component on **By the Book Canvas**: *End Facts* |
| Rules, dates and daily decrees | `Scripts/Core/RuleChecker.cs` |
| Kingdom, city, calendar, writ and race names | `Scripts/Core/Lore.cs` |

## Menu tools
- **Check Applicants Against Rules**: logs any traveler whose Expected Decision disagrees with the rules.
- **Rebuild Applicant Data**: restores the original 15 travelers (overwrites your edits).

## Sources for the real-world notes
- 2017 US travel order (375 travelers affected, 109 in transit denied entry): Reuters via Fortune and ABC News, 29 Jan 2017.
- INTERPOL Stolen and Lost Travel Documents database (about 138 million records), interpol.int.
- MH370 passengers with stolen passports: EU Council / INTERPOL briefing, 2014.
