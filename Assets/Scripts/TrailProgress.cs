using System;
using System.Collections.Generic;
using UnityEngine;

namespace WordPuzzle
{
    internal enum TrailMode { Campaign, Daily, Sequence, Twister, Picture, Race, Duel, Dash }

    [Serializable]
    internal sealed class TrailRun
    {
        public int level;
        public int contentVersion;
        public int hintWord = -1;
        public int hintMask;
        public bool rotated;
        public bool wind;
        public bool rewarded;
        public int reward;
        public float seconds;
        public bool finished;
        public List<TrailSolution> solutions = new();
        public List<string> bonuses = new();
    }

    [Serializable]
    internal struct TrailSolution
    {
        public int word;
        public Vector2Int start, end;
    }

    [Serializable]
    internal sealed class TrailProfile
    {
        internal const string Key = "wordtrail.profile.v2";
        private const string LegacyKey = "wordtrail.progress.v1";

        public TrailRun campaign = new();
        public TrailRun daily = new();
        public TrailRun[] activities = NewActivities();
        public int dailyDate;
        public int coins = 60;
        public int wisdom;
        public int stamps;
        [SerializeField] private int campaignClears;
        public List<int> completedCampaignLevels = new();
        public int streak;
        public int lastDailyClear;
        public int puzzleStreak;
        public int lastPuzzleClear;
        public int wisdomWordsDay;
        public List<string> wisdomWords = new();
        public int lastFreeCoins;
        public int lastDashClear;
        public int lastWisdomClaim;
        public bool rotateTutorialSeen;
        public bool hintTutorialSeen;
        public int boosterTrialsUsed;
        public int boosterTutorialsSeen;
        public bool freeHintUsed;
        public bool freeBurstUsed;
        public bool freeWindUsed;
        public int avatar;
        public string playerName = "";
        public bool music = true;
        public bool sounds = true;
        public bool noAds;
        public bool noAdsHintsGranted;
        public int purchasedHints;
        public List<string> creditedCoinOrders = new();
        public bool vietnamese;
        public bool frame;
        public int medals;
        public int activityMedals;
        public int raceBest;
        public int duelBest;
        public int dashBest;
        public string crossword = "";
        public bool crosswordCleared;
        public int crosswordLevel;
        public string campNote = "";
        public List<int> dailyClears = new();

        internal static TrailRun[] NewActivities()
        {
            var runs = new TrailRun[(int)TrailMode.Dash - 1];
            for (int i = 0; i < runs.Length; i++) runs[i] = new TrailRun();
            return runs;
        }

        internal static bool HasSavedProfile(string key) => PlayerPrefs.HasKey(key) || PlayerPrefs.HasKey(LegacyKey);

        internal static TrailProfile Read(string key = Key, bool migrate = true)
        {
            var value = ReadJson<TrailProfile>(key);
            if (value == null)
            {
                var campaign = migrate ? ReadJson<TrailRun>(LegacyKey) ?? new TrailRun() : new TrailRun();
                campaign.level = Mathf.Clamp(campaign.level, 0, TrailCampaign.OriginalLevelCount - 1);
                value = new TrailProfile
                {
                    campaign = campaign,
                    campaignClears = (1 << campaign.level) - 1,
                    stamps = (1 << TrailCampaign.RegionIndex(campaign.level)) - 1
                };
            }
            value.campaign ??= new TrailRun();
            value.campaign.level = Mathf.Clamp(value.campaign.level, 0, Puzzle.Levels.Length - 1);
            value.daily ??= new TrailRun();
            value.dailyClears ??= new List<int>();
            value.wisdomWords ??= new List<string>();
            if (value.lastPuzzleClear == 0 && value.lastDailyClear != 0)
            {
                value.lastPuzzleClear = value.lastDailyClear;
                value.puzzleStreak = value.streak;
            }
            value.completedCampaignLevels ??= new List<int>();
            for (int level = 0; level < TrailCampaign.OriginalLevelCount; level++)
            {
                if ((value.campaignClears & (1 << level)) != 0 && !value.completedCampaignLevels.Contains(level))
                    value.completedCampaignLevels.Add(level);
            }
            value.campaignClears = 0;
            value.AdvanceCompletedCampaign();
            if (value.activities == null || value.activities.Length != (int)TrailMode.Dash - 1)
                value.activities = NewActivities();
            return value;
        }

        private static T ReadJson<T>(string key) where T : class
        {
            string json = PlayerPrefs.GetString(key);
            if (string.IsNullOrEmpty(json)) return null;
            try { return JsonUtility.FromJson<T>(json); }
            catch (ArgumentException) { return null; }
        }

