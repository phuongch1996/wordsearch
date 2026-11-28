using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    [RequireComponent(typeof(UIDocument))]
    public sealed partial class WordGame : MonoBehaviour
    {
        private static readonly Color[] WordColors =
        {
            new(.71f, .87f, .65f), new(.99f, .81f, .57f), new(.78f, .85f, .98f),
            new(.95f, .75f, .79f), new(.85f, .80f, .97f), new(.67f, .88f, .86f),
            new(.97f, .90f, .62f), new(.89f, .79f, .67f), new(.93f, .73f, .61f),
            new(.76f, .80f, .89f), new(.85f, .89f, .64f), new(.90f, .79f, .89f)
        };
        private static readonly Color SelectionColor = new(.62f, .82f, .62f);
        private static readonly Color HintColor = new(.91f, .69f, .37f);
        private const int HintPrice = 100, BurstPrice = 200, WindPrice = 250;
        private const int RotateLevel = 2, HintLevel = 4, BurstLevel = 6, WindLevel = 8;
        private const int DailyRewardsClearLevel = 5, ChallengeClearLevel = 24;
        private const float BannerHeightFraction = .11f;
        private const float GridHeightFraction = .50f;
        private const float WordGridHeightFraction = .60f;
        private const float MaxGridWidth = 470f;
        private const float GridSidePadding = 20f;
        private const float WordGridSidePadding = 12f;

        private TrailProfile profile;
        private TrailRun progress;
        private TrailMode mode;
        private int runDate;
        private Puzzle puzzle;
        private VisualElement root, screenContent, screenView, bannerSpace, destinationBackground, boardSlot, board, targets, meterFill;
        private Label feedback, timer;
        private IVisualElementScheduledItem hideFeedback;
        private TrailIconButton hintButton, burstButton, windButton, walletButton, settingsButton;
        private Label[] tiles;
        private bool[] found;
        private int activePointer = -1;
        private Vector2Int start, end;
        private bool validEnd;
        private string saveKey = TrailProfile.Key;
        private TrailAudio trailAudio;
        private TrailAds trailAds;
        private bool waitingForAppOpen, startupScreenReady;

        private static int Today => TrailContent.DateId(DateTime.Today);
        private bool Complete => progress != null && progress.finished;
        private bool Timed => mode is TrailMode.Race or TrailMode.Duel or TrailMode.Dash;
        private bool CanRotate => mode != TrailMode.Campaign || progress.level + 1 >= RotateLevel;
        private bool BoosterUnlocked(int level) => mode != TrailMode.Campaign || progress.level + 1 >= level;
        private bool StreakUnlocked => ClearedCampaignLevel(DailyRewardsClearLevel) || profile.lastPuzzleClear != 0;
        private bool WisdomUnlocked => ClearedCampaignLevel(DailyRewardsClearLevel) || profile.lastWisdomClaim != 0;
        private bool ChallengeUnlocked => ClearedCampaignLevel(ChallengeClearLevel) ||
            profile.dailyClears.Count > 0 || profile.dailyDate != 0;
        private bool ClearedCampaignLevel(int level) => profile.completedCampaignLevels.Contains(level - 1);
        private int NextWord => Array.IndexOf(found, false);
        private string L(string english, string vietnamese) => profile.vietnamese ? vietnamese : english;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void SetFrameRateLimit()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }

        private void Start()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.AddToClassList("game-root");
            root.styleSheets.Add(Resources.Load<StyleSheet>("WordTrail"));
            screenContent = Add<VisualElement>(root, "screen-content");
            screenView = Add<VisualElement>(screenContent, "screen-view");
            bannerSpace = Add<VisualElement>(root, "banner-space");
            bannerSpace.pickingMode = PickingMode.Ignore;
            root.RegisterCallback<GeometryChangedEvent>(_ => ApplySafeArea());
            bool firstLaunch = !TrailProfile.HasSavedProfile(saveKey);
            profile = TrailProfile.Read(saveKey);
            StartCoroutine(LoadStartScreen(firstLaunch));
        }

        private IEnumerator LoadStartScreen(bool firstLaunch)
        {
            screenContent.SetEnabled(false);
            var loading = Add<VisualElement>(root, "startup-loading");
            var art = new TrailArt(ChooseLoadingRegion());
            art.AddToClassList("startup-loading-art");
            loading.Add(art);
            var wordmark = Add<VisualElement>(loading, "startup-loading-wordmark");
            var mark = Add<VisualElement>(wordmark, "startup-loading-mark");
            mark.Add(new TrailGlyph(TrailIcon.Map, new Color(.88f, .94f, .76f)));
            Text(wordmark, "startup-loading-title", "WORD SEARCH");
            var subtitle = Add<VisualElement>(wordmark, "startup-loading-subtitle");
            Add<VisualElement>(subtitle, "startup-loading-rule");
            Text(subtitle, "startup-loading-vista", "VISTA");
            Add<VisualElement>(subtitle, "startup-loading-rule");
            var footer = Add<VisualElement>(loading, "startup-loading-footer");
            Text(footer, "startup-loading-label", "Loading");
            var track = Add<VisualElement>(footer, "startup-loading-track");
            var fill = Add<VisualElement>(track, "startup-loading-fill");
            float progress = 12f;
            fill.style.width = Length.Percent(progress);
            yield return null;

            if (FindAnyObjectByType<AudioListener>() == null) gameObject.AddComponent<AudioListener>();
            trailAudio = gameObject.AddComponent<TrailAudio>();
            trailAudio.Configure(profile.music, profile.sounds);
            trailAds = gameObject.AddComponent<TrailAds>();
            progress = 45f;
            fill.style.width = Length.Percent(progress);
            yield return trailAds.CheckStartupPrivacy();

            CreateNavigation();
            if (firstLaunch) StartRun(TrailMode.Campaign);
            else ShowHome();
            startupScreenReady = true;
            trailAds.Begin(() => profile.campaign.level + 1, () => profile.noAds,
                waiting => waitingForAppOpen = waiting, allowColdOpen: !firstLaunch);

            do
            {
                float target = waitingForAppOpen ? 92f : 100f;
                progress = Mathf.MoveTowards(progress, target, Mathf.Min(Time.unscaledDeltaTime, .05f) * 180f);
                fill.style.width = Length.Percent(progress);
                yield return null;
            } while (progress < 100f || waitingForAppOpen);

            loading.RemoveFromHierarchy();
            screenContent.SetEnabled(true);
            trailAds.FinishStartup();
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            LoadPurchases(false);
#endif
        }

        private int ChooseLoadingRegion()
        {
            string key = saveKey + ".loading-region";
            int previous = PlayerPrefs.GetInt(key, -1);
            int count = TrailCampaign.Regions.Length;
            bool skipPrevious = previous >= 0 && previous < count && count > 1;
            int region = UnityEngine.Random.Range(0, skipPrevious ? count - 1 : count);
            if (skipPrevious && region >= previous) region++;
            PlayerPrefs.SetInt(key, region);
            PlayerPrefs.Save();
            return region;
        }

        private void Update()
        {
            if (!Timed || board == null || Complete || modal != null || screenMotion != null || trailAds.IsShowingFullScreen) return;
            int previousSecond = Mathf.FloorToInt(progress.seconds);
            progress.seconds += Time.unscaledDeltaTime;
            if (Mathf.FloorToInt(progress.seconds) != previousSecond)
                timer.text = TimerLabel();
        }

        private void OnApplicationPause(bool pause)
        {
            if (pause && startupScreenReady) Save();
        }

        private void OnApplicationQuit()
        {
            if (startupScreenReady) Save();
        }

        private static T Add<T>(VisualElement parent, string className) where T : VisualElement, new()
        {
            var child = new T();
            child.AddToClassList(className);
            parent.Add(child);
            return child;
        }

        private static Label Text(VisualElement parent, string style, string value)
        {
            var label = Add<Label>(parent, style);
            label.text = value;
            return label;
        }

        private Button ActionButton(VisualElement parent, string style, string label, Action action)
        {
            var button = new Button(WithButtonSound(action)) { text = label };
            button.AddToClassList(style);
            parent.Add(button);
            return button;
        }

        private TrailIconButton IconButton(VisualElement parent, string style, TrailIcon symbol, string description,
            Action action, string value = "", bool hasPrice = false)
        {
            var button = new TrailIconButton(WithButtonSound(action), symbol, description,
                style is "primary" or "boost" or "compact-active", boostLayout: style == "boost");
            button.AddToClassList(style);
            button.SetValue(value, hasPrice);
            parent.Add(button);
            return button;
        }

        private Action WithButtonSound(Action action) => () =>
        {
            trailAudio.PlayClick();
            action();
        };

        private void Save()
        {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TestMode) return;
