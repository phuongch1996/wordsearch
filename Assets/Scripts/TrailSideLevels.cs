using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    internal static partial class TrailContent
    {
        internal const int SideLevelCount = 100;
        internal const int CurrentDailyContent = 1;

        private static readonly (string word, TrailIcon? icon)[] PictureSubjects =
        {
            ("SUN", null), ("MOON", null), ("STAR", null), ("CLOUD", null),
            ("TENT", TrailIcon.Tent), ("MAP", TrailIcon.Map), ("GIFT", TrailIcon.Gift),
            ("LOCK", TrailIcon.Lock), ("COIN", TrailIcon.Coins), ("GLOBE", TrailIcon.Globe),
            ("CART", TrailIcon.ShoppingCart), ("TROPHY", TrailIcon.Trophy), ("SPEAKER", TrailIcon.Speaker)
        };

        private static readonly (string title, string vi, string prefix, string prefixVi, string pairs)[] TwisterBanks =
        {
            ("Find the opposites", "Tìm từ trái nghĩa", "Opposite of", "Trái nghĩa với", "HOT:cold FAST:slow EARLY:late FULL:empty SOFT:hard CLEAN:dirty DRY:wet SAFE:dangerous NEAR:far QUIET:loud YOUNG:old TALL:short OPEN:closed ABOVE:below SMOOTH:rough DEEP:shallow"),
            ("Find the synonyms", "Tìm từ đồng nghĩa", "Synonym of", "Đồng nghĩa với", "BEGIN:start HUGE:enormous TINY:minute FINISH:complete EASY:simple SILENT:quiet CALM:peaceful FAST:rapid GLAD:happy BRAVE:courageous SMART:clever ANGRY:furious CHOOSE:select REPLY:answer TRAVEL:journey GATHER:collect"),
            ("Find the rhymes", "Tìm từ cùng vần", "Rhymes with", "Cùng vần với", "TREE:bee CAKE:lake TRAIN:rain MOUSE:house PLANE:chain CROWN:town SHEEP:sleep RING:sing STONE:bone GLASS:pass SNAIL:trail FOX:box DREAM:stream ROAD:toad SHARK:park BREAD:head"),
            ("Match the words", "Ghép từ", "", "", "BALL:BASE+ FLOWER:SUN+ PRINT:FOOT+ BOW:RAIN+ STICK:CHOP+ MATE:CLASS+ COAT:RAIN+ CUP:TEA+ LIGHT:FLASH+ CAKE:PAN+ FISH:GOLD+ BERRY:BLUE+ BOARD:KEY+ FALL:WATER+ BOX:LUNCH+ HOUSE:BIRD+")
        };

        private static readonly int[][] PictureSets = MakeSets(PictureSubjects.Length, SideLevelCount - 1, 8741);
        private static readonly int[][] TwisterSets = MakeSets(16, (SideLevelCount - 4) / TwisterBanks.Length, 3167);

        internal static bool IsDaily(TrailMode mode) => mode is TrailMode.Daily or TrailMode.Dash;

        internal static int DailySlot(int date) =>
            (int)(DateFromId(date).Ticks / TimeSpan.TicksPerDay % SideLevelCount);

        internal static int ThemeIndex(TrailMode mode, int level, int date, int version)
        {
            if (mode == TrailMode.Daily && version == 0) return date % TrailCampaign.OriginalLevelCount;
            if (mode == TrailMode.Dash && version == 0) return -1;
            if (mode == TrailMode.Daily) return 400 + DailySlot(date);
            if (mode == TrailMode.Dash) return 500 + DailySlot(date);
            return mode switch
            {
                TrailMode.Sequence when level > 0 => 100 + level - 1,
                TrailMode.Race when level > 0 => 200 + level - 1,
                TrailMode.Duel when level > 0 => 300 + level - 1,
                _ => -1
            };
        }

        internal static (string title, string vi, string[] words, string[] cues, string cuePrefix, string cueVi) Twister(int level)
        {
            if (level < Twisters.Length) return Twisters[level];

            int index = level - Twisters.Length;
            var bank = TwisterBanks[index % TwisterBanks.Length];
            string[] pairs = bank.pairs.Split(' ');
            int[] picked = TwisterSets[index / TwisterBanks.Length];
            var words = new string[picked.Length];
            var cues = new string[picked.Length];
            for (int i = 0; i < picked.Length; i++)
            {
                var pair = pairs[picked[i]].Split(':');
                words[i] = pair[0];
                cues[i] = pair[1].Replace("+", " + …");
            }
            return (bank.title, bank.vi, words, cues, bank.prefix, bank.prefixVi);
        }

        internal static string[] PictureWords(int level) =>
            level == 0 ? PictureClues : Array.ConvertAll(PictureSets[level - 1], i => PictureSubjects[i].word);

        internal static VisualElement PictureArt(int level, int word)
        {
            int index = level == 0 ? word : PictureSets[level - 1][word];
            return PictureSubjects[index].icon is TrailIcon icon ? new TrailGlyph(icon) : new TrailArt(index, true);
        }

        private static int[][] MakeSets(int subjectCount, int count, int seed)
        {
            var random = new Random(seed);
            var sets = new int[count][];
            var used = new HashSet<int> { 15 };
            for (int i = 0; i < count; i++)
            {
                int mask;
                do
                {
                    mask = 0;
                    var options = new List<int>(subjectCount);
                    for (int j = 0; j < subjectCount; j++) options.Add(j);
                    var picked = new int[4];
                    for (int j = 0; j < picked.Length; j++)
                    {
                        int next = random.Next(options.Count);
                        picked[j] = options[next];
                        mask |= 1 << picked[j];
                        options.RemoveAt(next);
                    }
                    Array.Sort(picked);
                    sets[i] = picked;
                } while (!used.Add(mask));
            }
            return sets;
        }
    }
}
