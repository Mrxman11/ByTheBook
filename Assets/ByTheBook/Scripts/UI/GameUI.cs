using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ByTheBook
{
    // Each screen is a group of real objects in the Game scene. These classes just hold references to them,
    // so you can move, resize, restyle or replace anything in the editor. The code only fills in text and
    // pictures and switches screens on and off. If you replace an object, drag the new one into its slot
    // on the "By the Book Canvas" object in the Inspector.

    [Serializable]
    public class TitleScreen
    {
        public GameObject root;
        public Button startButton;
        public Button quitButton;
    }

    [Serializable]
    public class DayIntroScreen
    {
        public GameObject root;
        public TextMeshProUGUI dayText;
        public TextMeshProUGUI dateText;
        public TextMeshProUGUI decreeTitleText;
        public TextMeshProUGUI decreeBodyText;
        public TextMeshProUGUI rulesText;
        public Button beginButton;
    }

    [Serializable]
    public class DeskScreen
    {
        public GameObject root;

        [Header("Top bar")]
        public TextMeshProUGUI dayDateText;
        public TextMeshProUGUI counterText;
        public TextMeshProUGUI citationsText;

        [Header("Traveler")]
        public Image portrait;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI raceHomelandText;
        public TextMeshProUGUI purposeText;
        public TextMeshProUGUI dialogueText;
        public TextMeshProUGUI handsText;

        [Header("Document tabs")]
        public Button sealTab;
        public Button writTab;
        public Button oathTab;

        [Header("Traveler's Seal")]
        public GameObject sealPanel;
        public TextMeshProUGUI sealHeaderText;
        public Image sealPortrait;
        public TextMeshProUGUI sealNameText;
        public TextMeshProUGUI sealRaceText;
        public TextMeshProUGUI sealHomelandText;
        public TextMeshProUGUI sealNumberText;
        public TextMeshProUGUI sealFadesText;
        public TextMeshProUGUI sealRuneLineText;

        [Header("Writ of Passage")]
        public GameObject writPanel;
        public TextMeshProUGUI writNameText;
        public TextMeshProUGUI writTypeText;
        public TextMeshProUGUI writIssuerText;

        [Header("Oath of Sponsorship")]
        public GameObject oathPanel;
        public TextMeshProUGUI oathBodyText;
        public TextMeshProUGUI oathSignerText;

        [Header("Warden's Codex")]
        public TextMeshProUGUI codexDateText;
        public TextMeshProUGUI codexRulesText;

        [Header("Decision")]
        public Button approveButton;
        public Button denyButton;
    }

    [Serializable]
    public class OutcomeScreen
    {
        public GameObject root;
        public TextMeshProUGUI stampText;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI outcomeText;
        public TextMeshProUGUI verdictText;
        public GameObject parallelPanel;
        public TextMeshProUGUI parallelText;
        public Button nextButton;
        public TextMeshProUGUI nextLabel;
    }

    [Serializable]
    public class EndOfDayScreen
    {
        public GameObject root;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI citationsText;
        [Tooltip("A hidden text inside the scroll list. It is copied once per traveler.")]
        public TextMeshProUGUI rowTemplate;
        public Button nextButton;
        public TextMeshProUGUI nextLabel;
    }

    [Serializable]
    public class FiredScreen
    {
        public GameObject root;
        public TextMeshProUGUI bodyText;
        public Button nextButton;
    }

    [Serializable]
    public class EndScreen
    {
        public GameObject root;
        public TextMeshProUGUI titleText;
        public TextMeshProUGUI summaryText;
        [Tooltip("A hidden text inside the scroll list. It is copied once per traveler.")]
        public TextMeshProUGUI rowTemplate;
        public Button playAgainButton;
        public Button quitButton;
    }

    /// <summary>
    /// Shows the game's screens. GameManager decides what to show; this class fills in the objects
    /// already in the scene and reports button clicks back.
    /// </summary>
    public partial class GameUI : MonoBehaviour
    {
        public TitleScreen title = new TitleScreen();
        public DayIntroScreen dayIntro = new DayIntroScreen();
        public DeskScreen desk = new DeskScreen();
        public OutcomeScreen outcome = new OutcomeScreen();
        public EndOfDayScreen endOfDay = new EndOfDayScreen();
        public FiredScreen fired = new FiredScreen();
        public EndScreen end = new EndScreen();

        [Header("Colors used by the code")]
        public Color tabActiveColor = Palette.TabActive;
        public Color tabIdleColor = Palette.TabIdle;
        public Color approveColor = Palette.Approve;
        public Color denyColor = Palette.Deny;
        public Color warningColor = Palette.Deny;
        public Color calmTextColor = Palette.LightText;
        public Color fadedInkColor = Palette.FadedInk;

        [Header("End screen: real-world facts")]
        [TextArea(2, 5)]
        public string[] endFacts =
        {
            "When a US executive order suddenly barred travelers from seven Muslim-majority countries in January 2017, " +
            "the Department of Homeland Security said about 375 travelers were affected within a day, 109 of them " +
            "already in transit. (Reuters and ABC News, 29 January 2017)",
            "Document checks exist for real reasons: INTERPOL's database of stolen, lost and revoked travel documents " +
            "holds around 138 million records that border officers can check in seconds. (INTERPOL)"
        };

        [Header("End screen: credits")]
        [Tooltip("One line per credit. Music under a CC BY license must be credited, for example: " +
                 "\"Track Name\" Kevin MacLeod (incompetech.com), licensed under CC BY 4.0.")]
        [TextArea(1, 3)]
        public string[] credits = new string[0];

        enum DocumentTab { Seal, Writ, Oath }

        ApplicantData current;
        readonly List<GameObject> spawnedRows = new List<GameObject>();

        public bool IsWired => title.root != null && desk.root != null && outcome.root != null;

        GameObject[] AllRoots => new[] { title.root, dayIntro.root, desk.root, outcome.root, endOfDay.root, fired.root, end.root };

        void ShowOnly(params GameObject[] visible)
        {
            foreach (GameObject root in AllRoots)
            {
                if (root != null)
                    root.SetActive(visible.Contains(root));
            }
        }

        static void Bind(Button button, Action action)
        {
            if (button == null) return;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => action());
        }

        static void Set(TextMeshProUGUI text, string value)
        {
            if (text != null) text.text = value;
        }

        static string Hex(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

        // ---------- Title ----------

        public void ShowTitle(Action onStart, Action onQuit)
        {
            if (FadeFirst(() => ShowTitle(onStart, onQuit))) return;
            ShowOnly(title.root);
            ShowBackdrop(title.root, ref titleBackdrop, 0.72f); // see GameUIBackdrop.cs
            Bind(title.startButton, onStart);
            Bind(title.quitButton, onQuit);
        }

        // ---------- Day intro ----------

        public void ShowDayIntro(DayInfo info, List<Rule> activeRules, Action onBegin)
        {
            if (FadeFirst(() => ShowDayIntro(info, activeRules, onBegin))) return;
            ShowOnly(dayIntro.root);
            ShowBackdrop(dayIntro.root, ref dayIntroBackdrop, 0.90f);
            Set(dayIntro.dayText, "DAY " + info.Day);
            Set(dayIntro.dateText, Lore.FormatDate(info.Date));
            Set(dayIntro.decreeTitleText, info.MemoTitle);
            Set(dayIntro.decreeBodyText, info.Memo);
            Set(dayIntro.rulesText, "<b>THE CODEX TODAY</b>\n" + RulesList(activeRules, info.Day, "\n"));
            Bind(dayIntro.beginButton, onBegin);

            OnDayIntroShown(); // line-by-line decree: see GameUIDecree.cs
        }

        string RulesList(List<Rule> rules, int day, string spacing)
        {
            var text = new StringBuilder();
            int number = 1;
            foreach (Rule rule in rules)
            {
                string newTag = rule.SinceDay == day && day > 1 ? $"<color={Hex(denyColor)}><b>NEW</b></color>  " : "";
                text.Append($"<b>{number++}.</b> {newTag}{rule.Text}{spacing}");
            }
            return text.ToString();
        }

        // ---------- Desk (main gameplay) ----------

        public void ShowDesk(ApplicantData applicant, int day, int index, int count, int citations, int maxCitations,
            Action<Decision> onDecide)
        {
            // Fade only when coming from another screen; traveler to traveler uses the walk-in animation.
            if (desk.root != null && !desk.root.activeSelf &&
                FadeFirst(() => ShowDesk(applicant, day, index, count, citations, maxCitations, onDecide))) return;
            ShowOnly(desk.root);
            current = applicant;
            DayInfo info = RuleChecker.GetDay(day);

            Set(desk.dayDateText, $"DAY {day}   |   {Lore.FormatDateShort(info.Date)}");
            Set(desk.counterText, $"Traveler {index + 1} of {count}");
            Set(desk.citationsText, $"Citations: {citations} / {maxCitations}");
            if (desk.citationsText != null)
                desk.citationsText.color = citations > 0 ? warningColor : calmTextColor;

            if (desk.portrait != null) desk.portrait.sprite = PortraitPainter.PortraitFor(applicant);
            Set(desk.nameText, applicant.displayName);
            Set(desk.raceHomelandText, $"{Lore.RaceName(applicant.race)} from {applicant.homeland}");
            Set(desk.purposeText, $"Purpose: <b>{Lore.PurposeName(applicant.statedPurpose)}</b>");
            Set(desk.dialogueText, $"\"{applicant.dialogue}\"");
            Set(desk.handsText, "Hands you: " + string.Join(", ", DocumentNames(applicant)));

            FillSeal(applicant);
            FillWrit(applicant);
            FillOath(applicant);

            if (desk.writTab != null) desk.writTab.gameObject.SetActive(applicant.HasWrit);
            if (desk.oathTab != null) desk.oathTab.gameObject.SetActive(applicant.hasOath);
            Bind(desk.sealTab, () => { ShowDocument(DocumentTab.Seal); Sfx.PlayPaper(); });
            Bind(desk.writTab, () => { ShowDocument(DocumentTab.Writ); Sfx.PlayPaper(); });
            Bind(desk.oathTab, () => { ShowDocument(DocumentTab.Oath); Sfx.PlayPaper(); });
            ShowDocument(DocumentTab.Seal);

            Set(desk.codexDateText, "Today: <b>" + Lore.FormatDateShort(info.Date) + "</b>");
            Set(desk.codexRulesText, RulesList(RuleChecker.ActiveRules(day), day, "\n\n"));

            Bind(desk.approveButton, () => onDecide(Decision.Approve));
            Bind(desk.denyButton, () => onDecide(Decision.Deny));

            OnDeskShown(); // animations: see GameUIAnimations.cs
        }

        static List<string> DocumentNames(ApplicantData a)
        {
            var names = new List<string> { "Traveler's Seal" };
            if (a.HasWrit) names.Add("Writ of Passage");
            if (a.hasOath) names.Add("Oath of Sponsorship");
            return names;
        }

        void ShowDocument(DocumentTab tab)
        {
            if (desk.sealPanel != null) desk.sealPanel.SetActive(tab == DocumentTab.Seal);
            if (desk.writPanel != null) desk.writPanel.SetActive(tab == DocumentTab.Writ);
            if (desk.oathPanel != null) desk.oathPanel.SetActive(tab == DocumentTab.Oath);

            Tint(desk.sealTab, tab == DocumentTab.Seal);
            Tint(desk.writTab, tab == DocumentTab.Writ);
            Tint(desk.oathTab, tab == DocumentTab.Oath);

            AnimateDocument(tab == DocumentTab.Seal ? desk.sealPanel : tab == DocumentTab.Writ ? desk.writPanel : desk.oathPanel);
        }

        void Tint(Button tab, bool active)
        {
            if (tab != null && tab.targetGraphic != null)
                tab.targetGraphic.color = active ? tabActiveColor : tabIdleColor;
        }

        void FillSeal(ApplicantData a)
        {
            Set(desk.sealHeaderText, $"{a.homeland.ToUpperInvariant()}   -   TRAVELER'S SEAL");
            if (desk.sealPortrait != null) desk.sealPortrait.sprite = PortraitPainter.SealPortraitFor(a);
            Set(desk.sealNameText, a.sealName);
            Set(desk.sealRaceText, Lore.RaceName(a.race));
            Set(desk.sealHomelandText, a.homeland);
            Set(desk.sealNumberText, SealNumber(a));
            Set(desk.sealFadesText, Lore.FormatDateShort(a.SealFadesDate));
            Set(desk.sealRuneLineText, RuneLine(a));
        }

        void FillWrit(ApplicantData a)
        {
            Set(desk.writNameText, a.writName);
            Set(desk.writTypeText, Lore.WritName(a.writType).ToUpperInvariant());
            Set(desk.writIssuerText, $"{Lore.Authority}, {Lore.City}");
        }

        void FillOath(ApplicantData a)
        {
            string writ = a.HasWrit ? $"a {Lore.WritName(a.writType)} writ" : "their journey";
            Set(desk.oathBodyText,
                $"To the {Lore.Authority} of {Lore.City},\n\n" +
                $"I swear that I sponsor <b>{a.oathName}</b> for entry to {Lore.Kingdom} on {writ}, " +
                "and I answer for them while they remain within the walls.");
            Set(desk.oathSignerText, "Sworn by: <b>" + a.oathSwornBy + "</b>");
        }

        static string SealNumber(ApplicantData a)
        {
            int number = Mathf.Abs(a.portraitSeed * 7919 + (a.sealName ?? "").Length * 104729) % 900000 + 100000;
            string prefix = string.IsNullOrEmpty(a.homeland) ? "X" : a.homeland.Substring(0, 1).ToUpperInvariant();
            return prefix + "-" + number;
        }

        static string RuneLine(ApplicantData a)
        {
            string[] parts = (a.sealName ?? "").ToUpperInvariant().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string given = parts.Length > 0 ? parts[0] : "";
            string family = parts.Length > 1 ? string.Join("<", parts.Skip(1)) : "";
            string land = (a.homeland ?? "XXX").Replace(" ", "").ToUpperInvariant().PadRight(3, 'X').Substring(0, 3);
            return $"S<{land}{family}<<{given}".PadRight(40, '<');
        }

        // ---------- Outcome popup ----------

        public void ShowOutcome(DecisionRecord record, int maxCitations, string nextLabel, Action onNext)
        {
            if (animate)
            {
                StartCoroutine(StampThenShowOutcome(record, maxCitations, nextLabel, onNext));
            }
            else
            {
                ShowOutcomeNow(record, maxCitations, nextLabel, onNext);
                Sfx.PlayStamp(record.Choice);
                if (record.GotCitation) Sfx.PlayCitation();
            }
        }

        void ShowOutcomeNow(DecisionRecord record, int maxCitations, string nextLabel, Action onNext)
        {
            ShowOnly(desk.root, outcome.root);
            outcome.root.transform.SetAsLastSibling();

            bool approved = record.Choice == Decision.Approve;
            Set(outcome.stampText, approved ? "APPROVED" : "DENIED");
            if (outcome.stampText != null)
            {
                outcome.stampText.color = approved ? approveColor : denyColor;
                AddStampBorder(outcome.stampText, outcome.stampText.color);
            }
            Set(outcome.nameText, record.Applicant.displayName);
            Set(outcome.outcomeText, record.Outcome);

            string verdict;
            if (record.GotCitation)
            {
                string reason = record.Correct == Decision.Deny
                    ? "Rule broken: " + string.Join(" ", record.Problems)
                    : "Every paper met the Codex. Turning them away was against procedure.";
                string header = record.CitationNumber >= maxCitations
                    ? $"CITATION {record.CitationNumber} OF {maxCitations}: you are relieved of duty."
                    : $"CITATION {record.CitationNumber} OF {maxCitations}: official warning.";
                verdict = $"<color={Hex(warningColor)}><b>{header}</b>\n{reason}</color>";
            }
            else
            {
                verdict = "<b>Your decision followed the Codex.</b>";
                if (record.Correct == Decision.Deny)
                    verdict += "\n" + string.Join(" ", record.Problems);
            }
            Set(outcome.verdictText, verdict);

            string parallel = record.Applicant.realWorldParallel;
            bool hasParallel = !string.IsNullOrWhiteSpace(parallel);
            if (outcome.parallelPanel != null) outcome.parallelPanel.SetActive(hasParallel);
            Set(outcome.parallelText, hasParallel ? "<b>IN OUR WORLD</b>\n" + parallel : "");

            Set(outcome.nextLabel, nextLabel);
            if (outcome.nextButton != null) outcome.nextButton.interactable = true;
            Decision choice = record.Choice;
            Bind(outcome.nextButton, () => OnOutcomeNext(choice, onNext));
        }

        // ---------- End of day ----------

        public void ShowEndOfDay(int day, List<DecisionRecord> records, int citations, int maxCitations, Action onNext)
        {
            if (FadeFirst(() => ShowEndOfDay(day, records, citations, maxCitations, onNext))) return;
            ShowOnly(endOfDay.root);
            Set(endOfDay.titleText, $"END OF DAY {day}");
            Set(endOfDay.citationsText, $"Citations so far: {citations} / {maxCitations}");
            if (endOfDay.citationsText != null)
                endOfDay.citationsText.color = citations > 0 ? warningColor : calmTextColor;

            FillList(endOfDay.rowTemplate, records.Select(r => RecordLine(r, false, false)));

            Set(endOfDay.nextLabel, day >= RuleChecker.DayCount ? "See what became of them" : "Rest for the night");
            Bind(endOfDay.nextButton, onNext);
        }

        string RecordLine(DecisionRecord r, bool showDay, bool showParallel)
        {
            string stamp = r.Choice == Decision.Approve
                ? $"<color={Hex(approveColor)}><b>APPROVED</b></color>"
                : $"<color={Hex(denyColor)}><b>DENIED</b></color>";
            string day = showDay ? $"Day {r.Day}  -  " : "";
            string citation = r.GotCitation ? $"   <color={Hex(warningColor)}>(citation)</color>" : "";
            string line = $"<b>{day}{r.Applicant.displayName}</b>   {stamp}{citation}\n<i>{r.Outcome}</i>";
            if (showParallel && !string.IsNullOrWhiteSpace(r.Applicant.realWorldParallel))
                line += $"\n<size=80%><color={Hex(fadedInkColor)}>In our world: {r.Applicant.realWorldParallel}</color></size>";
            return line;
        }

        void FillList(TextMeshProUGUI template, IEnumerable<string> lines)
        {
            foreach (GameObject row in spawnedRows)
                if (row != null) Destroy(row);
            spawnedRows.Clear();

            if (template == null) return;
            template.gameObject.SetActive(false);
            Transform content = template.transform.parent;

            foreach (string line in lines)
            {
                TextMeshProUGUI row = Instantiate(template, content);
                row.text = line;
                row.gameObject.SetActive(true);
                spawnedRows.Add(row.gameObject);
            }

            ScrollRect scroll = content.GetComponentInParent<ScrollRect>();
            if (scroll != null)
            {
                Canvas.ForceUpdateCanvases();
                scroll.verticalNormalizedPosition = 1f;
            }
        }

        // ---------- Fired ----------

        public void ShowFired(int day, Action onNext)
        {
            if (FadeFirst(() => ShowFired(day, onNext))) return;
            ShowOnly(fired.root);
            Set(fired.bodyText,
                $"Three citations by day {day}. The Council thanks you for your service.\n\n" +
                "Tomorrow another warden stands at your gate, with the same Codex.");
            Bind(fired.nextButton, onNext);
        }

        // ---------- End screen ----------

        public void ShowEnd(List<DecisionRecord> log, bool wasFired, Action onPlayAgain, Action onQuit)
        {
            if (FadeFirst(() => ShowEnd(log, wasFired, onPlayAgain, onQuit))) return;
            ShowOnly(end.root);
            Set(end.titleText, wasFired ? "THE TRAVELERS YOU MET" : "THREE DAYS AT THE GATE");

            int citations = log.Count(r => r.GotCitation);
            int approved = log.Count(r => r.Choice == Decision.Approve);
            Set(end.summaryText, $"You saw {log.Count} travelers, approved {approved} and denied {log.Count - approved}. " +
                                 $"You bent the Codex {citations} time{(citations == 1 ? "" : "s")}.");

            IEnumerable<string> lines = log.Select(r => RecordLine(r, true, true))
                .Append("\n<b>BEYOND THE GATE</b>")
                .Concat(endFacts.Where(f => !string.IsNullOrWhiteSpace(f)));
            string[] creditLines = (credits ?? new string[0]).Where(c => !string.IsNullOrWhiteSpace(c)).ToArray();
            if (creditLines.Length > 0)
                lines = lines.Append("\n<b>CREDITS</b>").Concat(creditLines.Select(c => $"<size=80%>{c}</size>"));
            FillList(end.rowTemplate, lines);

            Bind(end.playAgainButton, onPlayAgain);
            Bind(end.quitButton, onQuit);
        }
    }
}
