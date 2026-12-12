using System;
using System.Globalization;
using UnityEngine;

namespace ByTheBook
{
    /// <summary>
    /// One traveler at the gate of Highspire. Each traveler is an asset in Assets/Resources/Applicants,
    /// so you can edit names, documents and outcome lines in the Inspector without touching code.
    /// </summary>
    [CreateAssetMenu(menuName = "By the Book/Traveler", fileName = "NewTraveler")]
    public class ApplicantData : ScriptableObject
    {
        [Header("Who they are")]
        [Tooltip("The traveler's real name, shown in the booth.")]
        public string displayName = "New Traveler";

        [Tooltip("Which day (1-3) this traveler arrives.")]
        [Range(1, 3)] public int day = 1;

        [Tooltip("Order within the day. Lower numbers arrive first.")]
        public int order = 1;

        public Race race = Race.Human;
        public string homeland = "Vale of Tarn";
        public Purpose statedPurpose = Purpose.Visit;

        [TextArea(2, 4)]
        [Tooltip("The line they say when they reach the gate.")]
        public string dialogue = "";

        [Header("Portrait")]
        [Tooltip("Optional. Leave empty to use a generated placeholder face.")]
        public Sprite portrait;

        [Tooltip("Optional, only if Portrait is set to your own art: the same picture with the eyes closed, used for blinking.")]
        public Sprite portraitEyesClosed;

        [Tooltip("Optional, only if Portrait is set to your own art: the same picture with the mouth open, used while talking.")]
        public Sprite portraitMouthOpen;

        [Tooltip("Optional. The portrait on the Traveler's Seal. Leave empty to use the portrait (or a generated face).")]
        public Sprite sealPortrait;

        [Tooltip("Seed for the generated placeholder face. Give the same person the same seed on every day.")]
        public int portraitSeed = 1;

        [Header("Traveler's Seal (passport)")]
        public string sealName = "";

        [Tooltip("The day the seal's magic fades. Format: YYYY-MM-DD, for example 1412-03-11.")]
        public string sealFades = "1415-01-01";

        [Tooltip("Untick for fraud cases where the seal's portrait shows someone else (a glamour or a stolen seal).")]
        public bool sealPortraitMatches = true;

        [Header("Writ of Passage (visa)")]
        public WritType writType = WritType.None;
        public string writName = "";

        [Header("Oath of Sponsorship (sponsor letter)")]
        public bool hasOath;
        [Tooltip("The name the oath is sworn for.")]
        public string oathName = "";
        [Tooltip("Who swore the oath: an employer, a family member, an official.")]
        public string oathSwornBy = "";

        [Header("Answer and outcomes")]
        [Tooltip("What the rules say. The game checks this against the RuleChecker and warns you in the Console if they disagree.")]
        public Decision expectedDecision = Decision.Approve;

        [TextArea(2, 4)] public string outcomeIfApproved = "";
        [TextArea(2, 4)] public string outcomeIfDenied = "";

        [Header("In our world")]
        [TextArea(2, 5)]
        [Tooltip("The real-life situation this traveler mirrors. Shown after the decision and on the end screen. Leave empty for none.")]
        public string realWorldParallel = "";

        public bool HasWrit => writType != WritType.None;

        /// <summary>The day the seal fades, as a date. A badly typed date counts as already faded, and logs a warning.</summary>
        public DateTime SealFadesDate
        {
            get
            {
                if (DateTime.TryParseExact(sealFades, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                        DateTimeStyles.None, out DateTime date))
                {
                    return date;
                }

                Debug.LogWarning($"[By the Book] {name}: seal date '{sealFades}' is not in YYYY-MM-DD format.", this);
                return DateTime.MinValue;
            }
        }

        public string OutcomeFor(Decision decision) =>
            decision == Decision.Approve ? outcomeIfApproved : outcomeIfDenied;
    }
}
