using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    public sealed partial class WordGame
    {
        private const int CampaignClearCoins = 10;
        private const int StampCoins = 25;
        private const int DailyRewardGold = 20;
        private const int ActivityRewardGold = 15;
        private const int CultureClearLevel = 10, FloraClearLevel = 30;
        private static readonly int[] CultureStamps = { 1, 4, 6, 8, 9, 13, 15, 16, 18, 19, 24, 27, 28 };
        private static readonly int[] FloraStamps = { 0, 3, 5, 10, 14, 17, 21, 22, 23, 25 };
        private VisualElement modal, navigation;
        private Action afterModal;
        private readonly TrailIconButton[] navigationTabs = new TrailIconButton[4];
        private int selectedTab;
        private float returnScrollOffset;

        private string Region(int index) => L(TrailCampaign.Regions[index].name, TrailCampaign.Regions[index].vietnamese);
        private string Stamp(int index) => L(TrailCampaign.Regions[index].stamp, TrailCampaign.Regions[index].stampVi);
        private string Name => string.IsNullOrWhiteSpace(profile.playerName) ? L("Explorer", "Nhà thám hiểm") : profile.playerName;

        private void ClearScreen()
        {
            trailAds.CloseShopAd();
            trailAudio.StopVictory();
            wordSparks = null;
            solvedWord = null;
            swipeWord = null;
            ClearFirstSwipeGuide();
            ClearControlGuide();
            rotateButton = null;
            if (activePointer >= 0) Cancel(activePointer);
            board = null;
            boardSlot = null;
            timer = null;
            destinationBackground?.RemoveFromHierarchy();
            destinationBackground = null;
            afterModal = null;
            modal = null;
            screenView.Clear();
        }

        private VisualElement Page(string title, int tab = -1, Action autoWin = null,
            Action<VisualElement> titleActions = null)
        {
            if (tab < 0)
                EnterGameplay();
            else
            {
                bool returning = navigation.style.display == DisplayStyle.None;
                int previousTab = selectedTab;
                bool hasPage = screenView.childCount > 0;
                ClearScreen();
                navigation.style.display = DisplayStyle.Flex;
                SelectTab(tab);
                if (hasPage && (returning || tab != previousTab))
                    AnimateScreen(returning || tab < previousTab ? -1 : 1);
            }
            var page = Add<VisualElement>(screenView, "hub");
            bool home = tab == 0;
            page.EnableInClassList("home-page", home);
            if (tab >= 0)
            {
                page.AddToClassList("hub-scenic");
                ShowDestinationBackground(TrailCampaign.RegionIndex(profile.campaign.level));
                var top = Add<VisualElement>(page, "hub-top");
                IconButton(top, "compact", TrailIcon.Map, L("Journey map", "Bản đồ hành trình"), ShowJourney);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (home && TestMode)
                    ActionButton(top, "compact", L("Select Level", "Chọn màn"), ShowTestLevelPicker).name = "test-level-shortcut";
#endif
                ShopButton(top, () => RefreshPage(tab), showCart: home);
                IconButton(top, "compact", TrailIcon.Settings, L("Settings", "Cài đặt"), () => ShowSettings(tab));
            }
            else
            {
                var top = Add<VisualElement>(page, "hub-top");
                AddGameplayBackButtons(top, autoWin);
            }

            if (!string.IsNullOrEmpty(title))
            {
                var titleContainer = titleActions == null ? page : Add<VisualElement>(page, "page-title-row");
                Text(titleContainer, "page-title", title);
                titleActions?.Invoke(Add<VisualElement>(titleContainer, "page-title-actions"));
            }
            return home
                ? Add<VisualElement>(page, "home-content")
                : Add<TrailScrollView>(page, "page-scroll").contentContainer;
        }

        private VisualElement AddGameplayBackButtons(VisualElement top, Action autoWin)
        {
            var actions = Add<VisualElement>(top, "gameplay-header-actions");
            IconButton(actions, "compact", TrailIcon.Back, L("Back", "Quay lại"), ReturnFromGameplay);
            if (autoWin != null) ActionButton(actions, "compact", "Auto Win", autoWin).AddToClassList("auto-win");
            return actions;
        }

        private void CreateNavigation()
        {
            navigation = Add<VisualElement>(screenContent, "tabs");
            AddTab(navigation, TrailIcon.Home, 0);
            AddTab(navigation, TrailIcon.Calendar, 1);
            AddTab(navigation, TrailIcon.Collection, 2);
            AddTab(navigation, TrailIcon.Activities, 3);
        }

        private void AddTab(VisualElement navigation, TrailIcon icon, int index)
        {
            navigationTabs[index] = IconButton(navigation, "tab", icon, "", () => RefreshPage(index));
        }

        private void SelectTab(int current)
        {
            selectedTab = current;
            navigationTabs[0].tooltip = L("Home", "Trang chủ");
            navigationTabs[1].tooltip = L("Daily", "Hằng ngày");
            navigationTabs[2].tooltip = L("Collection", "Bộ sưu tập");
            navigationTabs[3].tooltip = L("Activities", "Hoạt động");
            for (int i = 0; i < navigationTabs.Length; i++)
                navigationTabs[i].EnableInClassList("tab-active", i == current);
        }

        private void EnterGameplay()
        {
            bool hasPage = screenView.childCount > 0;
            if (navigation.style.display != DisplayStyle.None)
                returnScrollOffset = screenView.Q<TrailScrollView>(className: "page-scroll")?.scrollOffset.y ?? 0f;
            ClearScreen();
            navigation.style.display = DisplayStyle.None;
            if (hasPage) AnimateScreen(1);
        }

        private void ReturnFromGameplay()
        {
            if (board != null) Save();
            float offset = returnScrollOffset;
            RefreshPage(selectedTab);
            if (offset <= 0) return;

            var scroll = screenView.Q<TrailScrollView>(className: "page-scroll");
            if (scroll == null) return;
            EventCallback<GeometryChangedEvent> restore = null;
            restore = _ =>
            {
                scroll.contentContainer.UnregisterCallback(restore);
                scroll.schedule.Execute(() => scroll.scrollOffset = new Vector2(0, Mathf.Min(offset, scroll.verticalScroller.highValue)));
            };
            scroll.contentContainer.RegisterCallback(restore);
        }

        private void RefreshPage(int tab)
        {
            switch (tab)
            {
                case 0: ShowHome(); break;
                case 1: ShowDaily(); break;
                case 2: ShowCollection(); break;
                default: ShowActivities(); break;
            }
        }

        private VisualElement OpenModal(string title, Action afterClose = null, bool dismissible = true, bool fitContent = false,
            string cardStyle = null)
        {
            CloseModal(false);
            afterModal = afterClose;
            modal = Add<VisualElement>(screenView, "overlay");
            var card = Add<VisualElement>(modal, "card");
            card.EnableInClassList("card-fit-content", fitContent);
            if (cardStyle != null) card.AddToClassList(cardStyle);
            var header = Add<VisualElement>(card, "modal-header");
            header.EnableInClassList("modal-header-with-close", dismissible);
            Text(header, "card-heading", title);
            if (dismissible) IconButton(header, "compact", TrailIcon.Close, L("Close", "Đóng"), () => CloseModal());
            return Add<TrailScrollView>(card, "modal-content").contentContainer;
        }

        private void CloseModal(bool notify = true)
        {
            if (modal != null) trailAds.CloseShopAd();
            modal?.RemoveFromHierarchy();
            modal = null;
            var callback = afterModal;
            afterModal = null;
            if (notify) callback?.Invoke();
            if (notify && modal == null) trailAds.AtTransition();
        }

        private VisualElement Entry(VisualElement parent, string title, string body)
        {
            var entry = Add<VisualElement>(parent, "entry");
            Text(entry, "entry-title", title);
            if (!string.IsNullOrEmpty(body)) Text(entry, "body", body);
            return entry;
        }

        private VisualElement Stat(VisualElement parent, TrailIcon icon, string value, string description, bool inverse = false)
        {
            var stat = Add<VisualElement>(parent, "icon-stat");
            stat.EnableInClassList("stat-inverse", inverse);
            stat.tooltip = description;
            stat.Add(new TrailGlyph(icon, inverse ? Color.white : null));
            Text(stat, "stat-value", value).pickingMode = PickingMode.Ignore;
            return stat;
        }

        private void CoinBadge(VisualElement parent, string label)
        {
            Stat(parent, TrailIcon.Coins, label, label).AddToClassList("coin-badge");
        }

        private void PlayButton(VisualElement parent, string description, Action action, string label = "PLAY")
        {
            var button = ActionButton(parent, "primary", label, action);
            button.AddToClassList("play-cta");
            button.tooltip = description;
        }

        private void ShowHome()
        {
            var page = Page("", 0);
            int level = profile.campaign.level;
            int region = TrailCampaign.RegionIndex(level);
            var location = Add<VisualElement>(page, "home-destination");
            Text(location, "home-destination-title", Region(region));
            AddDestinationEqualizer(location);
            Add<VisualElement>(page, "home-scenery-space");

            var profileCard = Add<VisualElement>(page, "profile-line");
            AddAvatar(profileCard, profile.avatar, profile.frame);
            Text(profileCard, "profile-name", Name).tooltip = Name;
            var stats = Add<VisualElement>(profileCard, "stat-row");
            Stat(stats, TrailIcon.Hint, profile.wisdom.ToString(), L("Wisdom", "Trí tuệ"));
            Stat(stats, TrailIcon.Trophy, profile.medals.ToString(), L("Medals", "Huy chương"));
            IconButton(profileCard, "compact", TrailIcon.Edit, L("Edit profile", "Sửa hồ sơ"), ShowProfile);

            var actions = Add<VisualElement>(page, "home-actions");
            var playSlot = Add<VisualElement>(actions, "home-action-slot");
            playSlot.AddToClassList("home-play-slot");
            if (level == Puzzle.Levels.Length - 1 && profile.campaign.finished && profile.campaign.rewarded)
                PlayButton(playSlot, L("View journey results", "Xem kết quả hành trình"), ShowJourneyComplete, L("Results", "Kết quả"));
            else
                PlayButton(playSlot, L($"Play Level {level + 1}", $"Chơi màn {level + 1}"), () => StartRun(TrailMode.Campaign),
                    level == 0 ? "PLAY" : $"Level {level + 1}");

            var progressSlot = Add<VisualElement>(actions, "home-action-slot");
            progressSlot.AddToClassList("home-progress-slot");
            int cleared = profile.ClearsInRegion(region);
            int target = TrailCampaign.Regions[region].count;
            var route = Entry(progressSlot, L("Destination progress", "Tiến độ điểm đến"), "");
            route.AddToClassList("home-route");
            string stamp = Stamp(region);
            Stat(route, TrailIcon.Stamp, $"{cleared}/{target} · {stamp}",
                L($"{cleared}/{target} puzzles toward {stamp}", $"Hoàn thành {cleared}/{target} màn để nhận tem {stamp}"));
            var track = Add<VisualElement>(route, "route-meter");
            Add<VisualElement>(track, "meter-fill").style.width = Length.Percent(100f * cleared / target);

        }

        private void AddDestinationEqualizer(VisualElement location)
        {
            var equalizer = Add<VisualElement>(location, "destination-equalizer");
            equalizer.pickingMode = PickingMode.Ignore;
            var bars = new VisualElement[TrailAudio.MusicBandCount];
            var levels = new float[bars.Length];
            var heights = new float[bars.Length];
            for (int i = 0; i < bars.Length; i++)
            {
                bars[i] = Add<VisualElement>(equalizer, "destination-equalizer-bar");
                bars[i].pickingMode = PickingMode.Ignore;
            }

            equalizer.schedule.Execute(() =>
            {
                bool playing = trailAudio.ReadMusicBands(levels);
                for (int i = 0; i < bars.Length; i++)
                {
                    float target = playing ? levels[i] : 0f;
                    heights[i] = playing ? Mathf.Lerp(heights[i], target, .65f) : 0f;
                    bars[i].style.scale = new Scale(new Vector3(1f, .2f + .8f * heights[i], 1f));
                }
            }).Every(40);
        }

        private static int CountBits(int number)
        {
            int count = 0;
            for (; number > 0; number >>= 1) count += number & 1;
            return count;
        }

        private void ShowJourney()
        {
            var page = OpenModal(L("Journey map", "Bản đồ hành trình"), fitContent: true);
            int currentRegion = TrailCampaign.RegionIndex(profile.campaign.level);
            VisualElement currentRow = null;
            for (int i = 0; i < TrailCampaign.Regions.Length; i++)
            {
                int clear = profile.ClearsInRegion(i);
                int target = TrailCampaign.Regions[i].count;
                bool hasStamp = (profile.stamps & (1 << i)) != 0;
                bool completed = hasStamp || clear >= target;
                bool current = !completed && i == currentRegion;
                var region = Add<VisualElement>(page, "entry");
                region.AddToClassList("journey-destination");
                region.AddToClassList(completed ? "journey-completed" : current ? "journey-current" : "journey-upcoming");
                var details = Add<VisualElement>(region, "journey-destination-details");
                Text(details, "entry-title", Region(i));
                var status = Add<VisualElement>(details, "journey-status");
                var symbol = new TrailGlyph(completed ? TrailIcon.Check : current ? TrailIcon.Pin : TrailIcon.Lock);
                status.Add(symbol);
                string state = completed ? L("Completed", "Đã hoàn thành")
                    : current ? L("You are here", "Bạn đang ở đây") : L("Not reached", "Chưa tới");
                Text(status, "journey-status-text", state);
                int displayedClear = completed ? target : clear;
                Text(details, "journey-detail", L($"{displayedClear}/{target} puzzles", $"{displayedClear}/{target} màn"));
                if (hasStamp) Text(details, "journey-detail", Stamp(i));
                if (current)
                {
                    currentRow = region;
                    var track = Add<VisualElement>(details, "route-meter");
                    Add<VisualElement>(track, "meter-fill").style.width = Length.Percent(100f * clear / target);
                    symbol.schedule.Execute(() =>
                    {
                        float pulse = 1f + .20f * (.5f + .5f * Mathf.Sin(Time.unscaledTime * 5f));
                        symbol.style.scale = new Scale(new Vector3(pulse, pulse, 1));
                    }).Every(40);
                }

                var art = new TrailArt(i);
                art.AddToClassList("journey-destination-art");
                region.Add(art);
            }

            if (currentRow != null)
            {
                var scroll = modal.Q<TrailScrollView>(className: "modal-content");
                EventCallback<GeometryChangedEvent> reveal = null;
                reveal = _ =>
                {
                    currentRow.UnregisterCallback(reveal);
                    scroll.schedule.Execute(() => scroll.ScrollTo(currentRow));
                };
                currentRow.RegisterCallback(reveal);
            }
        }

        private static readonly Color[] AvatarColors =
        {
            new(.29f, .46f, .39f), new(.39f, .37f, .63f), new(.63f, .32f, .26f), new(.22f, .42f, .59f)
        };

        private VisualElement AddAvatar(VisualElement parent, int index, bool framed)
        {
            index = Mathf.Clamp(index, 0, AvatarColors.Length - 1);
            var badge = Add<VisualElement>(parent, "avatar");
            badge.style.backgroundColor = AvatarColors[index];
            badge.EnableInClassList("avatar-frame", framed);
            badge.Add(new TrailArt(index, true, Color.white));
            return badge;
        }

        private void ShowProfile()
        {
            var body = OpenModal(L("Profile", "Hồ sơ"), ShowHome, fitContent: true, cardStyle: "profile-popup");
            var field = Add<TextField>(body, "name-field");
            field.label = L("Display name", "Tên hiển thị");
            field.maxLength = 20;
            field.value = profile.playerName;
            int avatar = Mathf.Clamp(profile.avatar, 0, AvatarColors.Length - 1);
            var choices = Add<VisualElement>(body, "avatar-choices");
            var buttons = new Button[AvatarColors.Length];
            for (int i = 0; i < AvatarColors.Length; i++)
            {
                int captured = i;
                buttons[i] = ActionButton(choices, "avatar-choice", "", () =>
                {
                    avatar = captured;
                    for (int j = 0; j < buttons.Length; j++)
                        buttons[j].EnableInClassList("avatar-selected", j == avatar);
                });
                buttons[i].EnableInClassList("avatar-selected", i == avatar);
                buttons[i].tooltip = L($"Avatar {i + 1}", $"Ảnh đại diện {i + 1}");
                AddAvatar(buttons[i], i, false).pickingMode = PickingMode.Ignore;
            }

            string save = L("Save", "Lưu");
            IconButton(body, "primary", TrailIcon.Check, save, () =>
            {
                profile.playerName = field.value.Trim();
                profile.avatar = avatar;
                Save();
                CloseModal();
            }, save);
        }

        private void ShowSettings(int? tab = null)
        {
            var body = OpenModal(L("Settings", "Cài đặt"), tab.HasValue ? () => RefreshPage(tab.Value) : null,
                fitContent: true, cardStyle: "settings-popup");
            AddSetting(body, TrailIcon.Music, L("Music", "Nhạc nền"), profile.music, value => profile.music = value);
            AddSetting(body, TrailIcon.Speaker, L("Sound", "Hiệu ứng âm thanh"), profile.sounds, value => profile.sounds = value);
            IconButton(body, "secondary", TrailIcon.Globe, L("Language: English", "Ngôn ngữ: Tiếng Việt"), () => ShowLanguages(tab), L("English", "Tiếng Việt"));
            string help = L("How to play", "Cách chơi");
            IconButton(body, "secondary", TrailIcon.Help, help, () => ShowHelp(() => ShowSettings(tab)), help);
            if (trailAds.PrivacyOptionsRequired)
            {
                string privacy = L("Ad privacy", "Quyền riêng tư quảng cáo");
                IconButton(body, "secondary", TrailIcon.Lock, privacy, trailAds.ShowPrivacyOptions, privacy);
            }
            if (!tab.HasValue && !Complete)
            {
                string replay = L("Replay", "Chơi lại");
                IconButton(body, "secondary", TrailIcon.Restart, replay, ConfirmRestart, replay);
            }
#if !UNITY_EDITOR && (UNITY_IOS || (UNITY_ANDROID && DEVELOPMENT_BUILD))
            if (tab == 0) AddRestorePurchasesButton(body);
#endif
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (tab.HasValue) AddTestSettings(body, tab.Value);
#endif
        }

        private Toggle IconToggle(VisualElement body, TrailIcon symbol, string label, bool value)
        {
            var row = Add<VisualElement>(body, "icon-setting");
            row.tooltip = label;
            row.Add(new TrailGlyph(symbol));
            var toggle = Add<Toggle>(row, "icon-toggle");
            toggle.tooltip = label;
            toggle.value = value;
            return toggle;
        }

        private void AddSetting(VisualElement body, TrailIcon symbol, string label, bool value, Action<bool> change)
        {
            var toggle = IconToggle(body, symbol, label, value);
            toggle.label = label;
            toggle.AddToClassList("icon-toggle-labeled");
            AddSwitchTrack(toggle);
            toggle.RegisterValueChangedCallback(evt =>
            {
                change(evt.newValue);
                trailAudio.Configure(profile.music, profile.sounds);
                trailAudio.PlayClick();
                Save();
            });
        }

        private void AddSwitchTrack(Toggle toggle)
        {
            toggle.AddToClassList("setting-switch");
            var input = toggle.Q(className: Toggle.inputUssClassName);
            var track = Add<VisualElement>(input, "switch-track");
            track.pickingMode = PickingMode.Ignore;
            Add<VisualElement>(track, "switch-thumb").pickingMode = PickingMode.Ignore;
            var state = Text(track, "switch-state", "");
            state.pickingMode = PickingMode.Ignore;

            void ShowState(bool on)
            {
                track.EnableInClassList("switch-on", on);
                state.text = on ? "ON" : "OFF";
            }

            ShowState(toggle.value);
            toggle.RegisterValueChangedCallback(evt => ShowState(evt.newValue));
        }

        private void ShowLanguages(int? tab)
        {
            var body = OpenModal(L("Select language", "Chọn ngôn ngữ"), () => ShowSettings(tab));
            Text(body, "body", L("Puzzle words are in English.", "Các từ trong câu đố dùng tiếng Anh."));
            var choices = new DropdownField(new System.Collections.Generic.List<string> { "English", "Tiếng Việt" }, profile.vietnamese ? 1 : 0);
            body.Add(choices);
            IconButton(body, "primary", TrailIcon.Check, L("Confirm", "Xác nhận"), () =>
            {
                profile.vietnamese = choices.index == 1;
                Save();
                if (tab.HasValue) RefreshPage(tab.Value);
                else ShowBoard();
            });
        }

        private void ShowHelp() => ShowHelp(null);
        private void ShowHelp(Action after)
        {
            var body = OpenModal(L("How to play", "Cách chơi"), after);
            Text(body, "body", L(
                "Drag through the letters of a target word. Try straight lines in either direction, including diagonals.",
                "Kéo qua các chữ cái của từ cần tìm. Có thể vuốt hai chiều theo hàng, cột hoặc đường chéo."));
            IconEntry(body, TrailIcon.Rotate, L("Rotate", "Xoay bảng"), L("Turn the board 180° and keep your solved words.", "Xoay bảng 180° và giữ các từ đã tìm."));
            IconEntry(body, TrailIcon.Hint, L("Hint", "Gợi ý"), L("Reveal the first letter of one word.", "Hiện chữ đầu của một từ."));
            IconEntry(body, TrailIcon.Burst, L("Burst hint", "Gợi ý x3"), L("Reveal the first letter of up to three words.", "Hiện chữ đầu của tối đa ba từ."));
            IconEntry(body, TrailIcon.Wind, L("Wind", "Gió"), L("Hide letters outside the target paths.", "Ẩn các chữ nằm ngoài đường đáp án."));
            Entry(body, L("Bonus words", "Từ thưởng"), L("Some extra words earn 2 coins once per puzzle.", "Một số từ phụ cho 2 xu một lần mỗi màn."));
        }

        private void IconEntry(VisualElement body, TrailIcon symbol, string title, string detail)
        {
            var entry = Add<VisualElement>(body, "entry");
            var heading = Add<VisualElement>(entry, "icon-heading");
            heading.Add(new TrailGlyph(symbol));
            Text(heading, "entry-title", title);
            Text(entry, "body", detail);
        }

        private TrailIconButton ShopButton(VisualElement parent, Action after, bool showCart = false)
        {
            var button = IconButton(parent, "wallet", TrailIcon.Coins, L("Shop", "Cửa hàng"),
                () => ShowShop(after), profile.coins.ToString());
            if (showCart)
            {
                var cart = new TrailGlyph(TrailIcon.ShoppingCart);
                cart.AddToClassList("shop-cart");
                button.Add(cart);
            }
            Add<VisualElement>(button, "shop-reward-dot").pickingMode = PickingMode.Ignore;
            UpdateShopRewardDot(button);
            button.schedule.Execute(() => UpdateShopRewardDot(button)).Every(1000);
            return button;
        }

        private void UpdateShopRewardDot(TrailIconButton button)
        {
            button.EnableInClassList("shop-reward-ready", profile.lastFreeCoins != Today);
        }

        private void ShowShop(Action after)
        {
            var body = OpenModal(L("Shop", "Cửa hàng"), after, fitContent: true, cardStyle: "shop-popup");
            var balance = Add<VisualElement>(body, "icon-heading");
            balance.Add(new TrailGlyph(TrailIcon.Coins));
            var balanceValue = Text(balance, "shop-balance", profile.coins.ToString());
            var daily = ShopCard(body, TrailIcon.Gift, L("Daily Reward", "Quà hằng ngày"));
            bool claimed = profile.lastFreeCoins == Today;
            string rewardLabel = claimed ? L("Claimed", "Đã nhận") : $"+{DailyRewardGold}";
            var reward = IconButton(daily, "primary", claimed ? TrailIcon.Check : TrailIcon.Coins,
                claimed ? L("Daily Reward claimed", "Đã nhận quà hôm nay") : L($"Claim {DailyRewardGold} gold", $"Nhận {DailyRewardGold} xu"), () =>
            {
                if (profile.lastFreeCoins == Today) return;
                profile.lastFreeCoins = Today;
                profile.coins += DailyRewardGold;
                trailAudio.PlayCoins();
                Save();
                var wallet = screenView.Q<TrailIconButton>(className: "wallet");
                if (wallet != null)
                {
                    wallet.SetValue(profile.coins.ToString());
                    UpdateShopRewardDot(wallet);
                }
                ShowShop(after);
            }, rewardLabel);
            reward.SetEnabled(!claimed);

            var noAds = ShopCard(body, TrailIcon.NoAds, L("No Ads + 3 Hints", "Không quảng cáo + 3 gợi ý"));
            var gold = ShopCard(body, TrailIcon.Coins, L("1,000 Gold", "1.000 xu"));
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            AddShopPurchases(body, noAds, gold);
#else
            string availability = L("Available on mobile", "Có trên thiết bị di động");
            Text(noAds, "shop-availability", profile.noAds ? L("Active", "Đã kích hoạt") : availability);
            Text(gold, "shop-availability", availability);
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
            AddShopAds(body, balanceValue);
#endif
        }

        private VisualElement ShopCard(VisualElement parent, TrailIcon icon, string title)
        {
            var card = Add<VisualElement>(parent, "entry");
            card.AddToClassList("shop-offer");
            var header = Add<VisualElement>(card, "icon-heading");
            header.Add(new TrailGlyph(icon));
            Text(header, "entry-title", title);
            return card;
        }

        private void ShowCollection() => ShowCollection(false);

        private void ShowCollection(bool notes, int[] filter = null)
        {
            var page = Page(L("My collection", "Bộ sưu tập"), 2);
            var tabs = Add<VisualElement>(page, "segment");
            IconButton(tabs, notes ? "secondary" : "compact-active", TrailIcon.Stamp, L("Stamps", "Tem"), () => ShowCollection(false));
            IconButton(tabs, notes ? "compact-active" : "secondary", TrailIcon.Quote, L("Quotes", "Trích dẫn"), () => ShowCollection(true));
            if (notes)
            {
                if (!ChallengeUnlocked)
                {
                    AddCampaignLock(page, L("Quotes", "Trích dẫn"), ChallengeClearLevel);
                    return;
                }
                if (profile.dailyClears.Count == 0)
                    Entry(page, L("Your quote notebook", "Sổ trích dẫn"), L("Complete a daily puzzle to collect your first quote.", "Hoàn thành thử thách ngày để nhận trích dẫn đầu tiên."));
                for (int i = 0; i < Mathf.Min(profile.dailyClears.Count, TrailContent.Notes.Length); i++)
                    Entry(page, L($"Quote {i + 1}", $"Trích dẫn {i + 1}"), L(TrailContent.Notes[i], TrailContent.NotesVi[i]));
                return;
            }

            var filters = Add<VisualElement>(page, "segment");
            ActionButton(filters, filter == null ? "compact-active" : "compact", L("All stamps", "Tất cả tem"), ShowCollection);
            var culture = L("Culture", "Văn hóa");
            var flora = L("Flora", "Thực vật");
            ActionButton(filters, filter == CultureStamps ? "compact-active" : "compact", culture,
                () => ShowCollection(false, CultureStamps));
            ActionButton(filters, filter == FloraStamps ? "compact-active" : "compact", flora,
                () => ShowCollection(false, FloraStamps));
            if (filter != null)
            {
                int requiredClear = filter == CultureStamps ? CultureClearLevel : FloraClearLevel;
                if (!ClearedCampaignLevel(requiredClear))
                {
                    AddCampaignLock(page, filter == CultureStamps ? culture : flora, requiredClear);
                    return;
                }
            }

            int currentRegion = TrailCampaign.RegionIndex(profile.campaign.level);
            for (int i = 0; i < TrailCampaign.Regions.Length; i++)
            {
                if (filter != null && Array.IndexOf(filter, i) < 0) continue;
                bool earned = (profile.stamps & (1 << i)) != 0;
                bool current = !earned && i == currentRegion;
                int last = TrailCampaign.EndOfRegion(i);
                var entry = Add<VisualElement>(page, "entry");
                entry.AddToClassList("collection-stamp");
                entry.AddToClassList(earned ? "journey-completed" : current ? "journey-current" : "journey-upcoming");
                var details = Add<VisualElement>(entry, "collection-stamp-details");
                Text(details, "entry-title", Stamp(i));
                Text(details, "journey-detail", Region(i));
                var status = Add<VisualElement>(details, "journey-status");
                status.Add(new TrailGlyph(earned ? TrailIcon.Check : current ? TrailIcon.Pin : TrailIcon.Lock));
                Text(status, "journey-status-text", earned ? L("Reward received", "Đã nhận thưởng")
                    : current ? L("In progress", "Đang làm") : L("Not reached", "Chưa tới"));

                if (current)
                {
                    int clear = profile.ClearsInRegion(i);
                    int target = TrailCampaign.Regions[i].count;
                    Text(details, "journey-detail", L($"{clear}/{target} puzzles", $"{clear}/{target} màn"));
                    var track = Add<VisualElement>(details, "route-meter");
                    Add<VisualElement>(track, "meter-fill").style.width = Length.Percent(100f * clear / target);
                }
                else if (!earned)
                    Text(details, "journey-detail", L($"Finish Level {last}", $"Hoàn thành màn {last}"));

                CoinBadge(details, $"+{StampCoins}");
                entry.Add(new TrailPostageStamp(i, earned));
            }
        }

        private void ShowDaily() => ShowDaily(null);

        private void ShowDaily(string section)
        {
            var page = Page(L("Daily challenge", "Thử thách hằng ngày"), 1);
            if (ChallengeUnlocked)
                ShowDailyChallenge(page);
            else
                AddCampaignLock(page, L("Daily Challenge", "Thử thách hằng ngày"), ChallengeClearLevel);

            if (StreakUnlocked)
                ShowDailyStreak(page);
            else
                AddCampaignLock(page, L("Daily Streak", "Chuỗi ngày chơi"), DailyRewardsClearLevel);

            if (WisdomUnlocked)
                ShowDailyWisdom(page);
            else
                AddCampaignLock(page, L("Daily Wisdom", "Trí tuệ hằng ngày"), DailyRewardsClearLevel);
            if (section != null)
            {
                var target = page.Q(section);
                var scroll = screenView.Q<TrailScrollView>(className: "page-scroll");
                if (target != null)
                {
                    EventCallback<GeometryChangedEvent> focus = null;
                    focus = _ =>
                    {
                        target.UnregisterCallback(focus);
                        scroll.schedule.Execute(() => scroll.ScrollTo(target));
                    };
                    target.RegisterCallback(focus);
                }
            }
        }

        private void AddCampaignLock(VisualElement page, string title, int level) =>
            Entry(page, title, L($"Complete Level {level} to unlock.",
                $"Hoàn thành màn {level} để mở khóa."));

        private void ShowDailyStreak(VisualElement page)
        {
            int days = profile.lastPuzzleClear == Today ||
                profile.lastPuzzleClear == TrailContent.DateId(DateTime.Today.AddDays(-1)) ? profile.puzzleStreak : 0;
            var card = Add<VisualElement>(page, "entry");
            card.name = "daily-streak";
            var heading = Add<VisualElement>(card, "daily-card-heading");
            Text(heading, "entry-title", L("Daily Streak", "Chuỗi ngày chơi"));
            AddStreakFlame(heading, days);
            Text(card, "body", L($"Play a puzzle each day · {Mathf.Min(days, 7)}/7 days",
                $"Giải một câu đố mỗi ngày · {Mathf.Min(days, 7)}/7 ngày"));
        }

        private void AddStreakFlame(VisualElement parent, int days)
        {
            var badge = Add<VisualElement>(parent, "daily-streak-count");
            badge.tooltip = L($"{days} day streak", $"Chuỗi {days} ngày");
            var flame = new TrailGlyph(TrailIcon.Flame, days > 0 ? new Color(1f, .51f, .19f) : new Color(.56f, .60f, .53f));
            flame.AddToClassList("daily-flame");
            float size = Mathf.Lerp(19f, 43f, Mathf.Log10(1f + Mathf.Clamp(days, 0, 99)) / 2f);
            flame.style.width = size;
            flame.style.height = size;
            badge.Add(flame);
            Text(badge, "daily-streak-number", days.ToString());
        }

        private void ShowDailyChallenge(VisualElement page)
        {
            var date = DateTime.Today;
            var culture = CultureInfo.GetCultureInfo(L("en-US", "vi-VN"));
            int activeStreak = profile.lastDailyClear == Today || profile.lastDailyClear == TrailContent.DateId(date.AddDays(-1)) ? profile.streak : 0;
            var card = Add<VisualElement>(page, "entry");
            card.AddToClassList("daily-calendar-card");
            var art = new TrailArt(TrailCampaign.RegionIndex(profile.campaign.level));
            art.AddToClassList("daily-calendar-art");
            card.Add(art);
            Add<VisualElement>(card, "daily-calendar-shade").pickingMode = PickingMode.Ignore;
            var heading = Add<VisualElement>(card, "daily-card-heading");
            Text(heading, "entry-title", date.ToString("MMMM yyyy", culture));
            AddStreakFlame(heading, activeStreak);
            var grid = Add<VisualElement>(card, "calendar");
            foreach (string weekday in culture.DateTimeFormat.AbbreviatedDayNames)
                Text(grid, "calendar-label", weekday);
            int offset = (int)new DateTime(date.Year, date.Month, 1).DayOfWeek;
            for (int i = 0; i < offset; i++) Text(grid, "calendar-day", "");
            for (int i = 1; i <= DateTime.DaysInMonth(date.Year, date.Month); i++)
            {
                int id = TrailContent.DateId(new DateTime(date.Year, date.Month, i));
                var day = Text(grid, "calendar-day", i.ToString());
                day.EnableInClassList("calendar-current", id == Today);
                day.EnableInClassList("calendar-cleared", profile.dailyClears.Contains(id));
            }
            bool done = profile.dailyClears.Contains(Today);
            if (done)
                IconButton(page, "primary", TrailIcon.Trophy, L("Today's results", "Kết quả hôm nay"), () => StartRun(TrailMode.Daily));
            else
                PlayButton(page, L("Play today's puzzle", "Chơi thử thách hôm nay"), () => StartRun(TrailMode.Daily));
        }

        private void ShowDailyWisdom(VisualElement page)
        {
            int count = profile.wisdomWordsDay == Today ? profile.wisdomWords.Count : 0;
            var wisdom = Add<VisualElement>(page, "entry");
            wisdom.name = "daily-wisdom";
            var heading = Add<VisualElement>(wisdom, "daily-card-heading");
            var wisdomIcon = new TrailGlyph(TrailIcon.Wisdom, new Color(.48f, .29f, .61f));
            wisdomIcon.AddToClassList("daily-wisdom-icon");
            heading.Add(wisdomIcon);
            Text(heading, "entry-title", L("Daily Wisdom", "Trí tuệ hằng ngày"));
            Text(wisdom, "body", L($"Find two different four-letter words · {count}/2",
                $"Tìm hai từ khác nhau có bốn chữ cái · {count}/2"));
            bool claimed = profile.lastWisdomClaim == Today;
            var claim = IconButton(wisdom, "compact", claimed ? TrailIcon.Check : TrailIcon.Wisdom,
                claimed ? L("Claimed", "Đã nhận") : L("Claim · +10 wisdom", "Nhận · +10 trí tuệ"), () =>
            {
                if (profile.wisdomWordsDay != Today || profile.wisdomWords.Count < 2 || profile.lastWisdomClaim == Today) return;
                profile.lastWisdomClaim = Today;
                profile.wisdom += 10;
                Save();
                ShowDaily();
            }, claimed ? "" : "+10");
            claim.SetEnabled(!claimed && count >= 2);
            PlayButton(wisdom, L("Play Daily Dash", "Chơi Đua nhanh"), () => StartRun(TrailMode.Dash, false));
        }

        private void RecordWisdomWord(string word)
        {
            if (!WisdomUnlocked || word.Length != 4) return;
            if (profile.wisdomWordsDay != Today)
            {
                profile.wisdomWordsDay = Today;
                profile.wisdomWords.Clear();
            }
            if (profile.wisdomWords.Count < 2 && !profile.wisdomWords.Contains(word))
                profile.wisdomWords.Add(word);
        }

        private void RecordPuzzleClear()
        {
            if (!StreakUnlocked || profile.lastPuzzleClear == Today) return;
            int yesterday = TrailContent.DateId(DateTime.Today.AddDays(-1));
            profile.puzzleStreak = profile.lastPuzzleClear == yesterday ? profile.puzzleStreak + 1 : 1;
            profile.lastPuzzleClear = Today;
        }

        private string ModeName(TrailMode activity) => activity switch
        {
            TrailMode.Daily => L("Daily challenge", "Thử thách ngày"),
            TrailMode.Sequence => L("Word sequence", "Chuỗi từ"),
            TrailMode.Twister => L("Word twister", "Đố từ"),
            TrailMode.Picture => L("Picture clues", "Đố hình"),
            TrailMode.Race => L("River race", "Đua trên sông"),
            TrailMode.Duel => L("Word duel", "Đấu từ"),
            TrailMode.Dash => L("Daily dash", "Đua nhanh"),
            _ => L("Journey", "Hành trình")
        };

        private void ShowActivities()
        {
            var page = Page(L("Activities", "Hoạt động"), 3, titleActions: actions =>
            {
                IconButton(actions, "compact", TrailIcon.Trophy, L("Local rankings", "Xếp hạng cục bộ"), ShowRankings);
                IconButton(actions, "compact", TrailIcon.Tent, L("Trail camp", "Trại thám hiểm"), ShowCamp);
            });
            AddActivity(page, TrailMode.Sequence, "sequence", L("Find the words in the listed order.", "Tìm từ theo đúng thứ tự."));
            AddActivity(page, TrailMode.Twister, "twister", L("Solve opposites, synonyms, rhymes and compound-word clues.", "Giải từ trái nghĩa, đồng nghĩa, cùng vần và từ ghép."));
            AddActivity(page, TrailMode.Picture, "picture", L("Each picture represents a word.", "Mỗi hình đại diện cho một từ."));
            var cross = ActivityCard(page, "crossword", L("Mini crossword", "Ô chữ mini"), L("Solve clues that share letters.", "Giải các gợi ý có chữ cái giao nhau."));
            PlayButton(cross, L("Open crossword", "Mở ô chữ"), ShowCrossword,
                SidePlayLabel(profile.crosswordLevel, profile.crosswordCleared));
            AddActivity(page, TrailMode.Race, "race", L("Find all words before the local CPU. Your time sets your rank.", "Tìm hết từ trước máy. Thời gian hoàn thành quyết định thứ hạng."));
            AddActivity(page, TrailMode.Duel, "duel", L("Race a faster CPU in a head-to-head puzzle.", "Đấu một chọi một với máy có tốc độ cao hơn."));
            AddActivity(page, TrailMode.Dash, "dash", L("Beat the 60-second target on today's board.", "Cố gắng hoàn thành bảng hôm nay trong 60 giây."));
        }

        private VisualElement ActivityCard(VisualElement page, string artwork, string title, string description)
        {
            var entry = Add<VisualElement>(page, "entry");
            entry.AddToClassList("activity-card");
            var details = Add<VisualElement>(entry, "activity-details");
            Text(details, "entry-title", title);
            Text(details, "body", description);
            var image = Add<VisualElement>(entry, "activity-illustration");
            image.pickingMode = PickingMode.Ignore;
            image.style.backgroundImage = new StyleBackground(Resources.Load<Texture2D>($"Activities/{artwork}"));
            return details;
        }

        private void AddActivity(VisualElement page, TrailMode activity, string artwork, string description)
        {
            var entry = ActivityCard(page, artwork, ModeName(activity), description);
            var run = profile.activities[(int)activity - 2];
            string label = TrailContent.IsDaily(activity) ? "PLAY" : SidePlayLabel(run?.level ?? 0, run?.finished == true);
            PlayButton(entry, L($"Play {ModeName(activity)}", $"Chơi {ModeName(activity)}"), () => StartRun(activity, false), label);
        }

        private string SidePlayLabel(int level, bool cleared)
        {
            if (cleared && level >= TrailContent.SideLevelCount - 1) return L("Results", "Kết quả");
            int number = level + (cleared ? 2 : 1);
            return L($"Level {number}", $"Màn {number}");
        }

        private void ShowRankings()
        {
            var page = OpenModal(L("Local rankings", "Xếp hạng cục bộ"), fitContent: true);
            var reward = Add<VisualElement>(page, "entry");
            reward.AddToClassList("ranking-reward");
            Text(reward, "entry-title", L("First-time reward", "Thưởng lần đầu"));
            var items = Add<VisualElement>(reward, "stat-row");
            Stat(items, TrailIcon.Medal, L("1 medal", "1 huy chương"), L("Medal", "Huy chương"));
            Stat(items, TrailIcon.Coins, L($"+{ActivityRewardGold} gold", $"+{ActivityRewardGold} xu"), L("Gold", "Xu"));
            Text(reward, "body", L("Finish within the time target to receive both rewards once per mode.",
                "Hoàn thành trong thời gian mục tiêu để nhận cả hai phần thưởng. Mỗi chế độ chỉ nhận một lần."));

            AddRanking(page, TrailMode.Race, profile.raceBest);
            AddRanking(page, TrailMode.Duel, profile.duelBest);
            AddRanking(page, TrailMode.Dash, profile.dashBest);
        }

        private void AddRanking(VisualElement page, TrailMode activity, int best)
        {
            var entry = Entry(page, ModeName(activity), RankingText(best, ActivityTimeTarget(activity)));
            bool received = (profile.activityMedals & ActivityMedalBit(activity)) != 0;
            var status = Add<VisualElement>(entry, "journey-status");
            status.AddToClassList(received ? "ranking-reward-received" : "ranking-reward-pending");
            status.Add(new TrailGlyph(received ? TrailIcon.Check : TrailIcon.Medal));
            Text(status, "journey-status-text", received ? L("Reward received", "Đã nhận thưởng") : L("Reward available", "Chưa nhận thưởng"));
        }

        private string RankingText(int best, int target) =>
            L($"Your best: {(best > 0 ? $"{best}s" : "—")} · target {target}s",
                $"Tốt nhất: {(best > 0 ? $"{best}s" : "—")} · mục tiêu {target}s");

        private void ShowCamp()
        {
            var page = OpenModal(L("Trail camp", "Trại thám hiểm"), fitContent: true);
            int stamps = CountBits(profile.stamps);
            int total = TrailCampaign.Regions.Length;
            Entry(page, L("Camp goals", "Mục tiêu của trại"),
                L($"Collect stamps ({stamps}/{total}) and earn medals ({profile.medals}).",
                    $"Sưu tầm tem ({stamps}/{total}) và kiếm huy chương ({profile.medals})."));
        }

        private void Finish(bool showAfterHighlight = false)
        {
            ClearControlGuide();
            int balanceBeforeWin = profile.coins;
            progress.finished = true;
            bool shouldSave = !progress.rewarded;
            if (shouldSave)
            {
                if (mode == TrailMode.Campaign) RewardCampaign();
                else if (mode == TrailMode.Daily) RewardDaily();
                else RewardActivity();
                RecordPuzzleClear();
                profile.coins += progress.reward;
                progress.rewarded = true;
            }
            // The displayed board still uses progress while the save points to the next puzzle.
            if (mode == TrailMode.Campaign && profile.AdvanceCompletedCampaign()) shouldSave = true;
            if (shouldSave) Save();

            RefreshBoard();
            bool earnedCoins = profile.coins > balanceBeforeWin;
            if (showAfterHighlight)
            {
                walletButton.SetValue(balanceBeforeWin.ToString());
                walletButton.SetEnabled(false);
                settingsButton.SetEnabled(false);
                StartCoroutine(PlayCompletion(board, won: !Timed || progress.seconds <= TimeTarget, showResult: () =>
                {
                    walletButton.SetValue(profile.coins.ToString());
                    walletButton.SetEnabled(true);
                    settingsButton.SetEnabled(true);
                    if (earnedCoins) trailAudio.PlayCoins();
                    ShowResult();
                }));
            }
            else
            {
                if (earnedCoins) trailAudio.PlayCoins();
                ShowResult();
            }
        }

        private void RewardCampaign()
        {
            if (profile.completedCampaignLevels.Contains(progress.level)) return;
            profile.completedCampaignLevels.Add(progress.level);
            profile.wisdom += puzzle.Words.Length;
            progress.reward = CampaignClearCoins;
            int region = TrailCampaign.RegionIndex(progress.level);
            if (progress.level + 1 != TrailCampaign.EndOfRegion(region)) return;
            int stamp = 1 << region;
            if ((profile.stamps & stamp) == 0) progress.reward += StampCoins;
            profile.stamps |= stamp;
        }

        private void RewardDaily()
        {
            if (profile.dailyClears.Contains(runDate)) return;
            int yesterday = TrailContent.DateId(TrailContent.DateFromId(runDate).AddDays(-1));
            profile.streak = profile.lastDailyClear == yesterday ? profile.streak + 1 : 1;
            profile.lastDailyClear = runDate;
            profile.dailyClears.Add(runDate);
            profile.wisdom += puzzle.Words.Length;
            progress.reward = 20 + Mathf.Min(7, profile.streak) * 2;
        }

        private static int ActivityTimeTarget(TrailMode activity) => activity == TrailMode.Race ? 80 : 60;
        private static int ActivityMedalBit(TrailMode activity) => 1 << ((int)activity - 2);
        private int TimeTarget => ActivityTimeTarget(mode);

        private void RewardActivity()
        {
            int seconds = Mathf.Max(1, Mathf.CeilToInt(progress.seconds));
            if (mode == TrailMode.Race) profile.raceBest = Best(profile.raceBest, seconds);
            if (mode == TrailMode.Duel) profile.duelBest = Best(profile.duelBest, seconds);
            if (mode == TrailMode.Dash) profile.dashBest = Best(profile.dashBest, seconds);
            if (mode == TrailMode.Dash) profile.lastDashClear = runDate;
            int bit = ActivityMedalBit(mode);
            if ((profile.activityMedals & bit) != 0 || (Timed && progress.seconds > TimeTarget)) return;
            profile.activityMedals |= bit;
            profile.medals++;
            progress.reward = ActivityRewardGold;
        }

        private static int Best(int previous, int candidate) => previous <= 0 ? candidate : Mathf.Min(previous, candidate);

        private void ShowResult()
        {
            if (mode == TrailMode.Campaign && progress.reward > 0 && ShowUnlockPopup(progress.level + 1)) return;
            int region = mode == TrailMode.Campaign ? TrailCampaign.RegionIndex(progress.level) : 0;
            bool milestone = mode == TrailMode.Campaign && progress.level + 1 == TrailCampaign.EndOfRegion(region);
            string title = milestone ? L("Destination complete!", "Hoàn thành điểm đến!")
                : L("Puzzle complete!", "Đã hoàn thành!");
            var card = OpenModal(title, dismissible: false, fitContent: true, cardStyle: "win-popup");
            if (milestone)
            {
                card.Add(new TrailArt(region));
                Text(card, "entry-title", $"{Region(region)} · {Stamp(region)}");
            }
            else
                Text(card, "entry-title", PuzzleTitle());

            if (progress.reward > 0) CoinBadge(card, $"+{progress.reward}");
            Text(card, "body", L($"{profile.wisdom} total wisdom", $"{profile.wisdom} trí tuệ tích lũy"));
            if (mode == TrailMode.Daily)
                Text(card, "body", L($"Daily streak: {profile.streak} days", $"Chuỗi thử thách: {profile.streak} ngày"));
            if (Timed)
            {
                string result = mode == TrailMode.Dash
                    ? L("Target reached", "Đã đạt mục tiêu")
                    : L("Ahead of the CPU", "Về trước máy");
                Text(card, "body", L($"{Mathf.CeilToInt(progress.seconds)} seconds", $"{Mathf.CeilToInt(progress.seconds)} giây")
                    + " · " + (progress.seconds <= TimeTarget ? result : L("Target missed", "Chưa đạt mục tiêu")));
            }

            if (mode == TrailMode.Campaign)
            {
                var actions = Add<VisualElement>(card, "win-actions");
                bool hasNext = progress.level + 1 < Puzzle.Levels.Length;
                string nextLabel = hasNext ? L("Next level", "Màn tiếp theo") : L("Finish journey", "Kết thúc hành trình");
                if (hasNext)
                    PlayButton(actions, nextLabel, AdvanceCampaign, $"Level {progress.level + 2}");
                else
                    ActionButton(actions, "primary", nextLabel, AdvanceCampaign);
                IconButton(actions, "secondary", TrailIcon.Home, L("Home", "Trang chủ"),
                    () => ContinueCampaignResult(ShowHome), "HOME");
            }
            else if (!TrailContent.IsDaily(mode) && progress.level + 1 < TrailContent.SideLevelCount)
            {
                var actions = Add<VisualElement>(card, "win-actions");
                PlayButton(actions, L("Next level", "Màn tiếp theo"), () => StartRun(mode, false),
                    SidePlayLabel(progress.level, true));
                string back = L("Activities", "Hoạt động");
                IconButton(actions, "secondary", TrailIcon.Activities, back, ReturnFromGameplay, back);
            }
            else
                IconButton(card, "primary", TrailIcon.Next, L("Continue", "Tiếp tục"), ReturnFromGameplay);
        }

        private bool ShowUnlockPopup(int level)
        {
            (string title, string description, TrailIcon icon, Action go) feature = level switch
            {
                DailyRewardsClearLevel => (L("Daily Streak and Wisdom unlocked", "Đã mở Chuỗi ngày chơi và Trí tuệ hằng ngày"),
                    L("Solve one puzzle each day to build a streak. Find two different four-letter words in a day to earn 10 Wisdom.",
                        "Giải một câu đố mỗi ngày để duy trì chuỗi. Tìm hai từ khác nhau có bốn chữ cái trong ngày để nhận 10 điểm Trí tuệ."),
                    TrailIcon.Calendar, () => ShowDaily("daily-wisdom")),
                ChallengeClearLevel => (L("Daily Challenge and Quotes unlocked", "Đã mở Thử thách hằng ngày và Trích dẫn"),
                    L("Solve a new puzzle each day and collect quotes in your notebook.", "Giải câu đố mới mỗi ngày và sưu tầm trích dẫn."),
                    TrailIcon.Quote, ShowDaily),
                CultureClearLevel => (L("Culture stamps unlocked", "Đã mở tem Văn hóa"),
                    L("Browse the Culture stamps in your collection.", "Xem các tem Văn hóa trong bộ sưu tập."),
                    TrailIcon.Stamp, () => ShowCollection(false, CultureStamps)),
                FloraClearLevel => (L("Flora stamps unlocked", "Đã mở tem Thực vật"),
                    L("Browse the Flora stamps in your collection.", "Xem các tem Thực vật trong bộ sưu tập."),
                    TrailIcon.Stamp, () => ShowCollection(false, FloraStamps)),
                _ => default
            };
            if (feature.go == null) return false;

            var card = OpenModal(feature.title, dismissible: false, fitContent: true, cardStyle: "win-popup");
            IconEntry(card, feature.icon, L("New feature", "Tính năng mới"), feature.description);
            CoinBadge(card, $"+{progress.reward}");
            var actions = Add<VisualElement>(card, "win-actions");
            ActionButton(actions, "primary", L("Go", "Đi tới"), () => ContinueCampaignResult(feature.go));
            ActionButton(actions, "secondary", L("Next Level", "Màn tiếp theo"), AdvanceCampaign);
            return true;
        }

        private void ContinueCampaignResult(Action continuation)
        {
            if (progress.reward > 0) trailAds.ContinueAfterLevel(progress.level + 1, continuation);
            else continuation();
        }

        private void AdvanceCampaign()
        {
            ContinueCampaignResult(() =>
            {
                if (progress.level + 1 < Puzzle.Levels.Length)
                    StartRun(TrailMode.Campaign);
                else
                    ShowJourneyComplete();
            });
        }

        private void ShowJourneyComplete()
        {
            var card = OpenModal(L("Journey complete", "Hoàn thành hành trình"), ShowHome, fitContent: true, cardStyle: "win-popup");
            Text(card, "body", L($"You have explored all {TrailCampaign.Regions.Length} destinations.",
                $"Bạn đã khám phá cả {TrailCampaign.Regions.Length} điểm đến."));
            IconButton(card, "primary", TrailIcon.Restart, L("Replay the trail", "Chơi lại hành trình"), () =>
            {
                profile.campaign = new TrailRun();
                Save();
                ShowHome();
            });
        }
    }
}
