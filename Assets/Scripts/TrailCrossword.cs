using System;
using System.Collections.Generic;

namespace WordPuzzle
{
    internal sealed class TrailCrossword
    {
        private static readonly (string answer, string en, string vi)[] Words =
        {
            ("APPLE", "Orchard fruit used in pies", "Quả táo dùng làm bánh"),
            ("BREAD", "Baked loaf", "Ổ bánh mì"),
            ("CLOUD", "Visible mass of water droplets in the sky", "Đám mây trên trời"),
            ("TIGER", "Striped big cat", "Mèo lớn có vằn"),
            ("ZEBRA", "Striped animal of the savanna", "Động vật sọc đen trắng ở đồng cỏ"),
            ("RIVER", "Flowing waterway", "Dòng nước lớn chảy ra biển"),
            ("SHELL", "Hard covering of a clam", "Vỏ cứng của con nghêu"),
            ("PIANO", "Keyboard instrument with pedals", "Nhạc cụ phím có bàn đạp"),
            ("STONE", "Small piece of rock", "Mảnh đá nhỏ"),
            ("FLAME", "Visible part of a fire", "Ngọn lửa"),
            ("LEMON", "Sour yellow citrus fruit", "Quả chanh vàng có vị chua"),
            ("HONEY", "Sweet food made by bees", "Chất ngọt do ong làm ra"),
            ("TRAIN", "Railway vehicle", "Phương tiện chạy trên đường ray"),
            ("SNAIL", "Slow mollusk that carries its shell", "Loài thân mềm mang vỏ, bò chậm"),
            ("GRAPE", "Small fruit that grows in bunches", "Quả nhỏ mọc thành chùm"),
            ("PEAR", "Fruit with a narrow top", "Quả có phần cổ hẹp, đáy tròn"),
            ("BOAT", "Small vessel for traveling on water", "Phương tiện nhỏ đi trên nước"),
            ("SAND", "Tiny grains found on a beach", "Hạt nhỏ phủ bãi biển"),
            ("WIND", "Moving air", "Không khí chuyển động"),
            ("GOAT", "Farm animal that bleats", "Gia súc có sừng và kêu be be"),
            ("FROG", "Amphibian that hops and croaks", "Loài lưỡng cư biết nhảy và kêu ộp ộp"),
            ("TENT", "Portable camping shelter", "Chỗ trú bằng vải khi cắm trại"),
            ("LAKE", "Inland body of water", "Vùng nước lớn nằm trong đất liền"),
            ("LAMP", "Device that lights a room", "Vật dùng để chiếu sáng căn phòng"),
            ("BELL", "Metal object that rings when struck", "Vật kim loại phát tiếng ngân khi gõ"),
            ("STAR", "Luminous object in the night sky", "Thiên thể phát sáng trên trời đêm"),
            ("MOON", "Earth's natural satellite", "Vệ tinh tự nhiên của Trái Đất"),
            ("ROPE", "Thick cord used for tying", "Dây thừng dùng để buộc"),
            ("NEST", "Home built by a bird", "Nơi chim làm để đẻ trứng"),
            ("ROSE", "Thorny garden flower", "Hoa vườn có thân gai"),
            ("CANDLE", "Wax light with a wick", "Vật thắp sáng bằng sáp và bấc"),
            ("FOREST", "Large area covered with trees", "Vùng đất rộng có nhiều cây"),
            ("ISLAND", "Land surrounded by water", "Đất được nước bao quanh"),
            ("PENCIL", "Writing tool with a graphite core", "Dụng cụ viết có lõi than chì"),
            ("BASKET", "Woven container with a handle", "Vật đựng đan bằng nan, có quai"),
            ("KETTLE", "Pot for boiling water", "Ấm dùng để đun nước")
        };

        internal static readonly TrailCrossword[] Levels = BuildLevels();
        internal readonly string Grid, Across, AcrossVi, Down, DownVi;
        internal readonly int Columns;
        internal readonly int[] Numbers;
        internal int Rows => Grid.Length / Columns;

        private TrailCrossword(string grid, int columns, int[] numbers, string across, string acrossVi, string down, string downVi)
        {
            Grid = grid;
            Columns = columns;
            Numbers = numbers;
            Across = across;
            AcrossVi = acrossVi;
            Down = down;
            DownVi = downVi;
        }

