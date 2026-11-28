using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    public sealed partial class WordGame
    {
        private TrailCrossword crossword;
        private Button[] crosswordCells;
        private int crosswordSelection;
        private Label crosswordFeedback;
        private char[] guesses;

        private void ShowCrossword()
        {
            profile.crosswordLevel = Mathf.Clamp(profile.crosswordLevel, 0, TrailCrossword.Levels.Length - 1);
            if (profile.crosswordCleared && profile.crosswordLevel + 1 < TrailCrossword.Levels.Length)
            {
                profile.crosswordLevel++;
                profile.crossword = "";
                profile.crosswordCleared = false;
                Save();
            }
            crossword = TrailCrossword.Levels[profile.crosswordLevel];
            guesses = new char[crossword.Grid.Length];
            crosswordCells = new Button[guesses.Length];
            if (profile.crossword?.Length == guesses.Length)
                profile.crossword.CopyTo(0, guesses, 0, guesses.Length);

            crosswordSelection = Array.FindIndex(crossword.Grid.ToCharArray(), character => character != '.');
            Action autoWin = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TestMode && !profile.crosswordCleared)
                autoWin = () =>
                {
                    crossword.Grid.CopyTo(0, guesses, 0, guesses.Length);
                    profile.crossword = new string(guesses);
                    CheckCrossword();
                };
#endif
            var page = Page("", autoWin: autoWin);
            page.AddToClassList("crossword-content");
            Text(page, "cross-heading", L($"Mini crossword · Level {profile.crosswordLevel + 1}", $"Ô chữ mini · Màn {profile.crosswordLevel + 1}"));
            var grid = Add<VisualElement>(page, "cross-grid");
            EventCallback<GeometryChangedEvent> resize = _ => ResizeCrossword(grid);
            screenView.RegisterCallback(resize);
            grid.RegisterCallback<DetachFromPanelEvent>(_ => screenView.UnregisterCallback(resize));
            ResizeCrossword(grid);
            for (int i = 0; i < crossword.Grid.Length; i++)
            {
                int cell = i;
                if (i % crossword.Columns == 0) Add<VisualElement>(grid, "cross-row");
                var row = grid[grid.childCount - 1];
                if (crossword.Grid[i] == '.')
                {
                    Add<VisualElement>(row, "cross-block");
                    continue;
                }
                crosswordCells[i] = ActionButton(row, "cross-cell", "", () =>
                {
                    crosswordSelection = cell;
                    RefreshCrossword();
                });
            }

            Entry(page, L("Across", "Hàng ngang"), L(crossword.Across, crossword.AcrossVi));
            Entry(page, L("Down", "Hàng dọc"), L(crossword.Down, crossword.DownVi));
            crosswordFeedback = Text(page, "body", L("Tap a square and choose a letter.", "Chạm ô rồi chọn một chữ cái."));
            foreach (string letters in new[] { "QWERTYUIOP", "ASDFGHJKL", "ZXCVBNM" })
            {
                var keys = Add<VisualElement>(page, "key-row");
                foreach (char letter in letters)
                    ActionButton(keys, "cross-key", letter.ToString(), () => WriteCrossword(letter));
            }
            var actions = Add<VisualElement>(page, "board-controls");
            IconButton(actions, "compact", TrailIcon.Erase, L("Erase", "Xoá"), () => WriteCrossword('\0'));
            IconButton(actions, "compact", TrailIcon.Hint, L($"Hint · {HintPrice} coins", $"Gợi ý · {HintPrice} xu"), () =>
            {
                if (profile.crosswordCleared) return;
                if (profile.coins < HintPrice)
                {
                    crosswordFeedback.text = L($"You need {HintPrice} coins.", $"Bạn cần {HintPrice} xu.");
                    return;
                }
                if (guesses[crosswordSelection] == crossword.Grid[crosswordSelection]) return;
                profile.coins -= HintPrice;
                WriteCrossword(crossword.Grid[crosswordSelection]);
            }, HintPrice.ToString(), true);
            IconButton(actions, "compact", TrailIcon.Check, L("Check answer", "Kiểm tra đáp án"), CheckCrossword);
            RefreshCrossword();
        }

        private void ResizeCrossword(VisualElement grid)
        {
            float size = PlayGridSize(.32f);
            if (!float.IsFinite(size) || size <= 0) return;
            float cell = size / Mathf.Max(crossword.Columns, crossword.Rows);
            grid.style.width = cell * crossword.Columns;
            grid.style.height = cell * crossword.Rows;
        }

        private void RefreshCrossword()
        {
            for (int i = 0; i < crossword.Grid.Length; i++)
            {
                if (crossword.Grid[i] == '.') continue;
                var cell = crosswordCells[i];
                cell.EnableInClassList("cross-selected", i == crosswordSelection);
                string number = crossword.Numbers[i] > 0 ? crossword.Numbers[i].ToString() : "";
                cell.text = guesses[i] == '\0' ? number : guesses[i].ToString();
                cell.EnableInClassList("cross-empty", guesses[i] == '\0');
            }

            if (profile.crosswordCleared)
                crosswordFeedback.text = L("Crossword complete!", "Đã giải xong ô chữ!");
        }

        private void WriteCrossword(char letter)
        {
            if (profile.crosswordCleared) return;
            guesses[crosswordSelection] = letter;
            profile.crossword = new string(guesses);
            if (letter != '\0')
            {
                int next = crosswordSelection;
                do { next = (next + 1) % crossword.Grid.Length; }
                while (crossword.Grid[next] == '.');
                crosswordSelection = next;
            }
            RefreshCrossword();
            Save();
        }

        private void CheckCrossword()
        {
            for (int i = 0; i < crossword.Grid.Length; i++)
            {
                if (crossword.Grid[i] == '.' || crossword.Grid[i] == guesses[i]) continue;
                crosswordSelection = i;
                crosswordFeedback.text = L("There are missing or incorrect letters.", "Còn ô trống hoặc chữ cái chưa đúng.");
                RefreshCrossword();
                return;
            }

            if (profile.crosswordCleared) return;
            int reward = profile.crosswordLevel == 0 ? 15 : 0;
            profile.crosswordCleared = true;
            profile.coins += reward;
            if (reward > 0) profile.medals++;
            RecordPuzzleClear();
            Save();
            RefreshCrossword();
            var autoWin = screenView.Q<Button>(className: "auto-win");
            if (autoWin != null) autoWin.style.display = DisplayStyle.None;
            StartCoroutine(PlayCompletion(crosswordFeedback, won: true, showResult: () =>
            {
                var card = OpenModal(L("Crossword complete!", "Đã giải xong ô chữ!"),
                    dismissible: false, fitContent: true, cardStyle: "win-popup");
                if (reward > 0)
                {
                    CoinBadge(card, $"+{reward}");
                    trailAudio.PlayCoins();
                }
                if (profile.crosswordLevel + 1 < TrailCrossword.Levels.Length)
                    PlayButton(card, L("Next level", "Màn tiếp theo"), ShowCrossword, $"Level {profile.crosswordLevel + 2}");
                string next = L("Continue", "Tiếp tục");
                IconButton(card, "primary", TrailIcon.Next, next, ReturnFromGameplay, next);
            }));
        }
    }

    internal sealed class TrailArt : VisualElement
    {
        private readonly int index;
        private readonly Color tint;

        internal TrailArt(int index, bool icon = false, Color? tint = null)
        {
            this.index = index;
            this.tint = tint ?? new Color(.25f, .41f, .33f);
            AddToClassList(icon ? "trail-icon" : "trail-art");
            pickingMode = PickingMode.Ignore;
            if (icon)
            {
                generateVisualContent += DrawIcon;
                return;
            }

            string artwork = TrailCampaign.Regions[index].artwork;
            var texture = Resources.Load<Texture2D>($"Destinations/{artwork}");
            if (texture != null)
                style.backgroundImage = new StyleBackground(texture);
            else
                generateVisualContent += DrawLandscape;
        }

        private void DrawLandscape(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            float w = contentRect.width, h = contentRect.height;
            Color sky = index switch { 1 => new(.94f, .74f, .67f), 2 => new(.70f, .81f, .89f), _ => new(.74f, .86f, .77f) };
            Color far = index switch { 1 => new(.53f, .40f, .48f), 2 => new(.45f, .59f, .72f), _ => new(.43f, .62f, .49f) };
            Color near = index switch { 1 => new(.36f, .29f, .38f), 2 => new(.23f, .41f, .51f), _ => new(.26f, .44f, .36f) };
            Fill(painter, sky, new(0, 0), new(w, 0), new(w, h), new(0, h));
            Circle(painter, new(w * .69f, h * .31f), h * .14f, new Color(.99f, .90f, .69f));
            Fill(painter, far, new(0, h * .63f), new(w * .18f, h * .28f), new(w * .41f, h * .68f),
                new(w * .72f, h * .38f), new(w, h * .69f), new(w, h), new(0, h));
            Fill(painter, near, new(0, h * .79f), new(w * .18f, h * .63f), new(w * .39f, h * .79f),
                new(w * .65f, h * .67f), new(w, h * .81f), new(w, h), new(0, h));
            Fill(painter, new Color(.93f, .85f, .66f, .38f), new(w * .55f, h * .72f), new(w * .59f, h * .73f),
                new(w * .48f, h * .84f), new(w * .68f, h), new(w * .53f, h), new(w * .38f, h * .85f));
        }

        private void DrawIcon(MeshGenerationContext context)
        {
            var p = context.painter2D;
            var c = contentRect.center;
            float r = Mathf.Min(contentRect.width, contentRect.height) * .29f;
            if (r <= 0) return;
            switch (index)
            {
                case 0:
                    Circle(p, c, r * .55f, tint);
                    p.BeginPath();
                    p.strokeColor = tint;
                    p.lineWidth = 1.6f;
                    p.lineCap = LineCap.Round;
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * Mathf.PI / 4;
                        var ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        p.MoveTo(c + ray * (r * .74f));
                        p.LineTo(c + ray * (r * 1.16f));
                    }
                    p.Stroke();
                    break;
                case 1:
                    p.BeginPath();
                    p.fillColor = tint;
                    p.MoveTo(c + new Vector2(r * .35f, -r));
                    p.BezierCurveTo(c + new Vector2(-r * .85f, -r * 1.16f), c + new Vector2(-r * 1.38f, r * .14f), c + new Vector2(-r * .79f, r * .65f));
                    p.BezierCurveTo(c + new Vector2(-r * .07f, r * 1.33f), c + new Vector2(r * .92f, r * .87f), c + new Vector2(r, r * .20f));
                    p.BezierCurveTo(c + new Vector2(r * .19f, r * .83f), c + new Vector2(-r * .60f, -r * .21f), c + new Vector2(r * .35f, -r));
                    p.ClosePath();
                    p.Fill();
                    break;
                case 2:
                    var star = new Vector2[10];
                    for (int i = 0; i < star.Length; i++)
                    {
                        float angle = i * Mathf.PI / 5 - Mathf.PI / 2;
                        star[i] = c + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (r * (i % 2 == 0 ? 1.1f : .48f));
                    }
                    Fill(p, tint, star);
                    break;
                default:
                    Circle(p, c + new Vector2(-r * .59f, r * .15f), r * .46f, tint);
                    Circle(p, c + new Vector2(r * .53f, r * .15f), r * .49f, tint);
                    Circle(p, c + new Vector2(-r * .03f, -r * .22f), r * .63f, tint);
                    Fill(p, tint, c + new Vector2(-r * .59f, 0), c + new Vector2(r * .53f, 0),
                        c + new Vector2(r * .53f, r * .6f), c + new Vector2(-r * .59f, r * .6f));
                    break;
            }
        }

        private static void Circle(Painter2D p, Vector2 c, float radius, Color fill)
        {
            p.BeginPath();
            p.fillColor = fill;
            p.Arc(c, radius, 0, 360);
            p.Fill();
        }

        private static void Fill(Painter2D p, Color fill, params Vector2[] points)
        {
            p.BeginPath();
            p.fillColor = fill;
            p.MoveTo(points[0]);
            for (int i = 1; i < points.Length; i++) p.LineTo(points[i]);
            p.ClosePath();
            p.Fill();
        }
    }
}
