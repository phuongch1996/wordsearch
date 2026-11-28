using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace WordPuzzle
{
    public sealed class Puzzle
    {
        public static readonly (string theme, string[] words)[] Levels =
            Array.ConvertAll(TrailCampaign.Levels, level => (level.theme, level.words));

        private static readonly Vector2Int[] Directions =
        {
            new(1, 0), new(0, 1), new(1, 1), new(-1, 0),
            new(0, -1), new(-1, -1), new(-1, 1), new(1, -1)
        };

        public readonly string Theme;
        public readonly string[] Words;
        public readonly int Size;
        public readonly char[] Letters;
        public readonly (Vector2Int start, Vector2Int end)[] Paths;

        public Puzzle(int level) : this(
            Levels[level].theme, Levels[level].words,
            TrailCampaign.BoardSize(level),
            42041 + level * 1619, level == 0 ? 2 : level == 1 ? 3 : Directions.Length,
            uniqueTargets: level >= TrailExpansion.FirstLevelIndex)
        {
        }

        public Puzzle(string theme, string[] words, int size, int seed, int directionCount = 8, bool uniqueTargets = false)
        {
            Theme = theme;
            Words = words;
            Size = size;
            Letters = new char[Size * Size];
            Paths = new (Vector2Int, Vector2Int)[Words.Length];
            var random = new Random(seed);

            var order = new List<int>();
            for (int i = 0; i < Words.Length; i++) order.Add(i);
            order.Sort((a, b) => Words[b].Length.CompareTo(Words[a].Length));

            bool placedAll = false;
            for (int attempt = 0; attempt < 100 && !placedAll; attempt++)
            {
                Array.Clear(Letters, 0, Letters.Length);
                placedAll = true;
                foreach (int word in order)
                {
                    if (Place(word, directionCount, random)) continue;
                    placedAll = false;
                    break;
                }

                if (!placedAll) continue;
                for (int i = 0; i < Letters.Length; i++)
                    if (Letters[i] == '\0') Letters[i] = (char)('A' + random.Next(26));
                if (uniqueTargets && HasExtraTargetPath()) placedAll = false;
            }

            if (!placedAll) throw new InvalidOperationException($"Could not generate puzzle: {theme} (seed {seed}).");
        }

        private bool HasExtraTargetPath()
        {
            for (int i = 0; i < Words.Length; i++)
            {
                string word = Words[i];
                var path = Paths[i];
                for (int cell = 0; cell < Letters.Length; cell++)
                {
                    if (Letters[cell] != word[0]) continue;
                    var start = new Vector2Int(cell % Size, cell / Size);
                    foreach (var direction in Directions)
                    {
                        var end = start + direction * (word.Length - 1);
                        if (!Contains(end) || (start == path.start && end == path.end) ||
                            (start == path.end && end == path.start)) continue;

                        int letter = 1;
                        while (letter < word.Length && Letters[Index(start + direction * letter)] == word[letter])
                            letter++;
                        if (letter == word.Length) return true;
                    }
                }
            }
            return false;
        }

        private bool Place(int wordIndex, int directionCount, Random random)
        {
            string word = Words[wordIndex];
            var compatible = new List<(Vector2Int start, Vector2Int end)>();
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            for (int d = 0; d < directionCount; d++)
            {
                var start = new Vector2Int(x, y);
                var direction = Directions[d];
                var end = start + direction * (word.Length - 1);
                if (!Contains(end)) continue;

                int offset = 0;
                while (offset < word.Length)
                {
                    char existing = Letters[Index(start + direction * offset)];
                    if (existing != '\0' && existing != word[offset]) break;
                    offset++;
                }

                if (offset == word.Length) compatible.Add((start, end));
            }

            if (compatible.Count == 0) return false;
            var path = compatible[random.Next(compatible.Count)];
            Paths[wordIndex] = path;
            var step = Step(path.end - path.start);
            for (int i = 0; i < word.Length; i++) Letters[Index(path.start + step * i)] = word[i];
            return true;
        }

        public bool Contains(Vector2Int cell) =>
            cell.x >= 0 && cell.x < Size && cell.y >= 0 && cell.y < Size;

        public int Index(Vector2Int cell) => cell.y * Size + cell.x;

        public static bool IsLine(Vector2Int delta) =>
            delta.x == 0 || delta.y == 0 || Math.Abs(delta.x) == Math.Abs(delta.y);

        private static Vector2Int Step(Vector2Int delta) => new(Math.Sign(delta.x), Math.Sign(delta.y));

        public string Read(Vector2Int start, Vector2Int end)
        {
            var delta = end - start;
            if (!Contains(start) || !Contains(end) || !IsLine(delta)) return string.Empty;
            var length = Math.Max(Math.Abs(delta.x), Math.Abs(delta.y)) + 1;
            var chars = new char[length];
            var step = Step(delta);
            for (int i = 0; i < length; i++) chars[i] = Letters[Index(start + step * i)];
            return new string(chars);
        }

        public int Match(Vector2Int start, Vector2Int end)
        {
            int forward = Array.IndexOf(Words, Read(start, end));
            return forward >= 0 ? forward : Array.IndexOf(Words, Read(end, start));
        }
    }
}