#endif
            profile.Save(saveKey);
        }

        private void ApplySafeArea()
        {
            Rect safe = Screen.safeArea;
            float scale = root.layout.width / Screen.width;
            if (!float.IsFinite(scale) || scale <= 0) return;
            float bottomInset = safe.yMin * scale;
            root.style.paddingTop = (Screen.height - safe.yMax) * scale;
            root.style.paddingBottom = bottomInset;
            root.style.paddingLeft = safe.xMin * scale;
            root.style.paddingRight = (Screen.width - safe.xMax) * scale;
            if (float.IsFinite(root.layout.height))
                bannerSpace.style.height = Mathf.Max(0, root.layout.height * BannerHeightFraction - bottomInset);
        }

        private void StartRun(TrailMode requested, bool resumeResult = true)
        {
            if (requested == TrailMode.Daily && !ChallengeUnlocked)
            {
                ShowDaily();
                return;
            }
            mode = requested;
            runDate = Today;
            if (mode == TrailMode.Campaign)
                progress = profile.campaign;
            else if (mode == TrailMode.Daily)
            {
                if (profile.dailyDate != runDate)
                {
                    profile.dailyDate = runDate;
                    profile.daily = new TrailRun { contentVersion = TrailContent.CurrentDailyContent };
                }
                progress = profile.daily;
            }
            else
            {
                int index = (int)mode - 2;
                var saved = profile.activities[index] ??= new TrailRun();
                if (mode == TrailMode.Dash && saved.level != runDate)
                {
                    profile.activities[index] = new TrailRun { level = runDate, contentVersion = TrailContent.CurrentDailyContent };
                }
                else if (mode != TrailMode.Dash && !resumeResult && saved.finished && saved.rewarded && saved.level + 1 < TrailContent.SideLevelCount)
                    profile.activities[index] = new TrailRun { level = saved.level + 1 };
                progress = profile.activities[index];
                if (mode != TrailMode.Dash)
                    progress.level = Mathf.Clamp(progress.level, 0, TrailContent.SideLevelCount - 1);
            }

            puzzle = TrailContent.MakePuzzle(mode, progress.level, runDate, progress.contentVersion);
            RestoreRun();
            ShowBoard();
            if (progress.solutions.Count == puzzle.Words.Length) Finish();
            Save();
            trailAds.AtTransition();
        }

        private void RestoreRun()
        {
            found = new bool[puzzle.Words.Length];
            var valid = new List<TrailSolution>();
            foreach (var solution in progress.solutions ?? new List<TrailSolution>())
            {
                int word = solution.word;
                if (word < 0 || word >= found.Length || found[word] ||
                    (mode == TrailMode.Sequence && word != valid.Count) ||
                    puzzle.Match(solution.start, solution.end) != word) continue;
                found[word] = true;
                valid.Add(solution);
            }

            progress.solutions = valid;
            progress.bonuses ??= new List<string>();
            if (progress.hintWord >= 0 && progress.hintWord < found.Length)
                progress.hintMask |= 1 << progress.hintWord;
            progress.hintWord = -1;
            progress.hintMask &= (1 << found.Length) - 1;
            for (int i = 0; i < found.Length; i++)
                if (found[i]) progress.hintMask &= ~(1 << i);
            progress.finished = found.Length == valid.Count;
        }

        private void ShowBoard()
        {
            EnterGameplay();
            var shell = Add<VisualElement>(screenView, "shell");
            shell.AddToClassList("play-shell");
            shell.EnableInClassList("large-puzzle", puzzle.Size >= 11);
            if (mode == TrailMode.Campaign)
            {
                ShowDestinationBackground(TrailCampaign.RegionIndex(progress.level));
                shell.AddToClassList("play-shell-scenic");
            }
            var top = Add<VisualElement>(shell, "header");
            Action autoWin = null;
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (TestMode && !Complete) autoWin = AutoWin;
#endif
            var startSlot = Add<VisualElement>(top, "gameplay-header-side");
            var backActions = AddGameplayBackButtons(startSlot, autoWin);
            var levelLabel = Text(top, "level", !TrailContent.IsDaily(mode) ? L($"Level {progress.level + 1}", $"Màn {progress.level + 1}") : ModeName(mode));
            var endSlot = Add<VisualElement>(top, "gameplay-header-side");
            endSlot.AddToClassList("gameplay-header-end");
            var headerOptions = Add<VisualElement>(endSlot, "gameplay-header-actions");
            walletButton = ShopButton(headerOptions, RefreshBoard);
            settingsButton = IconButton(headerOptions, "compact", TrailIcon.Settings, L("Settings", "Cài đặt"), () => ShowSettings());
            EventCallback<GeometryChangedEvent> fitLevelLabel = _ =>
            {
                float sideWidth = Mathf.Max(backActions.layout.width, headerOptions.layout.width);
                float available = top.layout.width - 2f * sideWidth - 6f;
                if (!float.IsFinite(available)) return;
                bool stacked = available < 64f;
                if (stacked != top.ClassListContains("gameplay-header-stacked"))
                {
                    top.EnableInClassList("gameplay-header-stacked", stacked);
                    if (stacked) levelLabel.BringToFront();
                    else top.Insert(1, levelLabel);
                }
                levelLabel.style.maxWidth = stacked ? top.layout.width : Mathf.Min(available, top.layout.width / 3f);
            };
            top.RegisterCallback(fitLevelLabel);
            backActions.RegisterCallback(fitLevelLabel);
            headerOptions.RegisterCallback(fitLevelLabel);
            var meter = Add<VisualElement>(shell, "meter");
            meterFill = Add<VisualElement>(meter, "meter-fill");

            var puzzleCard = Add<VisualElement>(shell, "puzzle-card");
            Text(puzzleCard, "theme", PuzzleTitle());
            var clueArea = Add<VisualElement>(puzzleCard, "puzzle-clues");
            if (Timed) timer = Text(clueArea, "timer", TimerLabel());
            targets = Add<VisualElement>(clueArea, "targets");

            boardSlot = Add<VisualElement>(shell, "board-slot");
            board = Add<VisualElement>(boardSlot, "board");
            board.generateVisualContent += DrawHighlights;
            board.RegisterCallback<PointerDownEvent>(Begin);
            board.RegisterCallback<PointerMoveEvent>(Drag);
            board.RegisterCallback<PointerUpEvent>(Release);
            board.RegisterCallback<PointerCancelEvent>(evt => Cancel(evt.pointerId));
            board.RegisterCallback<PointerCaptureOutEvent>(evt => Cancel(evt.pointerId));
            boardSlot.RegisterCallback<GeometryChangedEvent>(_ => ResizeBoard());

            tiles = new Label[puzzle.Size * puzzle.Size];
            for (int y = 0; y < puzzle.Size; y++)
            {
                var row = Add<VisualElement>(board, "row");
                row.pickingMode = PickingMode.Ignore;
                for (int x = 0; x < puzzle.Size; x++)
                {
                    var cell = new Vector2Int(x, y);
                    var tile = Text(row, "letter", "");
                    tile.pickingMode = PickingMode.Ignore;
                    tiles[puzzle.Index(cell)] = tile;
                }
            }

            var notice = Text(boardSlot, "board-feedback", "");
            notice.pickingMode = PickingMode.Ignore;
            notice.style.display = DisplayStyle.None;
            feedback = notice;
            hideFeedback = notice.schedule.Execute(() => notice.style.display = DisplayStyle.None);
            hideFeedback.Pause();
            var controls = Add<VisualElement>(shell, "board-controls");
            var boosts = Add<VisualElement>(controls, "board-control-group");
            hintButton = IconButton(boosts, "boost", TrailIcon.Hint, L("Hint", "Gợi ý"), () => RevealHint(false));
            burstButton = IconButton(boosts, "boost", TrailIcon.Burst, L("Burst hint", "Gợi ý x3"), () => RevealHint(true));
            windButton = IconButton(boosts, "boost", TrailIcon.Wind, L("Wind", "Gió"), UseWind);
            if (!BoosterUnlocked(HintLevel)) hintButton.style.display = DisplayStyle.None;
            if (!BoosterUnlocked(BurstLevel)) burstButton.style.display = DisplayStyle.None;
            if (!BoosterUnlocked(WindLevel)) windButton.style.display = DisplayStyle.None;
            var actions = Add<VisualElement>(controls, "board-control-group");
            if (CanRotate)
                rotateButton = IconButton(actions, "compact", TrailIcon.Rotate, L("Rotate board", "Xoay bảng"), Rotate);
            IconButton(actions, "compact", TrailIcon.Help, L("How to play", "Cách chơi"), ShowHelp);
            ResizeBoard();
            RefreshBoard();
            ShowGameplayTutorial();
        }

        private void ShowGameplayTutorial()
        {
            if (mode != TrailMode.Campaign || Complete) return;
            if (progress.level == 0 && progress.solutions.Count == 0)
            {
                ShowFirstSwipeGuide();
                return;
            }
            ShowControlUnlockTutorial();
        }

        private void ShowDestinationBackground(int region)
        {
            trailAudio.SetDestination(region);
            destinationBackground = new TrailArt(region);
            destinationBackground.AddToClassList("destination-background");
            root.Insert(0, destinationBackground);
        }

        private string PuzzleTitle()
        {
            if (mode == TrailMode.Campaign) return L(puzzle.Theme, TrailCampaign.Levels[progress.level].vietnamese);
            int theme = TrailContent.ThemeIndex(mode, progress.level, runDate, progress.contentVersion);
            if (theme >= 0) return L(puzzle.Theme, TrailCampaign.Levels[theme].vietnamese);
            return mode switch
            {
                TrailMode.Sequence => L(puzzle.Theme, "Từ bình minh đến đêm"),
                TrailMode.Twister => L(puzzle.Theme, TrailContent.Twister(progress.level).vi),
                TrailMode.Picture => L(puzzle.Theme, progress.level == 0 ? "Nhìn lên bầu trời" : "Đố hình"),
                TrailMode.Race => L(puzzle.Theme, "Xuôi dòng"),
                TrailMode.Duel => L(puzzle.Theme, "Đấu trên đỉnh núi"),
                _ => L(puzzle.Theme, "Ngày mưa")
            };
        }

        private void ShowBoardFeedback(string message)
        {
            feedback.text = message;
            feedback.style.display = DisplayStyle.Flex;
            hideFeedback.ExecuteLater(1800);
        }

        private void ResizeBoard()
        {
            if (board == null || puzzle == null) return;
            float size = Mathf.Floor(Mathf.Min(PlayGridSize(WordGridHeightFraction, WordGridSidePadding), boardSlot.contentRect.height));
            if (!float.IsFinite(size) || size <= 0) return;
            board.style.width = size;
            board.style.height = size;
            float cellSize = size / puzzle.Size;
            board.style.fontSize = Mathf.Clamp(Mathf.RoundToInt(cellSize * .65f), 12, 44);
        }

        private float PlayGridSize(float heightFraction = GridHeightFraction, float sidePadding = GridSidePadding) => Mathf.Floor(Mathf.Min(
            Mathf.Min(screenView.contentRect.width - sidePadding, MaxGridWidth),
            Mathf.Min(screenView.contentRect.height, 850f) * heightFraction));

        private Vector2Int DisplayCell(Vector2Int cell) =>
            progress.rotated ? new Vector2Int(puzzle.Size - 1 - cell.x, puzzle.Size - 1 - cell.y) : cell;

        private void Rotate()
        {
            if (Complete || !CanRotate) return;
            if (activePointer >= 0) Cancel(activePointer);
            progress.rotated = !progress.rotated;
            if (guidedControl == TrailIcon.Rotate)
            {
                profile.rotateTutorialSeen = true;
                ClearControlGuide();
            }
            RefreshBoard();
            Save();
        }

        private void RefreshBoard()
        {
            if (board == null) return;
            targets.Clear();
            for (int i = 0; i < puzzle.Words.Length; i++)
            {
                var target = Add<VisualElement>(targets, "target-chip");
                if (mode == TrailMode.Picture && !found[i] && (progress.hintMask & (1 << i)) == 0)
                    target.Add(TrailContent.PictureArt(progress.level, i));
                else
                    Text(target, "target-text", TargetLabel(i));
                if (found[i])
                    target.style.backgroundColor = WordColors[i];
                else if ((progress.hintMask & (1 << i)) != 0)
                    target.style.backgroundColor = HintColor;
                else if (i == 0 && swipeGuide != null)
                    target.AddToClassList("tutorial-target");
                else if (mode == TrailMode.Sequence && i == NextWord)
                    target.AddToClassList("target-current");
            }

            var keep = new bool[puzzle.Letters.Length];
            if (progress.wind)
            {
                foreach (var path in puzzle.Paths)
                {
                    var delta = path.end - path.start;
                    var step = new Vector2Int(Math.Sign(delta.x), Math.Sign(delta.y));
                    for (var cell = path.start; cell != path.end; cell += step)
                        keep[puzzle.Index(cell)] = true;
                    keep[puzzle.Index(path.end)] = true;
                }
            }
            for (int y = 0; y < puzzle.Size; y++)
            for (int x = 0; x < puzzle.Size; x++)
            {
                var logical = new Vector2Int(x, y);
                int index = puzzle.Index(logical);
                var tile = tiles[puzzle.Index(DisplayCell(logical))];
                tile.text = !progress.wind || keep[index] ? puzzle.Letters[index].ToString() : "";
            }

            int amount = progress.solutions.Count;
            meterFill.style.width = Length.Percent(100f * amount / puzzle.Words.Length);
            RefreshBoosterLabels();
            bool canHint = (AvailableHints() != 0) && !Complete;
            hintButton.SetEnabled(canHint);
            burstButton.SetEnabled(canHint && mode != TrailMode.Sequence);
            windButton.SetEnabled(!progress.wind && !Complete);
            walletButton.SetValue(profile.coins.ToString());
            board.MarkDirtyRepaint();
        }

        private string TargetLabel(int index)
        {
            if (mode == TrailMode.Twister && !found[index])
            {
                var variant = TrailContent.Twister(progress.level);
                return (L(variant.cuePrefix, variant.cueVi) + " " + variant.cues[index]).TrimStart();
            }
            if (mode == TrailMode.Sequence) return $"{index + 1}. {puzzle.Words[index]}";
            return puzzle.Words[index];
        }

        private int AvailableHints()
        {
            int mask = 0;
            for (int i = 0; i < found.Length; i++)
                if (!found[i] && (progress.hintMask & (1 << i)) == 0 && (mode != TrailMode.Sequence || i == NextWord))
                    mask |= 1 << i;
            return mask;
        }

        private void RevealHint(bool burst, bool withAd = false)
        {
            if (!BoosterUnlocked(burst ? BurstLevel : HintLevel) || (burst && mode == TrailMode.Sequence)) return;
            int mask = AvailableHints();
            if (mask == 0 || Complete) return;
            TrailIcon booster = burst ? TrailIcon.Burst : TrailIcon.Hint;
            bool trial = guidedControl == booster;
            bool free = burst ? !profile.freeBurstUsed : HintUses > 0;
            int price = trial || free ? 0 : burst ? BurstPrice : HintPrice;
            if (!withAd && profile.coins < price)
            {
                OfferBoosterAd(booster, () => RevealHint(burst, withAd: true));
                return;
            }
            int remaining = burst ? 3 : 1;
            for (int i = 0; i < found.Length && remaining > 0; i++)
            {
                if ((mask & (1 << i)) == 0) continue;
                progress.hintMask |= 1 << i;
                remaining--;
            }
            if (!withAd)
            {
                if (trial) FinishBoosterTrial(booster);
                else if (burst) profile.freeBurstUsed = true;
                else if (!profile.freeHintUsed) profile.freeHintUsed = true;
                else if (profile.purchasedHints > 0) profile.purchasedHints--;
                profile.coins -= price;
            }
            RefreshBoard();
            Save();
        }

        private void UseWind() => UseWind(withAd: false);

        private void UseWind(bool withAd)
        {
            if (!BoosterUnlocked(WindLevel) || progress.wind || Complete) return;
            bool trial = guidedControl == TrailIcon.Wind;
            int price = trial || !profile.freeWindUsed ? 0 : WindPrice;
            if (!withAd && profile.coins < price)
            {
                OfferBoosterAd(TrailIcon.Wind, () => UseWind(withAd: true));
                return;
            }
            progress.wind = true;
            if (!withAd)
            {
                profile.coins -= price;
                if (trial) FinishBoosterTrial(TrailIcon.Wind);
                else profile.freeWindUsed = true;
            }
            RefreshBoard();
            Save();
        }

        private void ConfirmRestart()
        {
            if (Complete) return;
            var card = OpenModal(L("Replay puzzle?", "Chơi lại màn?"), () => ShowSettings(), fitContent: true);
            Text(card, "body", L("Found words will be cleared. Used boosts stay on this board.", "Các từ đã tìm sẽ bị xoá. Trợ giúp đã dùng vẫn giữ trên bảng."));
            string replay = L("Replay", "Chơi lại");
            IconButton(card, "primary", TrailIcon.Restart, replay, () =>
            {
                progress.solutions.Clear();
                progress.seconds = 0;
                StartRun(mode);
            }, replay);
        }

        private bool TryCell(Vector2 position, out Vector2Int cell)
        {
            float size = board.layout.width / puzzle.Size;
            var display = new Vector2Int(Mathf.FloorToInt(position.x / size), Mathf.FloorToInt(position.y / size));
            cell = DisplayCell(display);
            return puzzle.Contains(cell);
        }

        private void Begin(PointerDownEvent evt)
        {
            if (evt.button != 0 || activePointer >= 0 || Complete || !TryCell(evt.localPosition, out start)) return;
            activePointer = evt.pointerId;
            end = start;
            validEnd = true;
            board.CapturePointer(activePointer);
            feedback.style.display = DisplayStyle.None;
            UpdateSwipeWord();
            board.MarkDirtyRepaint();
            evt.StopPropagation();
        }

        private void Drag(PointerMoveEvent evt)
        {
            if (evt.pointerId != activePointer) return;
            Track(evt.localPosition);
            evt.StopPropagation();
        }

        private void Track(Vector2 position)
        {
            validEnd = TryCell(position, out end) && Puzzle.IsLine(end - start);
            UpdateSwipeWord();
            board.MarkDirtyRepaint();
        }

        private void Release(PointerUpEvent evt)
        {
            if (evt.pointerId != activePointer) return;
            Track(evt.localPosition);
            bool valid = validEnd;
            Cancel(evt.pointerId);
            if (valid) Submit(start, end);
            else ShowBoardFeedback(L("Follow a straight line.", "Vuốt theo một đường thẳng."));
            evt.StopPropagation();
        }

        private void Submit(Vector2Int from, Vector2Int to)
        {
            if (Complete) return;
            int word = puzzle.Match(from, to);
            if (word < 0)
            {
                string bonus = puzzle.Read(from, to);
                if (!TrailContent.BonusWords.Contains(bonus)) bonus = puzzle.Read(to, from);
                if (!progress.wind && TrailContent.BonusWords.Contains(bonus))
                {
                    if (!progress.bonuses.Contains(bonus))
                    {
                        progress.bonuses.Add(bonus);
                        profile.coins += 2;
                        trailAudio.PlayFound();
                        trailAudio.PlayCoins();
                        ShowBoardFeedback(L($"Bonus word: {bonus} · +2 coins", $"Từ thưởng: {bonus} · +2 xu"));
                        RefreshBoard();
                        SparkleWord(from, to, new Color(1f, .79f, .35f));
                        Save();
                    }
                    else ShowBoardFeedback(L($"{bonus} is already in your bonus list.", $"Bạn đã tìm từ thưởng {bonus}."));
                }
                else ShowBoardFeedback(L("Try a word from the list.", "Hãy thử một từ trong danh sách."));
            }
            else if (found[word])
                ShowBoardFeedback(L($"{puzzle.Words[word]} is already found.", $"Bạn đã tìm từ {puzzle.Words[word]}."));
            else if (mode == TrailMode.Sequence && word != NextWord)
                ShowBoardFeedback(L("Find the words in order.", "Hãy tìm các từ đúng thứ tự."));
            else
            {
                ClearFirstSwipeGuide();
                found[word] = true;
                RecordWisdomWord(puzzle.Words[word]);
                progress.solutions.Add(new TrailSolution { word = word, start = from, end = to });
                progress.hintMask &= ~(1 << word);
                trailAudio.PlayFound();
                if (progress.solutions.Count == puzzle.Words.Length) Finish(showAfterHighlight: true);
                else
                {
                    RefreshBoard();
                    Save();
                }
                CelebrateWord(word, from, to);
            }
        }

        private void Cancel(int pointer)
        {
            if (pointer != activePointer) return;
            activePointer = -1;
            if (board.HasPointerCapture(pointer)) board.ReleasePointer(pointer);
            UpdateSwipeWord();
            board.MarkDirtyRepaint();
        }

        private string TimerLabel()
        {
            int seconds = Mathf.FloorToInt(progress.seconds);
            if (mode == TrailMode.Dash) return L($"Time {seconds}s · target 60s", $"Thời gian {seconds}s · mục tiêu 60s");
            int rival = Mathf.Min(puzzle.Words.Length, seconds / (mode == TrailMode.Duel ? 12 : 16));
            return L($"Time {seconds}s · CPU {rival}/{puzzle.Words.Length}", $"Thời gian {seconds}s · Máy {rival}/{puzzle.Words.Length}");
        }

        private void DrawHighlights(MeshGenerationContext context)
        {
            float size = board.layout.width / puzzle.Size;
            if (!float.IsFinite(size) || size <= 0) return;
            var painter = context.painter2D;
            if (swipeGuide != null)
            {
                var path = puzzle.Paths[0];
                painter.fillColor = new Color(.19f, .27f, .23f, .35f);
                var bounds = board.contentRect;
                painter.BeginPath();
                painter.MoveTo(new Vector2(bounds.xMin, bounds.yMin));
                painter.LineTo(new Vector2(bounds.xMax, bounds.yMin));
                painter.LineTo(new Vector2(bounds.xMax, bounds.yMax));
                painter.LineTo(new Vector2(bounds.xMin, bounds.yMax));
                painter.ClosePath();
                painter.Fill();
                DrawLine(painter, size, DisplayCell(path.start), DisplayCell(path.end), new Color(.98f, 1f, .91f));
            }
            foreach (var solution in progress.solutions)
                DrawLine(painter, size, DisplayCell(solution.start), DisplayCell(solution.end), WordColors[solution.word]);
            for (int i = 0; i < found.Length; i++)
            {
                if ((progress.hintMask & (1 << i)) == 0) continue;
                var cell = DisplayCell(puzzle.Paths[i].start);
                DrawLine(painter, size, cell, cell, HintColor);
            }
            if (activePointer >= 0 && validEnd)
                DrawLine(painter, size, DisplayCell(start), DisplayCell(end), SelectionColor);
        }

        private static void DrawLine(Painter2D painter, float size, Vector2Int fromCell, Vector2Int toCell, Color color)
        {
            Vector2 from = ((Vector2)fromCell + Vector2.one * .5f) * size;
            Vector2 to = ((Vector2)toCell + Vector2.one * .5f) * size;
            painter.BeginPath();
            if (fromCell == toCell)
            {
                painter.fillColor = color;
                painter.Arc(from, size * .33f, 0, 360);
                painter.Fill();
                return;
            }

            painter.strokeColor = color;
            painter.lineCap = LineCap.Round;
            painter.lineWidth = size * .66f;
            painter.MoveTo(from);
            painter.LineTo(to);
            painter.Stroke();
        }
    }
}