        private static TrailCrossword[] BuildLevels()
        {
            var levels = new TrailCrossword[TrailContent.SideLevelCount];
            int[] firstNumbers = new int[20];
            firstNumbers[0] = 1;
            firstNumbers[3] = 2;
            firstNumbers[8] = 4;
            firstNumbers[16] = 5;
            levels[0] = new TrailCrossword("CAMPL..AOARSU..TDUNE", 4, firstNumbers,
                "1. Tent site (4) · 4. Rowing tools (4) · 5. Sand hill (4)", "1. Nơi dựng lều (4) · 4. Mái chèo (4) · 5. Đồi cát (4)",
                "1. A patch of water vapor in the sky (5) · 2. Spreadable glue (5)", "1. Đám hơi nước trên trời (5) · 2. Keo dạng sệt (5)");

            var random = new Random(7109);
            var used = new HashSet<(int, int, int)>();
            for (int level = 1, attempts = 0; level < levels.Length; attempts++)
            {
                if (attempts == 20000) throw new InvalidOperationException("Not enough unique crosswords.");
                int across = random.Next(Words.Length);
                int left = random.Next(Words.Length);
                int right = random.Next(Words.Length);
                if (across == left || across == right || left == right) continue;
                var key = (across, Math.Min(left, right), Math.Max(left, right));
                if (used.Contains(key)) continue;

                var puzzle = Build(across, left, right, random);
                if (puzzle == null) continue;
                used.Add(key);
                levels[level++] = puzzle;
            }
            return levels;
        }

        private static TrailCrossword Build(int acrossId, int leftId, int rightId, Random random)
        {
            var across = Words[acrossId];
            var left = Words[leftId];
            var right = Words[rightId];
            var crosses = new List<(int x, int y, int x2, int y2)>();
            for (int x = 0; x < across.answer.Length - 2; x++)
            for (int x2 = x + 2; x2 < across.answer.Length; x2++)
            for (int y = 0; y < left.answer.Length; y++)
            for (int y2 = 0; y2 < right.answer.Length; y2++)
            {
                if (across.answer[x] != left.answer[y] || across.answer[x2] != right.answer[y2]) continue;
                int height = Math.Max(y, y2) + Math.Max(left.answer.Length - y, right.answer.Length - y2);
                if (height <= 8) crosses.Add((x, y, x2, y2));
            }
            if (crosses.Count == 0) return null;

            var cross = crosses[random.Next(crosses.Count)];
            int width = across.answer.Length;
            int acrossRow = Math.Max(cross.y, cross.y2);
            int leftRow = acrossRow - cross.y;
            int rightRow = acrossRow - cross.y2;
            int rows = Math.Max(leftRow + left.answer.Length, rightRow + right.answer.Length);
            var grid = new string('.', rows * width).ToCharArray();
            across.answer.CopyTo(0, grid, acrossRow * width, width);
            for (int i = 0; i < left.answer.Length; i++) grid[(leftRow + i) * width + cross.x] = left.answer[i];
            for (int i = 0; i < right.answer.Length; i++) grid[(rightRow + i) * width + cross.x2] = right.answer[i];

            int acrossStart = acrossRow * width;
            int leftStart = leftRow * width + cross.x;
            int rightStart = rightRow * width + cross.x2;
            if (rightStart < leftStart)
            {
                (leftStart, rightStart) = (rightStart, leftStart);
                (left, right) = (right, left);
            }
            int[] starts = { acrossStart, leftStart, rightStart };
            Array.Sort(starts);
            var numbers = new int[grid.Length];
            int number = 0;
            foreach (int start in starts)
                if (numbers[start] == 0) numbers[start] = ++number;

            string Clue(int cell, string hint, string word) => $"{numbers[cell]}. {hint} ({word.Length})";
            return new TrailCrossword(new string(grid), width, numbers,
                Clue(acrossStart, across.en, across.answer), Clue(acrossStart, across.vi, across.answer),
                Clue(leftStart, left.en, left.answer) + " · " + Clue(rightStart, right.en, right.answer),
                Clue(leftStart, left.vi, left.answer) + " · " + Clue(rightStart, right.vi, right.answer));
        }
    }
}
