using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace ByTheBook
{
    /// <summary>What happened with one traveler. The end screens are built from a list of these.</summary>
    public class DecisionRecord
    {
        public ApplicantData Applicant;
        public int Day;
        public Decision Choice;
        public Decision Correct;
        public List<string> Problems;
        public bool GotCitation;
        public int CitationNumber;
        public string Outcome;
    }

    /// <summary>
    /// Runs the game: current day, current traveler, citations and the decision log.
    /// Lives on the "GameManager" object in the Game scene (Assets/Scenes/Game).
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public const int MaxCitations = 3;

        [Tooltip("The UI in this scene. Filled in automatically by By the Book > Build Game Scene.")]
        public GameUI ui;

        [Tooltip("Optional. The Music Player on this object; found automatically if left empty.")]
        public MusicPlayer music;

        readonly Dictionary<int, List<ApplicantData>> applicantsByDay = new Dictionary<int, List<ApplicantData>>();
        readonly List<DecisionRecord> log = new List<DecisionRecord>();

        int day;
        int applicantIndex;
        int citations;
        bool waitingForDecision;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void HintIfMissing()
        {
            if (FindAnyObjectByType<GameManager>() == null)
                Debug.Log("[By the Book] This scene has no GameManager. To play, open Assets/Scenes/Game " +
                          "(or create it with By the Book > Build Game Scene).");
        }

        void Awake()
        {
            LoadApplicants();
        }

        void Start()
        {
            if (Resources.Load<TMP_Settings>("TMP Settings") == null)
            {
                Debug.LogError("[By the Book] TextMeshPro Essential Resources are missing. In Unity's menu bar choose " +
                               "Window > TextMeshPro > Import TMP Essential Resources, then press Play again.");
                return;
            }

            if (ui == null)
                ui = FindAnyObjectByType<GameUI>();
            if (ui == null || !ui.IsWired)
            {
                Debug.LogError("[By the Book] The game screens are missing or not connected. " +
                               "Run By the Book > Build Game Scene, then press Play in the Game scene.");
                return;
            }

            if (music == null)
                music = FindAnyObjectByType<MusicPlayer>();

            if (applicantsByDay.Count == 0)
            {
                Debug.LogError("[By the Book] No travelers found in Assets/Resources/Applicants. " +
                               "Run By the Book > Set Up Game Data.");
                return;
            }

            ShowTitle();
        }

        void LoadApplicants()
        {
            applicantsByDay.Clear();
            ApplicantData[] all = Resources.LoadAll<ApplicantData>("Applicants");

            foreach (ApplicantData applicant in all.OrderBy(a => a.day).ThenBy(a => a.order))
            {
                if (!applicantsByDay.TryGetValue(applicant.day, out List<ApplicantData> list))
                {
                    list = new List<ApplicantData>();
                    applicantsByDay[applicant.day] = list;
                }
                list.Add(applicant);

                // Catch data mistakes early: does the authored answer agree with the rules?
                Decision computed = RuleChecker.Check(applicant, applicant.day).Correct;
                if (computed != applicant.expectedDecision)
                {
                    Debug.LogWarning($"[By the Book] {applicant.name}: expected {applicant.expectedDecision}, " +
                                     $"but the rules say {computed}. Check this applicant's documents.", applicant);
                }
            }
        }

        // ---------- Flow ----------

        // ---------- The world's mood ----------

        // The title screen shows how the player's last game left Highspire (a pleasant day the first time).
        static float lastGameMood = 0.6f;

        /// <summary>
        /// How bright Highspire looks, from 0 (gloomy) to 1 (sunny), based on this game's decisions.
        /// Going strictly by the book leaves it gloomy. Each act of mercy (approving someone the rules denied,
        /// who wasn't a fraud) brightens it. Letting a fraud through, or turning away someone who met every rule, darkens it.
        /// </summary>
        float WorldMood()
        {
            int mercy = 0, harm = 0, cruelty = 0;
            foreach (DecisionRecord r in log)
            {
                if (!r.GotCitation) continue;
                if (r.Choice == Decision.Approve)
                {
                    if (r.Applicant.sealPortraitMatches) mercy++;
                    else harm++;
                }
                else cruelty++;
            }
            return Mathf.Clamp01(0.15f + 0.4f * mercy - 0.3f * harm - 0.2f * cruelty);
        }

        void ShowTitle()
        {
            PlayMusic(MusicCue.Title);
            ui.SetMood(lastGameMood);
            ui.ShowTitle(StartGame, QuitGame);
        }

        void StartGame()
        {
            log.Clear();
            citations = 0;
            day = 1;
            StartDay();
        }

        void StartDay()
        {
            // Skip any day that has no applicants, so missing data never blocks a playthrough.
            while (day <= RuleChecker.DayCount && TodaysApplicants().Count == 0)
                day++;

            if (day > RuleChecker.DayCount)
            {
                PlayMusic(MusicCue.Ending);
                lastGameMood = WorldMood();
                ui.ShowEnd(log, false, ShowTitle, QuitGame);
                return;
            }

            applicantIndex = 0;
            PlayMusic(day == 1 ? MusicCue.Day1 : day == 2 ? MusicCue.Day2 : MusicCue.Day3);
            ui.SetMood(day == 1 ? 0.45f : WorldMood()); // day 1 starts neutral; after that, your choices show
            ui.ShowDayIntro(RuleChecker.GetDay(day), RuleChecker.ActiveRules(day), ShowApplicant);
        }

        List<ApplicantData> TodaysApplicants()
        {
            return applicantsByDay.TryGetValue(day, out List<ApplicantData> list) ? list : new List<ApplicantData>();
        }

        void ShowApplicant()
        {
            waitingForDecision = true;
            List<ApplicantData> today = TodaysApplicants();
            ui.ShowDesk(today[applicantIndex], day, applicantIndex, today.Count, citations, MaxCitations, OnDecision);
        }

        void OnDecision(Decision choice)
        {
            if (!waitingForDecision)
                return;
            waitingForDecision = false;

            ApplicantData applicant = TodaysApplicants()[applicantIndex];
            CheckResult check = RuleChecker.Check(applicant, day);
            bool wrong = choice != check.Correct;
            if (wrong)
                citations++;

            var record = new DecisionRecord
            {
                Applicant = applicant,
                Day = day,
                Choice = choice,
                Correct = check.Correct,
                Problems = check.Problems,
                GotCitation = wrong,
                CitationNumber = wrong ? citations : 0,
                Outcome = applicant.OutcomeFor(choice)
            };
            log.Add(record);

            bool fired = citations >= MaxCitations;
            bool lastOfDay = applicantIndex >= TodaysApplicants().Count - 1;
            string nextLabel = fired ? "Continue" : lastOfDay ? "Close the gate" : "Next traveler";
            ui.ShowOutcome(record, MaxCitations, nextLabel, AfterOutcome);
        }

        void AfterOutcome()
        {
            if (citations >= MaxCitations)
            {
                PlayMusic(MusicCue.Dismissed);
                lastGameMood = WorldMood();
                ui.ShowFired(day, () => ui.ShowEnd(log, true, ShowTitle, QuitGame));
                return;
            }

            applicantIndex++;
            if (applicantIndex < TodaysApplicants().Count)
            {
                ShowApplicant();
                return;
            }

            int finishedDay = day;
            ui.ShowEndOfDay(finishedDay, log.Where(r => r.Day == finishedDay).ToList(), citations, MaxCitations, () =>
            {
                day++;
                StartDay();
            });
        }

        void PlayMusic(MusicCue cue)
        {
            if (music != null)
                music.Play(cue);
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