        internal void Save(string key = Key)
        {
            PlayerPrefs.SetString(key, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        internal bool AdvanceCompletedCampaign()
        {
            if (!campaign.finished || !campaign.rewarded || campaign.level + 1 >= Puzzle.Levels.Length) return false;
            campaign = new TrailRun { level = campaign.level + 1 };
            return true;
        }

        internal int ClearsInRegion(int index)
        {
            int count = 0;
            for (int level = TrailCampaign.Regions[index].first; level < TrailCampaign.EndOfRegion(index); level++)
                if (completedCampaignLevels.Contains(level)) count++;
            return count;
        }
    }

    internal static partial class TrailContent
    {
        internal static readonly string[] Notes =
        {
            "A small discovery can change the shape of a day.",
            "Take the slow path when the view is worth it.",
            "There is always another trail beyond the trees."
        };
        internal static readonly string[] NotesVi =
        {
            "Một khám phá nhỏ có thể đổi khác cả một ngày.",
            "Hãy đi chậm khi phong cảnh đáng để ngắm nhìn.",
            "Sau rặng cây luôn còn một lối đi khác."
        };
        internal static readonly (string title, string vi, string[] words, string[] cues, string cuePrefix, string cueVi)[] Twisters =
        {
            ("Find the opposites", "Tìm từ trái nghĩa", new[] { "WARM", "SHORT", "LIGHT", "CLOSED" }, new[] { "cold", "tall", "dark", "open" }, "Opposite of", "Trái nghĩa với"),
            ("Find the synonyms", "Tìm từ đồng nghĩa", new[] { "QUICK", "SMALL", "QUIET", "GLAD" }, new[] { "fast", "little", "silent", "happy" }, "Synonym of", "Đồng nghĩa với"),
            ("Find the rhymes", "Tìm từ cùng vần", new[] { "LIGHT", "SNOW", "TOAST", "SHELL" }, new[] { "night", "glow", "coast", "bell" }, "Rhymes with", "Cùng vần với"),
            ("Match the words", "Ghép từ", new[] { "BOW", "LIGHT", "BOAT", "BALL" }, new[] { "RAIN + …", "STAR + …", "SAIL + …", "SNOW + …" }, "", "")
        };
        internal static readonly string[] PictureClues = { "SUN", "MOON", "STAR", "CLOUD" };
        internal static readonly HashSet<string> BonusWords = new(StringComparer.Ordinal)
        {
            "ACE", "ACT", "AIR", "ANT", "ART", "ASH", "BAT", "BAY", "BED", "BEE", "BOW", "BUS", "CAR",
            "CAT", "COW", "CUP", "DAY", "DEN", "DEW", "DOG", "DOT", "EAR", "EAT", "EGG", "ELK", "END",
            "FAN", "FIG", "FIN", "FIT", "FLY", "FOG", "FOX", "GAP", "GEM", "HAT", "HAY", "HEN", "ICE",
            "INK", "JAM", "JET", "KEY", "LAP", "LEAF", "LID", "LOG", "MAN", "MAP", "MAT", "MUD", "NET",
            "NUT", "OAK", "OAR", "OWL", "PAN", "PAW", "PEA", "PEN", "PET", "PIE", "PIN", "PIT", "POT",
            "RAY", "RED", "RIM", "ROD", "ROW", "RUN", "SEA", "SEW", "SKI", "SKY", "SUN", "TAP", "TEA",
            "TIN", "TOE", "TOP", "TOY", "VAN", "VET", "WAX", "WEB", "WET", "WIN", "YAM", "ZOO"
        };

        internal static int DateId(DateTime date) => date.Year * 10000 + date.Month * 100 + date.Day;
        internal static DateTime DateFromId(int id) => new(id / 10000, id / 100 % 100, id % 100);
        internal static Puzzle MakePuzzle(TrailMode mode, int level, int date, int version)
        {
            if (mode == TrailMode.Campaign) return new Puzzle(level);
            int themeIndex = ThemeIndex(mode, level, date, version);
            if (themeIndex >= 0)
            {
                var theme = Puzzle.Levels[themeIndex];
                if (mode == TrailMode.Daily && version == 0) return new Puzzle(theme.theme, theme.words, 9, date);
                int tier = (IsDaily(mode) ? DailySlot(date) : level) / 34;
                int maxLength = 10 + tier;
                var words = new List<string>();
                foreach (var word in theme.words)
                    if (word.Length <= maxLength) words.Add(word);
                // Keep the list short enough for timed and ordered rounds.
                int count = Math.Min(words.Count, 6 + tier);
                var picked = new string[count];
                var random = new System.Random(6007 + themeIndex * 31 + (int)mode);
                for (int i = 0; i < count; i++)
                {
                    int pick = random.Next(words.Count);
                    picked[i] = words[pick];
                    words.RemoveAt(pick);
                }
                return new Puzzle(theme.theme, picked, maxLength, 14031 + 1601 * themeIndex, uniqueTargets: true);
            }
            if (mode == TrailMode.Twister)
            {
                var variant = Twister(level);
                return new Puzzle(variant.title, variant.words, 8, 2191 + level * 3689, uniqueTargets: level >= Twisters.Length);
            }
            return mode switch
            {
                TrailMode.Sequence => new Puzzle("From dawn to dusk", new[] { "DAWN", "NOON", "DUSK", "NIGHT" }, 7, 1491),
                TrailMode.Picture => new Puzzle(level == 0 ? "Look to the sky" : "Picture clues", PictureWords(level), 7,
                    5061 + 2081 * level, uniqueTargets: level > 0),
                TrailMode.Race => new Puzzle("Downstream", new[] { "RIVER", "CANOE", "PADDLE", "REEDS", "RAPIDS" }, 8, 3191),
                TrailMode.Duel => new Puzzle("Mountain match", new[] { "ALPINE", "RIDGE", "SNOW", "PEAK", "GLACIER" }, 8, 4191),
                TrailMode.Dash => new Puzzle("Rainy day", new[] { "RAIN", "PUDDLE", "STORM", "BOOTS", "CLOUD", "DRIZZLE" }, 8, date + 113),
                _ => throw new ArgumentOutOfRangeException(nameof(mode))
            };
        }
    }
}
