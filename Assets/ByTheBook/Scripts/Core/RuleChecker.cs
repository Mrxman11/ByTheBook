using System;
using System.Collections.Generic;

namespace ByTheBook
{
    /// <summary>Everything about one in-game day: its date and the decree the player reads that morning.</summary>
    public class DayInfo
    {
        public int Day;
        public DateTime Date;
        public string MemoTitle;
        public string Memo;
    }

    /// <summary>One rule in the Warden's Codex. FindProblem returns null when the traveler passes.</summary>
    public class Rule
    {
        public int SinceDay;
        public string Text;
        public Func<ApplicantData, DateTime, string> FindProblem;
    }

    /// <summary>The result of checking one traveler against one day's rules.</summary>
    public class CheckResult
    {
        public Decision Correct;
        public List<string> Problems = new List<string>();
    }

    /// <summary>
    /// All rules live here, in one place. Each day switches on more rules.
    /// To change a rule or add a new one, edit the Rules list below.
    /// </summary>
    public static class RuleChecker
    {
        public const int DayCount = 3;

        static readonly DayInfo[] Days =
        {
            new DayInfo
            {
                Day = 1,
                Date = new DateTime(1412, 3, 14),
                MemoTitle = "Welcome to the Gate of Highspire, Warden.",
                Memo = "Every traveler must show a Traveler's Seal. Its magic must not have faded, " +
                       "its portrait must match the face at your gate (beware glamours and stolen seals), " +
                       "and the name must match exactly on every paper they hand you.\n\n" +
                       "Follow the Codex. Mistakes earn citations. Three citations and you will be replaced."
            },
            new DayInfo
            {
                Day = 2,
                Date = new DateTime(1412, 3, 15),
                MemoTitle = "By order of the Council of Mages, effective today.",
                Memo = "All travelers now need a Writ of Passage, and the writ must match the purpose they " +
                       "state at your gate: Wayfarer for visiting, Labor for work, Scholar for the Academy, " +
                       "Kin for joining family.\n\n" +
                       "Travelers who set out before this order are not exempt."
            },
            new DayInfo
            {
                Day = 3,
                Date = new DateTime(1412, 3, 16),
                MemoTitle = "Royal decree, effective immediately.",
                Memo = "Following unrest in the Ashen Marches, the Crown decrees that every half-orc traveler " +
                       "must carry an Oath of Sponsorship, sworn for them by name, whatever their writ.\n\n" +
                       "This applies to all travelers, including those already on the road."
            }
        };

        public static readonly List<Rule> Rules = new List<Rule>
        {
            new Rule
            {
                SinceDay = 1,
                Text = "The Traveler's Seal must not have faded.",
                FindProblem = (a, today) =>
                    a.SealFadesDate < today
                        ? $"The seal faded on the {Lore.FormatDate(a.SealFadesDate)}."
                        : null
            },
            new Rule
            {
                SinceDay = 1,
                Text = "The seal's portrait must match the traveler.",
                FindProblem = (a, today) =>
                    a.sealPortraitMatches ? null : "The seal's portrait shows a different person."
            },
            new Rule
            {
                SinceDay = 1,
                Text = "The name must match exactly on every paper.",
                FindProblem = (a, today) =>
                {
                    if (a.HasWrit && !SameName(a.writName, a.sealName))
                        return $"The writ names {a.writName}, but the seal names {a.sealName}.";
                    if (a.hasOath && !SameName(a.oathName, a.sealName))
                        return $"The oath is sworn for {a.oathName}, not {a.sealName}.";
                    return null;
                }
            },
            new Rule
            {
                SinceDay = 2,
                Text = "A Writ of Passage is required.",
                FindProblem = (a, today) => a.HasWrit ? null : "The traveler has no Writ of Passage."
            },
            new Rule
            {
                SinceDay = 2,
                Text = "The writ must match the purpose of travel.",
                FindProblem = (a, today) =>
                    !a.HasWrit || Lore.WritFor(a.statedPurpose) == a.writType
                        ? null
                        : $"A {Lore.WritName(a.writType)} writ does not allow {Lore.PurposeName(a.statedPurpose).ToLowerInvariant()}."
            },
            new Rule
            {
                SinceDay = 3,
                Text = "Half-orc travelers must carry an Oath of Sponsorship.",
                FindProblem = (a, today) =>
                    a.race == Race.HalfOrc && !a.hasOath
                        ? "A half-orc traveler without an Oath of Sponsorship."
                        : null
            }
        };

        public static DayInfo GetDay(int day)
        {
            int index = Math.Max(1, Math.Min(day, Days.Length)) - 1;
            return Days[index];
        }

        public static List<Rule> ActiveRules(int day)
        {
            return Rules.FindAll(r => r.SinceDay <= day);
        }

        public static CheckResult Check(ApplicantData applicant, int day)
        {
            var result = new CheckResult();
            DateTime today = GetDay(day).Date;

            foreach (Rule rule in ActiveRules(day))
            {
                string problem = rule.FindProblem(applicant, today);
                if (!string.IsNullOrEmpty(problem))
                    result.Problems.Add(problem);
            }

            result.Correct = result.Problems.Count == 0 ? Decision.Approve : Decision.Deny;
            return result;
        }

        static bool SameName(string a, string b)
        {
            return string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.Ordinal);
        }
    }
}
