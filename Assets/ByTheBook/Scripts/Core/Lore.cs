using System;

namespace ByTheBook
{
    /// <summary>
    /// The names and wording of the world. Change the kingdom, city, calendar or labels here
    /// and every screen picks it up.
    /// </summary>
    public static class Lore
    {
        public const string Kingdom = "Eldmoor";
        public const string City = "Highspire";
        public const string Authority = "Wardens of the Gate";
        public const string YearSuffix = "of the Spire";

        static readonly string[] Months =
        {
            "Deepwinter", "Icemoon", "Thawmonth", "Seedtide", "Bloomtide", "Highsun",
            "Emberheat", "Harvest", "Leaffall", "Mistmoon", "Frostfall", "Longnight"
        };

        /// <summary>For example: "14th of Thawmonth, 1412 of the Spire".</summary>
        public static string FormatDate(DateTime date)
        {
            if (date == DateTime.MinValue)
                return "(unreadable)";
            return $"{date.Day}{Ordinal(date.Day)} of {Months[date.Month - 1]}, {date.Year} {YearSuffix}";
        }

        /// <summary>Short form for tight spaces: "14 Thawmonth 1412".</summary>
        public static string FormatDateShort(DateTime date)
        {
            if (date == DateTime.MinValue)
                return "(unreadable)";
            return $"{date.Day} {Months[date.Month - 1]} {date.Year}";
        }

        static string Ordinal(int day)
        {
            if (day % 100 >= 11 && day % 100 <= 13) return "th";
            switch (day % 10)
            {
                case 1: return "st";
                case 2: return "nd";
                case 3: return "rd";
                default: return "th";
            }
        }

        public static string RaceName(Race race)
        {
            switch (race)
            {
                case Race.HalfOrc: return "Half-orc";
                default: return race.ToString();
            }
        }

        public static string PurposeName(Purpose purpose)
        {
            switch (purpose)
            {
                case Purpose.Visit: return "Visiting";
                case Purpose.Work: return "Work";
                case Purpose.Study: return "Study at the Academy";
                case Purpose.Kin: return "Joining family";
                default: return purpose.ToString();
            }
        }

        public static string WritName(WritType writ)
        {
            switch (writ)
            {
                case WritType.None: return "none";
                case WritType.Wayfarer: return "Wayfarer";
                case WritType.Labor: return "Labor";
                case WritType.Scholar: return "Scholar";
                case WritType.Kin: return "Kin";
                default: return writ.ToString();
            }
        }

        /// <summary>Which writ each purpose needs.</summary>
        public static WritType WritFor(Purpose purpose)
        {
            switch (purpose)
            {
                case Purpose.Visit: return WritType.Wayfarer;
                case Purpose.Work: return WritType.Labor;
                case Purpose.Study: return WritType.Scholar;
                case Purpose.Kin: return WritType.Kin;
                default: return WritType.None;
            }
        }
    }
}
