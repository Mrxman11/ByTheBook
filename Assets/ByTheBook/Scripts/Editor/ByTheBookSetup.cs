using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace ByTheBook.EditorTools
{
    /// <summary>
    /// Editor-only setup. Creates the 15 traveler assets in Assets/Resources/Applicants and imports
    /// TextMeshPro's essential resources. Runs once automatically the first time the project opens with
    /// these scripts, and is also available from the menu bar under "By the Book".
    /// After the assets exist, edit applicants in the Inspector; this script will not overwrite them
    /// unless you choose "Rebuild Applicant Data".
    /// </summary>
    [InitializeOnLoad]
    public static class ByTheBookSetup
    {
        const string ApplicantFolder = "Assets/Resources/Applicants";
        const string AutoSetupKey = "ByTheBook.AutoSetupDone";

        // The first version's applicants. Their data no longer fits the fantasy fields, so they are replaced.
        static readonly string[] OldRoster =
        {
            "D1_01_Elena", "D1_02_Tomas", "D1_03_Viktor", "D1_04_Amira", "D1_05_Charles",
            "D2_01_Grace", "D2_02_Daniel", "D2_03_Lena", "D2_04_Ivan", "D2_05_Sofia",
            "D3_01_Tomas", "D3_02_Amira", "D3_03_Maria", "D3_04_Stefan", "D3_05_Richard"
        };

        static ByTheBookSetup()
        {
            EditorApplication.delayCall += AutoSetup;
        }

        static void AutoSetup()
        {
            if (SessionState.GetBool(AutoSetupKey, false) || EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            SessionState.SetBool(AutoSetupKey, true);

            bool removedOld = RemoveOldRoster();
            if (removedOld || !HasApplicantAssets())
                CreateApplicants(false);
            EnsureTmpEssentials();
        }

        static bool RemoveOldRoster()
        {
            bool removed = false;
            foreach (string oldName in OldRoster)
            {
                string path = $"{ApplicantFolder}/{oldName}.asset";
                if (AssetDatabase.LoadMainAssetAtPath(path) != null)
                {
                    AssetDatabase.DeleteAsset(path);
                    removed = true;
                }
            }
            if (removed)
                Debug.Log("[By the Book] Replaced the old applicants with the fantasy travelers.");
            return removed;
        }

        [MenuItem("By the Book/Set Up Game Data")]
        static void SetUpFromMenu()
        {
            RemoveOldRoster();
            CreateApplicants(false);
            EnsureTmpEssentials();
            ValidateApplicants();
        }

        [MenuItem("By the Book/Rebuild Applicant Data (overwrites edits)")]
        static void RebuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Rebuild applicant data?",
                    "This replaces all 15 traveler assets with the original versions. Any edits you made to them will be lost.",
                    "Rebuild", "Cancel"))
            {
                CreateApplicants(true);
                ValidateApplicants();
            }
        }

        [MenuItem("By the Book/Check Applicants Against Rules")]
        static void ValidateApplicants()
        {
            string[] guids = AssetDatabase.FindAssets("t:ApplicantData", new[] { "Assets" });
            int problems = 0;
            foreach (string guid in guids)
            {
                var a = AssetDatabase.LoadAssetAtPath<ApplicantData>(AssetDatabase.GUIDToAssetPath(guid));
                CheckResult result = RuleChecker.Check(a, a.day);
                if (result.Correct != a.expectedDecision)
                {
                    problems++;
                    Debug.LogWarning($"[By the Book] {a.name} (day {a.day}): expected {a.expectedDecision}, rules say {result.Correct}. " +
                                     string.Join(" ", result.Problems), a);
                }
            }
            Debug.Log($"[By the Book] Checked {guids.Length} applicants. {problems} mismatch(es).");
        }

        static bool HasApplicantAssets()
        {
            return AssetDatabase.IsValidFolder(ApplicantFolder) &&
                   AssetDatabase.FindAssets("t:ApplicantData", new[] { ApplicantFolder }).Length > 0;
        }

        // ---------- TextMeshPro ----------

        static void EnsureTmpEssentials()
        {
            if (AssetDatabase.FindAssets("t:TMP_Settings", new[] { "Assets" }).Length > 0)
                return;

            // Called through reflection so a TMP version change can never stop this project from compiling.
            Type importer = AppDomain.CurrentDomain.GetAssemblies()
                .Select(assembly => assembly.GetType("TMPro.TMP_PackageResourceImporter"))
                .FirstOrDefault(type => type != null);
            MethodInfo import = importer?.GetMethod("ImportResources", BindingFlags.Public | BindingFlags.Static,
                null, new[] { typeof(bool), typeof(bool), typeof(bool) }, null);

            if (import != null)
            {
                import.Invoke(null, new object[] { true, false, false });
                Debug.Log("[By the Book] Imported TextMeshPro Essential Resources.");
            }
            else
            {
                Debug.LogWarning("[By the Book] Please import TextMeshPro Essential Resources: " +
                                 "Window > TextMeshPro > Import TMP Essential Resources.");
            }
        }

        // ---------- Applicants ----------

        static void EnsureFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            if (!AssetDatabase.IsValidFolder(ApplicantFolder))
                AssetDatabase.CreateFolder("Assets/Resources", "Applicants");
        }

        static int created;
        static bool overwriteExisting;

        static void CreateApplicants(bool overwrite)
        {
            EnsureFolder();
            created = 0;
            overwriteExisting = overwrite;

            // ===== DAY 1 (14th of Thawmonth): seal not faded, portrait matches, names match =====

            Make("D1_01_Elowen", a =>
            {
                a.displayName = "Elowen Brightbrook"; a.day = 1; a.order = 1; a.race = Race.Elf; a.homeland = "Silverwood";
                a.portraitSeed = 11; a.statedPurpose = Purpose.Visit;
                a.dialogue = "My sister is to be wed in the Spire tomorrow. I'm to stand beside her.";
                a.sealName = "Elowen Brightbrook"; a.sealFades = "1416-08-02";
                a.expectedDecision = Decision.Approve;
                a.outcomeIfApproved = "Elowen reached her sister's wedding with an hour to spare.";
                a.outcomeIfDenied = "Elowen heard the wedding bells from an inn outside the walls.";
                a.realWorldParallel = "";
            });

            Make("D1_02_Torvak", a =>
            {
                a.displayName = "Torvak Ashborn"; a.day = 1; a.order = 2; a.race = Race.HalfOrc; a.homeland = "Ashen Marches";
                a.portraitSeed = 21; a.statedPurpose = Purpose.Kin;
                a.dialogue = "My daughter was born last week. I sent for a new seal in Deepwinter, but the scribes' hall is months behind.";
                a.sealName = "Torvak Ashborn"; a.sealFades = "1412-03-11";
                a.expectedDecision = Decision.Deny;
                a.outcomeIfApproved = "Torvak held his daughter for the first time that night.";
                a.outcomeIfDenied = "Torvak went home to wait for the scribes. He missed his daughter's first month.";
                a.realWorldParallel = "Passport offices can fall months behind. In 2022 and 2023, renewal backlogs in the US and the UK left many people unable to travel for weeks or months.";
            });

            Make("D1_03_Corvin", a =>
            {
                a.displayName = "Corvin Vale"; a.day = 1; a.order = 3; a.race = Race.Human; a.homeland = "Vale of Tarn";
                a.portraitSeed = 31; a.statedPurpose = Purpose.Visit;
                a.dialogue = "Trading trip. In and out, two days.";
                a.sealName = "Corvin Vale"; a.sealFades = "1418-05-19"; a.sealPortraitMatches = false;
                a.expectedDecision = Decision.Deny;
                a.outcomeIfApproved = "The man wearing Corvin Vale's seal was a glamour-thief. He was caught a week later smuggling cursed relics.";
                a.outcomeIfDenied = "The seal had been stolen. The real Corvin Vale got it back a month later.";
                a.realWorldParallel = "Document checks exist for real reasons. In 2014, two passengers boarded Malaysia Airlines flight MH370 using stolen passports that were already listed in INTERPOL's database.";
            });

            Make("D1_04_Brynja", a =>
            {
                a.displayName = "Brynja Stonehallow"; a.day = 1; a.order = 4; a.race = Race.Dwarf; a.homeland = "Ironhold";
                a.portraitSeed = 41; a.statedPurpose = Purpose.Study;
                a.dialogue = "My first term at the Academy begins on Moonday. I waited a year for this writ.";
                a.sealName = "Brynja Stonehallow"; a.sealFades = "1417-11-30";
                a.writType = WritType.Scholar; a.writName = "Brynja Stonehalow";
                a.expectedDecision = Decision.Deny;
                a.outcomeIfApproved = "Brynja made it to her first lecture. Nobody ever noticed the missing letter.";
                a.outcomeIfDenied = "Brynja sent her writ back to fix a clerk's slip of the quill. The fee took most of her savings.";
                a.realWorldParallel = "One wrong letter matters. Travelers are refused boarding or entry when the name on a visa or ticket doesn't exactly match their passport, and fixing a clerk's error can mean new fees and weeks of waiting.";
            });

            Make("D1_05_Aurelian", a =>
            {
                a.displayName = "Lord Aurelian Goldcrest"; a.day = 1; a.order = 5; a.race = Race.Human; a.homeland = "Goldcrest";
                a.portraitSeed = 51; a.statedPurpose = Purpose.Visit;
                a.dialogue = "I'm here to look at a few towers. My advocates prepared everything.";
                a.sealName = "Aurelian Goldcrest"; a.sealFades = "1421-01-15";
                a.writType = WritType.Wayfarer; a.writName = "Aurelian Goldcrest";
                a.expectedDecision = Decision.Approve;
                a.outcomeIfApproved = "Lord Aurelian bought two towers in the Mage Quarter that afternoon.";
                a.outcomeIfDenied = "Lord Aurelian's advocates filed a complaint. He passed through the eastern gate an hour later.";
                a.realWorldParallel = "Many countries have offered residence or citizenship through 'golden visa' programs to people who invest large sums of money.";
            });

            // ===== DAY 2 (15th of Thawmonth): + Writ of Passage required, writ matches purpose =====

            Make("D2_01_Sela", a =>
            {
                a.displayName = "Sela Moonbrook"; a.day = 2; a.order = 1; a.race = Race.Elf; a.homeland = "Silverwood";
                a.portraitSeed = 61; a.statedPurpose = Purpose.Study;
                a.dialogue = "I'm here to train as a healer at the Academy. Everything is in order, I hope?";
                a.sealName = "Sela Moonbrook"; a.sealFades = "1416-06-21";
                a.writType = WritType.Scholar; a.writName = "Sela Moonbrook";
                a.expectedDecision = Decision.Approve;
                a.outcomeIfApproved = "Sela began her healer's training on time. Highspire's infirmaries were short of hands.";
                a.outcomeIfDenied = "Sela lost her place at the Academy. The next intake is in a year.";
                a.realWorldParallel = "Many countries recruit nurses trained abroad to fill shortages in their hospitals.";
            });

            Make("D2_02_Durin", a =>
            {
                a.displayName = "Durin Coalbeard"; a.day = 2; a.order = 2; a.race = Race.Dwarf; a.homeland = "Ironhold";
                a.portraitSeed = 71; a.statedPurpose = Purpose.Work;
                a.dialogue = "A recruiter found me work in the crystal mines. He said a Wayfarer writ is fine to start.";
                a.sealName = "Durin Coalbeard"; a.sealFades = "1417-02-10";
                a.writType = WritType.Wayfarer; a.writName = "Durin Coalbeard";
                a.expectedDecision = Decision.Deny;
                a.outcomeIfApproved = "Durin started in the mines on Moonday. The recruiter takes a third of every wage.";
                a.outcomeIfDenied = "Durin had paid the recruiter a year's savings. The recruiter vanished.";
                a.realWorldParallel = "Migrant workers are often charged large recruitment fees, and some are placed on the wrong visa, which leaves them in debt and open to exploitation.";
            });

            Make("D2_03_Lena", a =>
            {
                a.displayName = "Lena Farrow"; a.day = 2; a.order = 3; a.race = Race.Human; a.homeland = "Vale of Tarn";
                a.portraitSeed = 81; a.statedPurpose = Purpose.Kin;
                a.dialogue = "My mother goes under the healers' knife tomorrow. When I set out yesterday, nobody needed a writ.";
                a.sealName = "Lena Farrow"; a.sealFades = "1415-09-09";
                a.expectedDecision = Decision.Deny;
                a.outcomeIfApproved = "Lena sat at her mother's bedside through the healing.";
                a.outcomeIfDenied = "Lena applied for a Kin writ from an inn by the gate. Her mother's healing went ahead without her.";
                a.realWorldParallel = "Entry rules can change overnight. People who set out under one set of rules can arrive to find another.";
            });

            Make("D2_04_Ivo", a =>
            {
                a.displayName = "Ivo Marsh"; a.day = 2; a.order = 4; a.race = Race.Human; a.homeland = "Vale of Tarn";
                a.portraitSeed = 91; a.statedPurpose = Purpose.Work;
                a.dialogue = "Building work on the new tower. My papers are good, yes?";
                a.sealName = "Ivo Marsh"; a.sealFades = "1417-07-07"; a.sealPortraitMatches = false;
                a.writType = WritType.Labor; a.writName = "Ivo Marsh";
                a.expectedDecision = Decision.Deny;
                a.outcomeIfApproved = "The man carrying Ivo Marsh's seal disappeared into the city. The watch later tied him to a ring that sells people into bonded labor.";
                a.outcomeIfDenied = "The seal belonged to someone else. The man carrying it was held for questioning.";
                a.realWorldParallel = "Stolen and fake documents are used by smugglers and traffickers, one real reason border checks exist. INTERPOL's database lists around 138 million stolen, lost or revoked travel documents.";
            });

            Make("D2_05_Seraphine", a =>
            {
                a.displayName = "Seraphine Duval"; a.day = 2; a.order = 5; a.race = Race.Elf; a.homeland = "Silverwood";
                a.portraitSeed = 101; a.statedPurpose = Purpose.Work;
                a.dialogue = "The Arcane Consortium's advocates arranged my writ. Four days, start to finish.";
                a.sealName = "Seraphine Duval"; a.sealFades = "1420-04-04";
                a.writType = WritType.Labor; a.writName = "Seraphine Duval";
                a.expectedDecision = Decision.Approve;
                a.outcomeIfApproved = "Seraphine took up her post on Moonday. Her writ took four days. Durin's would have taken eight months.";
                a.outcomeIfDenied = "The Consortium sent a carriage to the eastern gate. Seraphine was inside the walls by supper.";
                a.realWorldParallel = "Some visa systems let applicants or employers pay extra for a faster decision, so how long you wait can depend on what you can afford.";
            });

            // ===== DAY 3 (16th of Thawmonth): + half-orcs need an Oath of Sponsorship =====

            Make("D3_01_Torvak", a =>
            {
                a.displayName = "Torvak Ashborn"; a.day = 3; a.order = 1; a.race = Race.HalfOrc; a.homeland = "Ashen Marches";
                a.portraitSeed = 21; a.statedPurpose = Purpose.Kin;
                a.dialogue = "New seal. Kin writ. I did everything you told me.";
                a.sealName = "Torvak Ashborn"; a.sealFades = "1424-03-01";
                a.writType = WritType.Kin; a.writName = "Torvak Ashborn";
                a.expectedDecision = Decision.Deny;
                a.outcomeIfApproved = "Torvak met his daughter. She was already a month old.";
                a.outcomeIfDenied = "Torvak was told an Oath of Sponsorship takes six to ten weeks. His daughter will be three months old by then.";
                a.realWorldParallel = "In January 2017, a US executive order suddenly barred travelers from seven Muslim-majority countries. The Department of Homeland Security said 109 people already in transit were denied entry.";
            });

            Make("D3_02_Brynja", a =>
            {
                a.displayName = "Brynja Stonehallow"; a.day = 3; a.order = 2; a.race = Race.Dwarf; a.homeland = "Ironhold";
                a.portraitSeed = 41; a.statedPurpose = Purpose.Study;
                a.dialogue = "They fixed the spelling. It cost me my savings and three weeks of lectures.";
                a.sealName = "Brynja Stonehallow"; a.sealFades = "1417-11-30";
                a.writType = WritType.Scholar; a.writName = "Brynja Stonehallow";
                a.expectedDecision = Decision.Approve;
                a.outcomeIfApproved = "Brynja made it. She will have to retake the two courses she missed.";
                a.outcomeIfDenied = "Brynja had nothing left to pay for another try. She gave up her place for a year.";
                a.realWorldParallel = "Fixing a mistake on an official document often means paying again and waiting again, even when the mistake wasn't yours.";
            });

            Make("D3_03_Maela", a =>
            {
                a.displayName = "Maela Thornhide"; a.day = 3; a.order = 3; a.race = Race.HalfOrc; a.homeland = "Ashen Marches";
                a.portraitSeed = 111; a.statedPurpose = Purpose.Kin;
                a.dialogue = "My husband swore the oath last night, as soon as he heard about the decree.";
                a.sealName = "Maela Thornhide"; a.sealFades = "1418-12-12";
                a.writType = WritType.Kin; a.writName = "Maela Thornhide";
                a.hasOath = true; a.oathName = "Maela Thornhide"; a.oathSwornBy = "Rusk Thornhide (husband)";
                a.expectedDecision = Decision.Approve;
                a.outcomeIfApproved = "Maela and Rusk were together for the first time in two years.";
                a.outcomeIfDenied = "Maela went home. Rusk's next leave from the forge is in six months.";
                a.realWorldParallel = "Family reunification can take years. Spouses and children are often kept apart by waiting lists and extra paperwork.";
            });

            Make("D3_04_Grom", a =>
            {
                a.displayName = "Grom Redtusk"; a.day = 3; a.order = 4; a.race = Race.HalfOrc; a.homeland = "Ashen Marches";
                a.portraitSeed = 121; a.statedPurpose = Purpose.Work;
                a.dialogue = "Forge work. Here is the oath from my employer, like the decree says.";
                a.sealName = "Grom Redtusk"; a.sealFades = "1417-10-10";
                a.writType = WritType.Labor; a.writName = "Grom Redtusk";
                a.hasOath = true; a.oathName = "Urzak Redtusk"; a.oathSwornBy = "Blackforge Smithy";
                a.expectedDecision = Decision.Deny;
                a.outcomeIfApproved = "The oath belonged to another worker. Blackforge Smithy reported it stolen the next day.";
                a.outcomeIfDenied = "Grom admitted he bought the oath from a broker for two months' wages, the morning the decree was read.";
                a.realWorldParallel = "Brokers sell fake or stolen job offers and sponsorship papers to people desperate to migrate, often for months of wages.";
            });

            Make("D3_05_Garrok", a =>
            {
                a.displayName = "Lord Garrok Ironmaw"; a.day = 3; a.order = 5; a.race = Race.HalfOrc; a.homeland = "Ashen Marches";
                a.portraitSeed = 131; a.statedPurpose = Purpose.Visit;
                a.dialogue = "I'm inspecting my trading houses. The Chancellor swore my oath himself, over dinner.";
                a.sealName = "Garrok Ironmaw"; a.sealFades = "1422-08-08";
                a.writType = WritType.Wayfarer; a.writName = "Garrok Ironmaw";
                a.hasOath = true; a.oathName = "Garrok Ironmaw"; a.oathSwornBy = "Chancellor Edric Vane, Royal Treasury";
                a.expectedDecision = Decision.Approve;
                a.outcomeIfApproved = "The decree was meant for 'dangerous' half-orcs. Lord Garrok's oath took the Chancellor five minutes.";
                a.outcomeIfDenied = "Lord Garrok's advocates had him through the gate by morning.";
                a.realWorldParallel = "Rules aimed at a whole group rarely land evenly. Waivers, lawyers and connections are far easier to reach for people with money.";
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (created > 0)
                Debug.Log($"[By the Book] Created {created} traveler assets in {ApplicantFolder}.");
        }

        static void Make(string assetName, Action<ApplicantData> fill)
        {
            string path = $"{ApplicantFolder}/{assetName}.asset";
            bool exists = AssetDatabase.LoadAssetAtPath<ApplicantData>(path) != null;
            if (exists && !overwriteExisting)
                return;
            if (exists)
                AssetDatabase.DeleteAsset(path);

            var applicant = ScriptableObject.CreateInstance<ApplicantData>();
            fill(applicant);
            AssetDatabase.CreateAsset(applicant, path);
            created++;
        }
    }
}
