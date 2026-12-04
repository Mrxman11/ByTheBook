using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ByTheBook.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/Game.unity: a camera, an EventSystem, the GameManager and a canvas holding every
    /// screen as real objects you can edit. Run it once from the menu: By the Book > Build Game Scene.
    /// After that, edit the scene by hand. Running it again replaces the scene and your layout edits.
    /// </summary>
    public static class SceneBuilder
    {
        const string ScenePath = "Assets/Scenes/Game.unity";

        [MenuItem("By the Book/Build Game Scene")]
        public static void Build()
        {
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Rebuild the Game scene?",
                    "Assets/Scenes/Game already exists. Rebuilding replaces it, and any layout or style changes " +
                    "you made in it will be lost.", "Rebuild", "Cancel"))
            {
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (!AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.CreateFolder("Assets", "Scenes");

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Background;
            cameraObject.transform.position = new Vector3(0f, 0f, -10f);

            // Input for UI clicks
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
            var module = eventSystem.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            eventSystem.AddComponent<StandaloneInputModule>();
#endif

            // Canvas
            var canvasObject = new GameObject("By the Book Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var ui = canvasObject.AddComponent<GameUI>();
            Transform root = canvasObject.transform;

            BuildTitle(root, ui.title);
            BuildDayIntro(root, ui.dayIntro);
            BuildDesk(root, ui.desk);
            BuildOutcome(root, ui.outcome);
            BuildEndOfDay(root, ui.endOfDay);
            BuildFired(root, ui.fired);
            BuildEnd(root, ui.end);

            // Only the title is visible while editing. Tick another screen's root in the Hierarchy to edit it.
            ui.dayIntro.root.SetActive(false);
            ui.desk.root.SetActive(false);
            ui.outcome.root.SetActive(false);
            ui.endOfDay.root.SetActive(false);
            ui.fired.root.SetActive(false);
            ui.end.root.SetActive(false);

            // Game manager
            var manager = new GameObject("GameManager").AddComponent<GameManager>();
            manager.ui = ui;

            EditorUtility.SetDirty(ui);
            EditorUtility.SetDirty(manager);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AddToBuildSettings();

            Debug.Log("[By the Book] Built " + ScenePath + ". Press Play to test it.");
        }

        static void AddToBuildSettings()
        {
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        // ---------- Helpers ----------

        static Vector2 V(float x, float y) => new Vector2(x, y);

        static RectTransform ScreenRoot(Transform parent, string name, Color background)
        {
            return UIKit.MakePanel(parent, name, background, Vector2.zero, Vector2.one, true).rectTransform;
        }

        static TextMeshProUGUI Bold(TextMeshProUGUI text)
        {
            text.fontStyle = FontStyles.Bold;
            return text;
        }

        static TextMeshProUGUI LabelOf(Button button) => button.GetComponentInChildren<TextMeshProUGUI>(true);

        /// <summary>A small grey caption with a bold value under it. Returns the value text.</summary>
        static TextMeshProUGUI Field(Transform parent, string caption, float left, float right, float top, float bottom,
            float valueSize, string sample)
        {
            float captionBottom = top - (top - bottom) * 0.32f;
            UIKit.MakeText(parent, caption, 18, Palette.FadedInk, TextAlignmentOptions.BottomLeft,
                V(left, captionBottom), V(right, top), name: caption + " Label");
            return Bold(UIKit.MakeText(parent, sample, valueSize, Palette.Ink, TextAlignmentOptions.TopLeft,
                V(left, bottom), V(right, captionBottom), name: caption + " Value").AutoSize(16));
        }

        // ---------- Screens ----------

        static void BuildTitle(Transform canvas, TitleScreen screen)
        {
            RectTransform s = ScreenRoot(canvas, "Title Screen", Palette.Background);
            screen.root = s.gameObject;

            Bold(UIKit.MakeText(s, "BY THE BOOK", 132, Palette.Gold, TextAlignmentOptions.Center,
                V(0.1f, 0.6f), V(0.9f, 0.82f), name: "Title"));
            UIKit.MakeText(s, "One gatewarden. Three days. Fifteen travelers.", 40, Palette.LightText,
                TextAlignmentOptions.Center, V(0.1f, 0.52f), V(0.9f, 0.6f), name: "Subtitle");

            screen.startButton = UIKit.MakeButton(s, "Start", Palette.Approve, Color.white, 44,
                V(0.4f, 0.33f), V(0.6f, 0.43f), null);
            screen.quitButton = UIKit.MakeButton(s, "Quit", Palette.Neutral, Color.white, 36,
                V(0.43f, 0.2f), V(0.57f, 0.28f), null);

            UIKit.MakeText(s, "A serious game about borders, paperwork and the people behind each file.", 26,
                Palette.MutedText, TextAlignmentOptions.Center, V(0.1f, 0.04f), V(0.9f, 0.1f), name: "Footer");
        }

        static void BuildDayIntro(Transform canvas, DayIntroScreen screen)
        {
            RectTransform s = ScreenRoot(canvas, "Day Intro Screen", Palette.Background);
            screen.root = s.gameObject;

            screen.dayText = Bold(UIKit.MakeText(s, "DAY 1", 110, Palette.Gold, TextAlignmentOptions.Center,
                V(0.1f, 0.83f), V(0.9f, 0.97f), name: "Day"));
            screen.dateText = UIKit.MakeText(s, "14th of Thawmonth, 1412 of the Spire", 36, Palette.MutedText,
                TextAlignmentOptions.Center, V(0.1f, 0.77f), V(0.9f, 0.83f), name: "Date");

            RectTransform decree = UIKit.MakePanel(s, "Decree", Palette.Paper, V(0.2f, 0.17f), V(0.8f, 0.74f)).rectTransform;
            UIKit.MakeText(decree, "COUNCIL OF MAGES  -  DECREE TO THE WARDENS", 24, Palette.FadedInk,
                TextAlignmentOptions.Center, V(0.05f, 0.88f), V(0.95f, 0.97f), name: "Header");
            screen.decreeTitleText = Bold(UIKit.MakeText(decree, "Decree title", 40, Palette.Ink, TextAlignmentOptions.TopLeft,
                V(0.06f, 0.74f), V(0.94f, 0.87f), name: "Decree Title").AutoSize(24));
            screen.decreeBodyText = UIKit.MakeText(decree, "Decree text", 30, Palette.Ink, TextAlignmentOptions.TopLeft,
                V(0.06f, 0.36f), V(0.94f, 0.73f), name: "Decree Body").AutoSize(20);
            screen.rulesText = UIKit.MakeText(decree, "Rules", 26, Palette.Ink, TextAlignmentOptions.TopLeft,
                V(0.06f, 0.03f), V(0.94f, 0.35f), name: "Rules").AutoSize(16);

            screen.beginButton = UIKit.MakeButton(s, "Open the gate", Palette.Approve, Color.white, 36,
                V(0.4f, 0.04f), V(0.6f, 0.13f), null);
        }

        static void BuildDesk(Transform canvas, DeskScreen screen)
        {
            RectTransform s = ScreenRoot(canvas, "Desk Screen", Palette.Background);
            screen.root = s.gameObject;

            // Top bar
            RectTransform bar = UIKit.MakePanel(s, "Top Bar", Palette.TopBar, V(0f, 0.93f), V(1f, 1f)).rectTransform;
            screen.dayDateText = UIKit.MakeText(bar, "DAY 1 | 14 Thawmonth 1412", 30, Palette.LightText,
                TextAlignmentOptions.Left, V(0.02f, 0f), V(0.4f, 1f), name: "Day and Date");
            screen.counterText = UIKit.MakeText(bar, "Traveler 1 of 5", 30, Palette.LightText,
                TextAlignmentOptions.Center, V(0.35f, 0f), V(0.65f, 1f), name: "Counter");
            screen.citationsText = Bold(UIKit.MakeText(bar, "Citations: 0 / 3", 30, Palette.LightText,
                TextAlignmentOptions.Right, V(0.6f, 0f), V(0.98f, 1f), name: "Citations"));

            // Traveler booth
            RectTransform booth = UIKit.MakePanel(s, "Traveler Booth", Palette.Booth, V(0.015f, 0.17f), V(0.29f, 0.915f)).rectTransform;
            screen.portrait = UIKit.MakeImage(booth, "Portrait", null, V(0.1f, 0.55f), V(0.9f, 0.97f));
            screen.nameText = Bold(UIKit.MakeText(booth, "Traveler Name", 38, Palette.LightText, TextAlignmentOptions.Center,
                V(0.04f, 0.48f), V(0.96f, 0.55f), name: "Name").AutoSize(24));
            screen.raceHomelandText = UIKit.MakeText(booth, "Race from Homeland", 24, Palette.MutedText,
                TextAlignmentOptions.Center, V(0.04f, 0.43f), V(0.96f, 0.48f), name: "Race and Homeland").AutoSize(16);
            screen.purposeText = UIKit.MakeText(booth, "Purpose: Visiting", 26, Palette.Gold,
                TextAlignmentOptions.Center, V(0.04f, 0.37f), V(0.96f, 0.43f), name: "Purpose").AutoSize(16);
            RectTransform bubble = UIKit.MakePanel(booth, "Dialogue Box", Palette.BoothCard, V(0.05f, 0.13f), V(0.95f, 0.36f)).rectTransform;
            screen.dialogueText = UIKit.MakeText(bubble, "\"What the traveler says.\"", 26, Palette.LightText,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, V(18, 12), V(-18, -12), "Dialogue").AutoSize(16);
            screen.dialogueText.fontStyle = FontStyles.Italic;
            screen.handsText = UIKit.MakeText(booth, "Hands you: Traveler's Seal", 22, Palette.MutedText,
                TextAlignmentOptions.Center, V(0.04f, 0.02f), V(0.96f, 0.12f), name: "Documents Handed").AutoSize(14);

            // Desk with document tabs
            RectTransform deskPanel = UIKit.MakePanel(s, "Desk", Palette.Desk, V(0.305f, 0.17f), V(0.705f, 0.915f)).rectTransform;
            RectTransform tabs = UIKit.MakeBox(deskPanel, "Document Tabs", V(0.03f, 0.885f), V(0.97f, 0.975f));
            screen.sealTab = UIKit.MakeButton(tabs, "Seal", Palette.TabActive, Palette.Ink, 28, V(0.01f, 0f), V(0.323f, 1f), null);
            screen.writTab = UIKit.MakeButton(tabs, "Writ", Palette.TabIdle, Palette.Ink, 28, V(0.343f, 0f), V(0.657f, 1f), null);
            screen.oathTab = UIKit.MakeButton(tabs, "Oath", Palette.TabIdle, Palette.Ink, 28, V(0.677f, 0f), V(0.99f, 1f), null);
            RectTransform docArea = UIKit.MakeBox(deskPanel, "Documents", V(0.04f, 0.03f), V(0.96f, 0.865f));

            BuildSeal(docArea, screen);
            BuildWrit(docArea, screen);
            BuildOath(docArea, screen);
            screen.writPanel.SetActive(false);
            screen.oathPanel.SetActive(false);

            // Warden's Codex
            RectTransform codex = UIKit.MakePanel(s, "Warden's Codex", Palette.Codex, V(0.72f, 0.03f), V(0.985f, 0.915f)).rectTransform;
            Bold(UIKit.MakeText(codex, "WARDEN'S CODEX", 38, Palette.Ink, TextAlignmentOptions.Center,
                V(0.05f, 0.92f), V(0.95f, 0.99f), name: "Heading"));
            screen.codexDateText = UIKit.MakeText(codex, "Today: 14 Thawmonth 1412", 26, Palette.Ink,
                TextAlignmentOptions.Center, V(0.05f, 0.86f), V(0.95f, 0.92f), name: "Today");
            screen.codexRulesText = UIKit.MakeText(codex, "1. Rule text", 28, Palette.Ink, TextAlignmentOptions.TopLeft,
                V(0.07f, 0.2f), V(0.93f, 0.84f), name: "Rules").AutoSize(18);
            UIKit.MakeText(codex, "If any paper breaks the Codex, deny entry. If every rule is met, approve.\n\n" +
                                  "Every wrong decision earns a citation. Three citations and you are dismissed.",
                21, Palette.FadedInk, TextAlignmentOptions.BottomLeft, V(0.07f, 0.03f), V(0.93f, 0.2f), name: "Footnote").AutoSize(14);

            // Decision buttons and hint
            screen.approveButton = UIKit.MakeButton(s, "APPROVE", Palette.Approve, Color.white, 48, V(0.305f, 0.03f), V(0.5f, 0.15f), null);
            screen.denyButton = UIKit.MakeButton(s, "DENY", Palette.Deny, Color.white, 48, V(0.51f, 0.03f), V(0.705f, 0.15f), null);
            UIKit.MakeText(s, "Click each paper to inspect it. Compare it with the Codex, then stamp your decision.",
                22, Palette.MutedText, TextAlignmentOptions.Center, V(0.015f, 0.03f), V(0.29f, 0.15f), name: "Hint");
        }

        static void BuildSeal(Transform docArea, DeskScreen screen)
        {
            RectTransform cover = UIKit.MakePanel(docArea, "Traveler's Seal", Palette.SealCover, Vector2.zero, Vector2.one).rectTransform;
            screen.sealPanel = cover.gameObject;
            screen.sealHeaderText = Bold(UIKit.MakeText(cover, "HOMELAND  -  TRAVELER'S SEAL", 28, Palette.Gold,
                TextAlignmentOptions.Center, V(0.03f, 0.87f), V(0.97f, 0.98f), name: "Header").AutoSize(18));

            RectTransform page = UIKit.MakePanel(cover, "Page", Palette.Paper, V(0.03f, 0.04f), V(0.97f, 0.86f)).rectTransform;
            UIKit.MakePanel(page, "Portrait Frame", Palette.SealCover, V(0.05f, 0.28f), V(0.42f, 0.94f));
            screen.sealPortrait = UIKit.MakeImage(page, "Seal Portrait", null, V(0.05f, 0.28f), V(0.42f, 0.94f), V(6, 6), V(-6, -6));

            screen.sealNameText = Field(page, "NAME", 0.47f, 0.97f, 0.95f, 0.81f, 32, "Traveler Name");
            screen.sealRaceText = Field(page, "PEOPLE", 0.47f, 0.97f, 0.80f, 0.66f, 30, "Human");
            screen.sealHomelandText = Field(page, "HOMELAND", 0.47f, 0.97f, 0.65f, 0.51f, 30, "Vale of Tarn");
            screen.sealNumberText = Field(page, "SEAL NO.", 0.47f, 0.97f, 0.50f, 0.36f, 26, "V-123456");
            screen.sealFadesText = Field(page, "MAGIC FADES ON", 0.47f, 0.97f, 0.35f, 0.21f, 30, "1 Deepwinter 1415");

            screen.sealRuneLineText = UIKit.MakeText(page, "S<VAL<<NAME<<<<<<<<<<<<<<<<<<<<", 24, Palette.FadedInk,
                TextAlignmentOptions.Center, V(0.03f, 0.04f), V(0.97f, 0.19f), name: "Rune Line").AutoSize(14);
            screen.sealRuneLineText.richText = false; // the '<' characters must not be read as formatting tags
        }

        static void BuildWrit(Transform docArea, DeskScreen screen)
        {
            RectTransform paper = UIKit.MakePanel(docArea, "Writ of Passage", Palette.WritPaper, Vector2.zero, Vector2.one).rectTransform;
            screen.writPanel = paper.gameObject;
            RectTransform band = UIKit.MakePanel(paper, "Band", Palette.WritBand, V(0f, 0.85f), V(1f, 1f)).rectTransform;
            Bold(UIKit.MakeText(band, $"WRIT OF PASSAGE   -   KINGDOM OF {Lore.Kingdom.ToUpperInvariant()}", 30, Color.white,
                TextAlignmentOptions.Center, Vector2.zero, Vector2.one, name: "Header").AutoSize(18));

            screen.writNameText = Field(paper, "BEARER", 0.07f, 0.93f, 0.80f, 0.62f, 38, "Traveler Name");
            screen.writTypeText = Field(paper, "WRIT", 0.07f, 0.93f, 0.58f, 0.34f, 64, "WAYFARER");
            screen.writIssuerText = Field(paper, "ISSUED BY", 0.07f, 0.93f, 0.30f, 0.14f, 28, "Wardens of the Gate, Highspire");
        }

        static void BuildOath(Transform docArea, DeskScreen screen)
        {
            RectTransform paper = UIKit.MakePanel(docArea, "Oath of Sponsorship", Palette.OathPaper, Vector2.zero, Vector2.one).rectTransform;
            screen.oathPanel = paper.gameObject;
            Bold(UIKit.MakeText(paper, "OATH OF SPONSORSHIP", 30, Palette.FadedInk, TextAlignmentOptions.Center,
                V(0.05f, 0.88f), V(0.95f, 0.97f), name: "Header"));
            screen.oathBodyText = UIKit.MakeText(paper, "Oath text", 32, Palette.Ink, TextAlignmentOptions.TopLeft,
                V(0.08f, 0.26f), V(0.92f, 0.85f), name: "Oath Text").AutoSize(18);
            screen.oathSignerText = UIKit.MakeText(paper, "Sworn by: Someone", 30, Palette.Ink, TextAlignmentOptions.TopLeft,
                V(0.08f, 0.06f), V(0.92f, 0.22f), name: "Sworn By").AutoSize(18);
        }

        static void BuildOutcome(Transform canvas, OutcomeScreen screen)
        {
            RectTransform s = ScreenRoot(canvas, "Outcome Popup", Palette.Dim);
            screen.root = s.gameObject;

            RectTransform card = UIKit.MakePanel(s, "Card", Palette.Paper, V(0.22f, 0.08f), V(0.78f, 0.92f), true).rectTransform;
            screen.stampText = Bold(UIKit.MakeText(card, "APPROVED", 84, Palette.Approve, TextAlignmentOptions.Center,
                V(0.05f, 0.84f), V(0.95f, 0.97f), name: "Stamp"));
            screen.stampText.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 4f);
            screen.nameText = UIKit.MakeText(card, "Traveler Name", 34, Palette.FadedInk, TextAlignmentOptions.Center,
                V(0.05f, 0.77f), V(0.95f, 0.84f), name: "Name");
            screen.outcomeText = UIKit.MakeText(card, "What happened to them.", 34, Palette.Ink, TextAlignmentOptions.Center,
                V(0.07f, 0.58f), V(0.93f, 0.77f), name: "Outcome").AutoSize(20);
            screen.outcomeText.fontStyle = FontStyles.Italic;
            screen.verdictText = UIKit.MakeText(card, "Your decision followed the Codex.", 24, Palette.FadedInk,
                TextAlignmentOptions.Center, V(0.07f, 0.42f), V(0.93f, 0.57f), name: "Verdict").AutoSize(15);

            RectTransform parallel = UIKit.MakePanel(card, "In Our World Panel", Palette.ParallelPanel,
                V(0.05f, 0.15f), V(0.95f, 0.4f)).rectTransform;
            screen.parallelPanel = parallel.gameObject;
            screen.parallelText = UIKit.MakeText(parallel, "IN OUR WORLD\nThe real situation this mirrors.", 24, Palette.Ink,
                TextAlignmentOptions.Left, Vector2.zero, Vector2.one, V(20, 12), V(-20, -12), "In Our World").AutoSize(14);

            screen.nextButton = UIKit.MakeButton(card, "Next traveler", Palette.Neutral, Color.white, 32,
                V(0.33f, 0.025f), V(0.67f, 0.12f), null);
            screen.nextLabel = LabelOf(screen.nextButton);
        }

        static TextMeshProUGUI ListWithTemplate(RectTransform screen, Vector2 min, Vector2 max, float size)
        {
            RectTransform content = UIKit.MakeScrollList(screen, Palette.Paper, min, max);
            TextMeshProUGUI template = UIKit.MakeListText(content, "<b>Traveler Name</b>   APPROVED\n<i>What happened to them.</i>", size, Palette.Ink);
            template.name = "Row Template";
            template.gameObject.SetActive(false);
            return template;
        }

        static void BuildEndOfDay(Transform canvas, EndOfDayScreen screen)
        {
            RectTransform s = ScreenRoot(canvas, "End of Day Screen", Palette.Background);
            screen.root = s.gameObject;

            screen.titleText = Bold(UIKit.MakeText(s, "END OF DAY 1", 80, Palette.Gold, TextAlignmentOptions.Center,
                V(0.1f, 0.85f), V(0.9f, 0.97f), name: "Title"));
            screen.citationsText = UIKit.MakeText(s, "Citations so far: 0 / 3", 30, Palette.MutedText,
                TextAlignmentOptions.Center, V(0.1f, 0.8f), V(0.9f, 0.85f), name: "Citations");
            screen.rowTemplate = ListWithTemplate(s, V(0.15f, 0.18f), V(0.85f, 0.78f), 28);

            screen.nextButton = UIKit.MakeButton(s, "Rest for the night", Palette.Neutral, Color.white, 32,
                V(0.36f, 0.05f), V(0.64f, 0.14f), null);
            screen.nextLabel = LabelOf(screen.nextButton);
        }

        static void BuildFired(Transform canvas, FiredScreen screen)
        {
            RectTransform s = ScreenRoot(canvas, "Dismissed Screen", Palette.TopBar);
            screen.root = s.gameObject;

            Bold(UIKit.MakeText(s, "DISMISSED FROM THE GATE", 88, Palette.Deny, TextAlignmentOptions.Center,
                V(0.05f, 0.6f), V(0.95f, 0.8f), name: "Title").AutoSize(40));
            screen.bodyText = UIKit.MakeText(s, "Body text", 36, Palette.LightText, TextAlignmentOptions.Top,
                V(0.15f, 0.3f), V(0.85f, 0.58f), name: "Body").AutoSize(22);
            screen.nextButton = UIKit.MakeButton(s, "See the travelers you met", Palette.Neutral, Color.white, 32,
                V(0.35f, 0.12f), V(0.65f, 0.22f), null);
        }

        static void BuildEnd(Transform canvas, EndScreen screen)
        {
            RectTransform s = ScreenRoot(canvas, "End Screen", Palette.Background);
            screen.root = s.gameObject;

            screen.titleText = Bold(UIKit.MakeText(s, "THREE DAYS AT THE GATE", 72, Palette.Gold, TextAlignmentOptions.Center,
                V(0.1f, 0.87f), V(0.9f, 0.98f), name: "Title"));
            screen.summaryText = UIKit.MakeText(s, "Summary", 28, Palette.MutedText, TextAlignmentOptions.Center,
                V(0.1f, 0.82f), V(0.9f, 0.87f), name: "Summary").AutoSize(18);
            screen.rowTemplate = ListWithTemplate(s, V(0.12f, 0.16f), V(0.88f, 0.8f), 26);

            screen.playAgainButton = UIKit.MakeButton(s, "Play again", Palette.Approve, Color.white, 32,
                V(0.3f, 0.04f), V(0.48f, 0.12f), null);
            screen.quitButton = UIKit.MakeButton(s, "Quit", Palette.Neutral, Color.white, 32,
                V(0.52f, 0.04f), V(0.7f, 0.12f), null);
        }
    }
}
