#if UNITY_EDITOR || DEVELOPMENT_BUILD
using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    public sealed partial class WordGame
    {
        private TrailProfile profileBeforeTest;
        private bool TestMode => profileBeforeTest != null;

        private void AddTestSettings(VisualElement parent, int tab)
        {
            var toggle = Add<Toggle>(parent, "setting");
            toggle.label = L("Test mode", "Chế độ test");
            toggle.SetValueWithoutNotify(TestMode);
            var tools = new VisualElement();
            ActionButton(tools, "secondary", L("Select Level", "Chọn màn"), () => ShowTestLevelPicker(tab));
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
            var notificationStatus = new Label();
            notificationStatus.style.whiteSpace = WhiteSpace.Normal;
            ActionButton(tools, "secondary", L("Test notification", "Test thông báo"), () =>
            {
                var reminders = FindFirstObjectByType<ReminderNotifications>();
                notificationStatus.text = reminders != null && reminders.ScheduleTest()
                    ? L("Scheduled in 3 seconds.", "Đã hẹn gửi sau 3 giây.")
                    : L("Allow notifications in device settings.", "Bật thông báo trong cài đặt máy.");
            });
            tools.Add(notificationStatus);
#endif
            if (TestMode) parent.Add(tools);

            toggle.RegisterValueChangedCallback(evt =>
            {
                if (evt.target != toggle || evt.newValue == TestMode) return;
                if (evt.newValue)
                {
                    profileBeforeTest = profile;
                    profile = JsonUtility.FromJson<TrailProfile>(JsonUtility.ToJson(profile));
                    parent.Add(tools);
                }
                else
                {
                    profile = profileBeforeTest;
                    profileBeforeTest = null;
                    tools.RemoveFromHierarchy();
                    screenView.Q<Button>("test-level-shortcut")?.RemoveFromHierarchy();
                }

                trailAudio.Configure(profile.music, profile.sounds);
            });
        }

        private void ShowTestLevelPicker() => ShowTestLevelPicker(0);

        private void ShowTestLevelPicker(int tab)
        {
            if (!TestMode) return;
            var card = OpenModal(L("Select Level", "Chọn màn"), () => RefreshPage(tab), fitContent: true);
            var level = Add<IntegerField>(card, "setting");
            level.label = $"1–{Puzzle.Levels.Length}";
            level.value = profile.campaign.level + 1;
            ActionButton(card, "primary", L("Play", "Chơi"), () =>
            {
                if (!TestMode) return;
                int index = Mathf.Clamp(level.value, 1, Puzzle.Levels.Length) - 1;
                // Recreate the unlock state just before the selected level.
                profile = new TrailProfile
                {
                    playerName = profile.playerName,
                    avatar = profile.avatar,
                    music = profile.music,
                    sounds = profile.sounds,
                    vietnamese = profile.vietnamese,
                    campaign = new TrailRun { level = index },
                    stamps = (1 << TrailCampaign.RegionIndex(index)) - 1
                };
                for (int cleared = 0; cleared < index; cleared++)
                    profile.completedCampaignLevels.Add(cleared);

                ShowHome();
                StartRun(TrailMode.Campaign);
            });
        }

        private void AutoWin()
        {
            if (!TestMode || Complete) return;
            if (activePointer >= 0) Cancel(activePointer);
            foreach (var path in puzzle.Paths)
            {
                if (Complete) break;
                Submit(path.start, path.end);
            }
        }
    }
}
#endif
