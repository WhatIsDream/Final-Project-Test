using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace EcoSort.EditorTools
{
    /// <summary>Builds the world-space boards with buttons: the Stage 2 quiz and the Stage 3 scoreboard.</summary>
    public static partial class EcoSortBuilder
    {
        const float PixelSize = 0.002f; // metres per canvas pixel

        static readonly Color BoardColor = new Color(0.11f, 0.14f, 0.20f);
        static readonly Color PanelColor = new Color(0.18f, 0.22f, 0.30f);
        static readonly Color GreenButton = new Color(0.25f, 0.68f, 0.38f);
        static readonly Color BlueButton = new Color(0.22f, 0.45f, 0.80f);
        static readonly Color LightButton = new Color(0.93f, 0.94f, 0.96f);
        static readonly Color DarkText = new Color(0.12f, 0.13f, 0.16f);

        // ------------------------------------------------------------------ quiz (Stage 2)

        static List<QuizQuestion> DefaultQuestions()
        {
            QuizQuestion Q(string question, string a, string b, string c, int correct, string why) =>
                new QuizQuestion { question = question, options = new[] { a, b, c }, correctIndex = correct, explanation = why };

            return new List<QuizQuestion>
            {
                Q("Under Minneapolis rules, which kind of waste goes in the GREEN cart?",
                    "Recycling", "Organics", "Trash", 1,
                    "The green cart is for organics: food scraps, food-soiled paper and other compostable items. Recycling uses the blue cart."),
                Q("You are not sure whether an item can be recycled. Which bin should it go in?",
                    "Recycling", "Organics", "Trash", 2,
                    "A wrong item can contaminate a whole load of recycling. If you cannot check, put it in the trash - or look it up on minneapolismn.gov first."),
                Q("Which cart does an empty plastic water bottle belong in?",
                    "Recycling", "Organics", "Trash", 0,
                    "Plastic bottles are recyclable. Empty them and put them in the blue cart loose."),
                Q("Where does a greasy pizza box from a delivery go?",
                    "Recycling", "Organics", "Trash", 1,
                    "Delivery pizza boxes are food-soiled paper, which Minneapolis collects in the organics cart."),
                Q("How should you put recyclables into the blue cart?",
                    "Loose, not bagged", "Tied in a plastic bag", "Packed inside a box", 0,
                    "Recyclables go in loose. Bagged recycling is not accepted because plastic bags jam the sorting machines."),
                Q("Which cart does a plastic shopping bag go in?",
                    "Recycling", "Organics", "Trash", 2,
                    "Plastic bags and film are not accepted in the recycling cart. Put them in the trash, or take clean, dry bags to a store drop-off."),
                Q("Which of these items can go in the blue recycling cart?",
                    "Broken ceramic plate", "Milk carton", "Frying pan", 1,
                    "Cartons are recyclable in Minneapolis. Ceramics are trash, and pots and pans are scrap metal that the cart does not accept."),
            };
        }

        static void BuildQuizBoard(Transform parent, Vector3 center, Vector3 viewDir)
        {
            var root = new GameObject("QuizStation").transform;
            root.SetParent(parent, true);

            var frame = Mat("Frame_Dark", new Color(0.12f, 0.12f, 0.13f));
            var wood = Mat("Desk_Wood", new Color(0.72f, 0.56f, 0.38f));
            Vector2 pixels = new Vector2(1200f, 760f);
            Vector2 metres = pixels * PixelSize;

            // Physical board behind the screen, and two legs
            var rotation = Quaternion.LookRotation(Flat(viewDir));
            var back = Box("BoardBack", root, center + rotation * new Vector3(0f, 0f, 0.04f),
                new Vector3(metres.x + 0.1f, metres.y + 0.1f, 0.05f), frame);
            back.transform.rotation = rotation;
            float legHeight = center.y - metres.y / 2f;
            foreach (float side in new[] { -1f, 1f })
            {
                var leg = Box("Leg", root, center + rotation * new Vector3(side * (metres.x / 2f - 0.2f), -metres.y / 2f - legHeight / 2f, 0.04f),
                    new Vector3(0.08f, legHeight, 0.08f), wood);
                leg.transform.rotation = rotation;
            }

            var canvas = WorldCanvas("QuizBoard", root, center, viewDir, pixels);
            var quiz = canvas.gameObject.AddComponent<QuizBoard>();
            quiz.questions = DefaultQuestions();
            UIImage("Background", canvas.transform, Vector2.zero, pixels, BoardColor);

            // Home page
            var home = UIRect("HomePage", canvas.transform, Vector2.zero, pixels).gameObject;
            UIText("Title", home.transform, new Vector2(0f, 230f), new Vector2(1100f, 110f), "<b>Quiz Station</b>", 86f, Color.white);
            UIText("Subtitle", home.transform, new Vector2(0f, 70f), new Vector2(1050f, 160f),
                "7 questions about sorting waste in Minneapolis.\n<size=80%><color=#AFC3DA>Point at a button with the controller ray and pull the trigger.</color></size>",
                42f, Color.white);
            quiz.startButton = UIButton("StartButton", home.transform, new Vector2(0f, -170f), new Vector2(380f, 120f),
                "<b>Start</b>", GreenButton, Color.white, 54f, out _);

            // Question page
            var page = UIRect("QuestionPage", canvas.transform, Vector2.zero, pixels).gameObject;
            quiz.progressText = UIText("Progress", page.transform, new Vector2(-330f, 320f), new Vector2(500f, 60f),
                "Question 1 / 7", 34f, new Color(0.69f, 0.76f, 0.85f), TextAlignmentOptions.Left);
            quiz.questionText = UIText("Question", page.transform, new Vector2(0f, 200f), new Vector2(1110f, 170f),
                "Question", 50f, Color.white, TextAlignmentOptions.Center, autoSize: true);
            UIImage("ExplanationPanel", page.transform, new Vector2(0f, 10f), new Vector2(1110f, 190f), PanelColor);
            quiz.explanationText = UIText("Explanation", page.transform, new Vector2(0f, 10f), new Vector2(1070f, 170f),
                "", 34f, Color.white, TextAlignmentOptions.Left, autoSize: true);

            quiz.optionButtons = new Button[3];
            quiz.optionLabels = new TMP_Text[3];
            for (int i = 0; i < 3; i++)
            {
                quiz.optionButtons[i] = UIButton($"Option{"ABC"[i]}", page.transform, new Vector2(-375f + 375f * i, -195f),
                    new Vector2(350f, 120f), $"{"ABC"[i]}", LightButton, DarkText, 38f, out var label);
                label.enableAutoSizing = true;
                label.fontSizeMin = 20f;
                label.fontSizeMax = 38f;
                quiz.optionLabels[i] = label;
            }
            quiz.nextButton = UIButton("NextButton", page.transform, new Vector2(420f, -320f), new Vector2(300f, 84f),
                "Next  >", BlueButton, Color.white, 38f, out var nextLabel);
            quiz.nextLabel = nextLabel;

            // Results page
            var results = UIRect("ResultsPage", canvas.transform, Vector2.zero, pixels).gameObject;
            quiz.resultsScore = UIText("Score", results.transform, new Vector2(0f, 270f), new Vector2(1100f, 110f),
                "You got 0 / 7", 80f, Color.white);
            UIImage("DetailPanel", results.transform, new Vector2(0f, 20f), new Vector2(1110f, 360f), PanelColor);
            quiz.resultsDetail = UIText("Detail", results.transform, new Vector2(0f, 20f), new Vector2(1070f, 340f),
                "", 34f, Color.white, TextAlignmentOptions.TopLeft, autoSize: true);
            quiz.retryButton = UIButton("RetryButton", results.transform, new Vector2(-210f, -280f), new Vector2(360f, 100f),
                "<b>Try again</b>", GreenButton, Color.white, 44f, out _);
            quiz.homeButton = UIButton("HomeButton", results.transform, new Vector2(210f, -280f), new Vector2(360f, 100f),
                "<b>Home</b>", BlueButton, Color.white, 44f, out _);

            quiz.homePage = home;
            quiz.questionPage = page;
            quiz.resultsPage = results;
            page.SetActive(false);
            results.SetActive(false);

            var audio = canvas.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0.6f;
            quiz.audioSource = audio;
            quiz.lamp = Lamp(root, "QuizLamp", center + rotation * new Vector3(0f, metres.y / 2f + 0.2f, 0.04f), 0.18f);

            EditorUtility.SetDirty(quiz);
        }

        // ------------------------------------------------------------------ scoreboard (Stage 3)

        static void BuildScoreboard(Transform parent, ChallengeGame game, Vector3 center, Vector3 viewDir)
        {
            var frame = Mat("Frame_Dark", new Color(0.12f, 0.12f, 0.13f));
            Vector2 pixels = new Vector2(1100f, 600f);
            Vector2 metres = pixels * PixelSize;
            var rotation = Quaternion.LookRotation(Flat(viewDir));

            var back = Box("ScoreboardBack", parent, center + rotation * new Vector3(0f, 0f, 0.04f),
                new Vector3(metres.x + 0.1f, metres.y + 0.1f, 0.05f), frame);
            back.transform.rotation = rotation;

            var canvas = WorldCanvas("Scoreboard", parent, center, viewDir, pixels);
            UIImage("Background", canvas.transform, Vector2.zero, pixels, BoardColor);

            var playing = UIRect("PlayingView", canvas.transform, Vector2.zero, pixels).gameObject;
            game.scoreText = UIText("Score", playing.transform, new Vector2(0f, 150f), new Vector2(1000f, 200f),
                "Score: 0 / 10", 96f, Color.white);
            game.statusText = UIText("Status", playing.transform, new Vector2(0f, -40f), new Vector2(1040f, 150f),
                "Pick up an item and drop it in the right bin!", 40f, Color.white, TextAlignmentOptions.Center, autoSize: true);
            game.restartButton = UIButton("RestartButton", playing.transform, new Vector2(0f, -220f), new Vector2(340f, 84f),
                "Restart round", BlueButton, Color.white, 36f, out _);

            var results = UIRect("ResultsView", canvas.transform, Vector2.zero, pixels).gameObject;
            game.resultsTitle = UIText("Title", results.transform, new Vector2(0f, 225f), new Vector2(1000f, 110f),
                "Your score: 0 / 10", 76f, Color.white);
            UIImage("ListPanel", results.transform, new Vector2(0f, 10f), new Vector2(1040f, 300f), PanelColor);
            game.resultsList = UIText("List", results.transform, new Vector2(0f, 10f), new Vector2(1000f, 280f),
                "", 30f, Color.white, TextAlignmentOptions.TopLeft, autoSize: true);
            game.playAgainButton = UIButton("PlayAgainButton", results.transform, new Vector2(0f, -220f), new Vector2(380f, 100f),
                "<b>Play again</b>", GreenButton, Color.white, 46f, out _);

            game.playingView = playing;
            game.resultsView = results;
            results.SetActive(false);

            float side = metres.x / 2f + 0.25f;
            game.statusLights = new[]
            {
                Lamp(parent, "StatusLampLeft", center + rotation * new Vector3(-side, 0.2f, 0f), 0.25f),
                Lamp(parent, "StatusLampRight", center + rotation * new Vector3(side, 0.2f, 0f), 0.25f)
            };

            var audio = canvas.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0f;
            game.audioSource = audio;

            EditorUtility.SetDirty(game);
        }

        // ------------------------------------------------------------------ blackboard (Stage 1)

        static List<string> BlackboardPages()
        {
            const string blue = "<color=#8FC1FF>", green = "<color=#93E39B>", grey = "<color=#D5D5D5>", end = "</color>";
            return new List<string>
            {
                "<size=125%><b>Welcome to EcoSort VR!</b></size>\n\n" +
                "Here you will learn how to sort waste the Minneapolis way, one step at a time:\n\n" +
                "<b>Stage 1 - Classroom</b> (you are here): why sorting matters and what goes in each of the three carts.\n" +
                "<b>Stage 2 - Exhibition Hall</b>: look at 30 everyday items up close, then test yourself at the Quiz Station.\n" +
                "<b>Stage 3 - Sorting Challenge</b>: sort 10 random items into the right bins and get your score.\n\n" +
                "<size=85%>Use the buttons below to turn the page. The video on the right sums it all up.</size>",

                "<size=125%><b>Why sort our waste?</b></size>\n\n" +
                "<b>Protect the climate.</b> Food that rots in a landfill gives off methane, a powerful greenhouse gas. " +
                "Food is about a quarter of what U.S. landfills receive (U.S. EPA).\n\n" +
                "<b>Save resources.</b> Recycling turns bottles, cans and paper into new products, saving raw materials, water and energy. " +
                "Composting turns food scraps into rich soil.\n\n" +
                "<b>Less trash.</b> In a Minneapolis waste study, about 1 in 4 pounds of trash was food or compostable paper. " +
                "Hennepin County aims to recycle or compost 75% of its waste by 2030.\n\n" +
                "<b>Clean sorting matters.</b> One wrong item can spoil a whole load of recycling.",

                "<size=125%><b>Sorting Waste in Minneapolis</b></size>\n" +
                "Minneapolis homes sort waste into <b>three carts</b>:\n\n" +
                blue + "<b>BLUE - Recycling</b>" + end + ": clean bottles, cans, glass jars, cartons, paper and flattened cardboard. " +
                "Put items in loose, never in a plastic bag.\n\n" +
                green + "<b>GREEN - Organics</b>" + end + ": all food scraps (even meat and bones), food-soiled paper such as delivery pizza boxes, " +
                "napkins and tissues, and wooden chopsticks.\n\n" +
                grey + "<b>TRASH</b>" + end + ": plastic bags, foam (Styrofoam), plastic-lined paper cups, ceramics and kitchenware, " +
                "and anything you are not sure about.\n\n" +
                "Not sure? Check minneapolismn.gov",

                "<size=125%><b>Tricky items and tips</b></size>\n\n" +
                "- Empty and rinse bottles, cans and jars before recycling them.\n" +
                "- Recycling goes in " + blue + "loose" + end + ": bagged recycling is not accepted.\n" +
                "- " + green + "Delivery pizza boxes, napkins and tissues" + end + " are food-soiled paper: Organics.\n" +
                "- " + grey + "Plastic bags and film" + end + ": Trash, or a store drop-off if clean and dry.\n" +
                "- " + grey + "Foam, paper coffee cups, ceramics and broken dishes" + end + ": Trash.\n" +
                "- Pots, pans and knives: donate them, or take metal to a scrap-metal drop-off.\n" +
                "- When you are not sure, look it up or put it in the trash, so the recycling stays clean.",

                "<size=140%><b>You are ready!</b></size>\n\n" +
                "Now you know why sorting matters and what goes in the " + blue + "blue" + end + ", " + green + "green" + end +
                " and " + grey + "trash" + end + " carts.\n\n" +
                "Walk through the <color=#7CFF8C><b>green gate</b></color> on your right to the <b>Exhibition Hall</b> " +
                "and see which cart common items belong in!"
            };
        }

        static void BuildPagedBlackboard(Transform parent, Vector3 center, Vector3 viewDir)
        {
            Vector2 pixels = new Vector2(2500f, 1100f);
            var canvas = WorldCanvas("BlackboardBoard", parent, center, viewDir, pixels);
            var board = canvas.gameObject.AddComponent<PagedBoard>();
            board.pages = BlackboardPages();

            board.pageText = UIText("PageText", canvas.transform, new Vector2(0f, 70f), new Vector2(2380f, 900f),
                board.pages[0], 66f, Color.white, TextAlignmentOptions.TopLeft, autoSize: true);

            var chalk = new Color(0.86f, 0.9f, 0.86f);
            board.previousButton = UIButton("PreviousButton", canvas.transform, new Vector2(-980f, -470f), new Vector2(420f, 110f),
                "<b>Previous</b>", chalk, DarkText, 50f, out _);
            board.nextButton = UIButton("NextButton", canvas.transform, new Vector2(980f, -470f), new Vector2(420f, 110f),
                "<b>Next</b>", GreenButton, Color.white, 50f, out _);
            foreach (var b in new[] { board.previousButton, board.nextButton })
            {
                var colors = b.colors;
                colors.disabledColor = new Color(1f, 1f, 1f, 0.25f); // faded on the first / last page
                b.colors = colors;
            }
            board.pageNumber = UIText("PageNumber", canvas.transform, new Vector2(0f, -470f), new Vector2(400f, 100f),
                "1 / 5", 48f, new Color(0.8f, 0.85f, 0.8f));

            var audio = canvas.gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            audio.spatialBlend = 0.6f;
            board.audioSource = audio;
            EditorUtility.SetDirty(board);
        }

        // ------------------------------------------------------------------ video controls (Stage 1)

        static void BuildVideoControls(Transform parent, UnityEngine.Video.VideoPlayer video, Vector3 screenCenter, Vector2 screenSize)
        {
            Vector2 pixels = new Vector2(screenSize.x / PixelSize, 130f);
            Vector3 barCenter = screenCenter + new Vector3(0f, -screenSize.y / 2f - 0.2f, 0f);
            var canvas = WorldCanvas("VideoControls", parent, barCenter, Vector3.forward, pixels);
            UIImage("Background", canvas.transform, Vector2.zero, pixels, BoardColor);

            var controls = canvas.gameObject.AddComponent<VideoControls>();
            controls.player = video;
            float left = -pixels.x / 2f;

            controls.playPauseButton = UIButton("PlayPauseButton", canvas.transform, new Vector2(left + 100f, 0f), new Vector2(170f, 96f),
                "<b>Play</b>", GreenButton, Color.white, 40f, out var playLabel);
            controls.playPauseLabel = playLabel;
            controls.restartButton = UIButton("RestartButton", canvas.transform, new Vector2(left + 285f, 0f), new Vector2(180f, 96f),
                "Restart", BlueButton, Color.white, 36f, out _);

            float sliderWidth = pixels.x - 400f - 260f - 40f;
            controls.progress = UISlider("Progress", canvas.transform, new Vector2(left + 400f + sliderWidth / 2f, 0f), new Vector2(sliderWidth, 36f));
            controls.timeText = UIText("Time", canvas.transform, new Vector2(pixels.x / 2f - 135f, 0f), new Vector2(250f, 90f),
                "0:00 / 0:00", 34f, Color.white);

            // Placeholder on the screen until a clip is assigned
            var message = Text("NoVideoMessage", parent, screenCenter + new Vector3(0f, 0f, -0.01f), Quaternion.identity,
                new Vector2(screenSize.x - 0.2f, screenSize.y - 0.2f),
                "<b>Video coming soon</b>\n<size=60%>How to sort your waste in Minneapolis</size>", Color.white, 1.2f);
            controls.noVideoMessage = message.gameObject;
            EditorUtility.SetDirty(controls);
        }

        static Slider UISlider(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var root = UIRect(name, parent, position, size);
            var slider = root.gameObject.AddComponent<Slider>();
            root.gameObject.AddComponent<SliderDragState>();

            UIImage("Background", root, Vector2.zero, size, new Color(0.35f, 0.38f, 0.45f));

            var fillArea = UIRect("Fill Area", root, Vector2.zero, size);
            var fill = UIImage("Fill", fillArea, Vector2.zero, Vector2.zero, new Color(0.3f, 0.75f, 0.45f));
            fill.rectTransform.anchorMin = new Vector2(0f, 0f);
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            fill.raycastTarget = false;

            var handleArea = UIRect("Handle Slide Area", root, Vector2.zero, new Vector2(size.x - 30f, size.y));
            var handle = UIImage("Handle", handleArea, Vector2.zero, new Vector2(40f, 40f), Color.white);
            handle.rectTransform.anchorMin = new Vector2(0f, 0f);
            handle.rectTransform.anchorMax = new Vector2(0f, 1f);
            handle.rectTransform.sizeDelta = new Vector2(40f, 30f);

            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = 0f;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            return slider;
        }

        // ------------------------------------------------------------------ UI helpers

        static Canvas WorldCanvas(string name, Transform parent, Vector3 center, Vector3 viewDir, Vector2 pixels)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(center, Quaternion.LookRotation(Flat(viewDir)));

            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)go.transform;
            rect.sizeDelta = pixels;
            rect.localScale = Vector3.one * PixelSize;

            go.AddComponent<CanvasScaler>().dynamicPixelsPerUnit = 2f;
            go.AddComponent<GraphicRaycaster>();                    // mouse clicks in the Game view
            AddXriComponent(go, "TrackedDeviceGraphicRaycaster");   // controller rays
            go.AddComponent<WorldCanvasCamera>();
            return canvas;
        }

        static RectTransform UIRect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        static Sprite roundedSprite;

        static Image UIImage(string name, Transform parent, Vector2 position, Vector2 size, Color color, bool rounded = true)
        {
            var image = UIRect(name, parent, position, size).gameObject.AddComponent<Image>();
            image.color = color;
            if (rounded)
            {
                if (roundedSprite == null) roundedSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
                if (roundedSprite != null)
                {
                    image.sprite = roundedSprite;
                    image.type = Image.Type.Sliced;
                }
            }
            return image;
        }

        static TextMeshProUGUI UIText(string name, Transform parent, Vector2 position, Vector2 size, string text,
            float fontSize, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.Center, bool autoSize = false)
        {
            var tmp = UIRect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.alignment = alignment;
            tmp.raycastTarget = false;
            if (autoSize)
            {
                tmp.enableAutoSizing = true;
                tmp.fontSizeMin = fontSize * 0.5f;
                tmp.fontSizeMax = fontSize;
            }
            return tmp;
        }

        static Button UIButton(string name, Transform parent, Vector2 position, Vector2 size, string label,
            Color background, Color textColor, float fontSize, out TextMeshProUGUI labelText)
        {
            var image = UIImage(name, parent, position, size, background);
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };

            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(0.82f, 0.9f, 1f);
            colors.pressedColor = new Color(0.65f, 0.75f, 0.85f);
            colors.selectedColor = Color.white;
            colors.disabledColor = Color.white; // answered options keep their green/red colour
            colors.colorMultiplier = 1f;
            button.colors = colors;

            labelText = UIText("Label", image.transform, Vector2.zero, size - new Vector2(24f, 12f), label, fontSize, textColor);
            return button;
        }
    }
}
