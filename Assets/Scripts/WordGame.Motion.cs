using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    public sealed partial class WordGame
    {
        private const float ScreenMotionDuration = .22f;
        private const float FireworksDuration = 1.12f;
        private Coroutine screenMotion;
        private VisualElement wordSparks;
        private Label swipeWord, solvedWord;

        private void AnimateScreen(int direction)
        {
            if (screenMotion != null) StopCoroutine(screenMotion);
            screenMotion = StartCoroutine(SlideIn(direction));
        }

        private IEnumerator SlideIn(int direction)
        {
            float start = Time.unscaledTime;
            float time;
            do
            {
                time = Mathf.Clamp01((Time.unscaledTime - start) / ScreenMotionDuration);
                float remaining = Mathf.Pow(1f - time, 3f);
                screenView.style.translate = new Translate(24f * direction * remaining, 0, 0);
                screenView.style.opacity = 1f - .42f * remaining;
                yield return null;
            } while (time < 1f);

            screenView.style.translate = StyleKeyword.Null;
            screenView.style.opacity = StyleKeyword.Null;
            screenMotion = null;
        }

        private void SparkleWord(Vector2Int firstCell, Vector2Int lastCell, Color color)
        {
            const float duration = .38f;
            Vector2 first = (Vector2)DisplayCell(firstCell) + Vector2.one * .5f;
            Vector2 last = (Vector2)DisplayCell(lastCell) + Vector2.one * .5f;
            int steps = Mathf.Max(Mathf.Abs(lastCell.x - firstCell.x), Mathf.Abs(lastCell.y - firstCell.y));
            float delay = steps > 0 ? Mathf.Min(.075f, .26f / steps) : 0f;
            var flashes = new TrailSparks.Burst[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                Vector2 cell = Vector2.Lerp(first, last, steps == 0 ? 0f : (float)i / steps);
                flashes[i] = new TrailSparks.Burst(cell / puzzle.Size, color, i * delay, duration,
                    .34f / puzzle.Size, i == steps ? 2 : 1, twinkle: true);
            }
            wordSparks?.RemoveFromHierarchy();
            wordSparks = new TrailSparks(steps * delay + duration, flashes);
            wordSparks.AddToClassList("word-sparks");
            board.Add(wordSparks);
        }

        private void CelebrateWord(int word, Vector2Int firstCell, Vector2Int lastCell)
        {
            SparkleWord(firstCell, lastCell, WordColors[word]);
            solvedWord?.RemoveFromHierarchy();
            var bubble = Text(boardSlot, "swipe-word", puzzle.Words[word]);
            bubble.AddToClassList("solved-word");
            bubble.pickingMode = PickingMode.Ignore;
            bubble.style.top = board.layout.y - 17f;
            bubble.style.backgroundColor = WordColors[word];
            solvedWord = bubble;
            StartCoroutine(CollectWord(bubble, targets[word]));
        }

        private void UpdateSwipeWord()
        {
            string word = activePointer >= 0 && validEnd && start != end ? puzzle.Read(start, end) : "";
            if (word.Length == 0)
            {
                if (swipeWord != null) swipeWord.style.display = DisplayStyle.None;
                return;
            }
            if (swipeWord == null)
            {
                swipeWord = Text(boardSlot, "swipe-word", word);
                swipeWord.pickingMode = PickingMode.Ignore;
            }
            swipeWord.text = word;
            swipeWord.style.top = board.layout.y - 17f;
            swipeWord.style.display = DisplayStyle.Flex;
        }

        private IEnumerator CollectWord(Label bubble, VisualElement chip)
        {
            const float hold = .24f, travel = .43f;
            // The target list can reflow when a picture or clue changes into a word.
            yield return null;
            while (bubble.panel != null && chip.panel != null &&
                (!(bubble.layout.width > 0) || !(chip.layout.width > 0)))
                yield return null;
            if (bubble.panel == null || chip.panel == null)
            {
                bubble.RemoveFromHierarchy();
                if (solvedWord == bubble) solvedWord = null;
                yield break;
            }
            Vector2 offset = chip.worldBound.center - bubble.worldBound.center;
            float started = Time.unscaledTime;
            while (bubble.panel != null && chip.panel != null)
            {
                float elapsed = Time.unscaledTime - started;
                float t = Mathf.Clamp01((elapsed - hold) / travel);
                float eased = Mathf.SmoothStep(0, 1, t);
                var position = offset * eased;
                bubble.style.translate = new Translate(position.x, position.y, 0);
                float scale = elapsed < hold ? 1f + .12f * Mathf.Sin(Mathf.PI * elapsed / hold) : 1f - .32f * eased;
                bubble.style.scale = new Scale(new Vector3(scale, scale, 1));
                bubble.style.opacity = 1f - Mathf.InverseLerp(.68f, 1f, t);
                if (t >= 1) break;
                yield return null;
            }
            bool reachedChip = bubble.panel != null && chip.panel != null;
            bubble.RemoveFromHierarchy();
            if (solvedWord == bubble) solvedWord = null;
            if (reachedChip) yield return PulseWord(chip);
        }

        private static IEnumerator PulseWord(VisualElement chip)
        {
            const float duration = .34f;
            float started = Time.unscaledTime;
            while (chip.panel != null)
            {
                float progress = Mathf.Clamp01((Time.unscaledTime - started) / duration);
                float size = 1f + Mathf.Sin(progress * Mathf.PI) * .24f;
                chip.style.scale = new Scale(new Vector3(size, size, 1));
                if (progress >= 1f) break;
                yield return null;
            }
            chip.style.scale = StyleKeyword.Null;
        }

        private IEnumerator PlayCompletion(VisualElement completedScreen, bool won, Action showResult)
        {
            // Give the completed board a frame before the first burst.
            yield return null;
            if (completedScreen.panel == null) yield break;

            var fireworks = new TrailSparks(FireworksDuration,
                new TrailSparks.Burst(new Vector2(.24f, .33f), new Color(1f, .72f, .23f), 0, .78f, .32f, 26),
                new TrailSparks.Burst(new Vector2(.76f, .40f), new Color(.37f, .90f, .93f), .12f, .80f, .28f, 24),
                new TrailSparks.Burst(new Vector2(.48f, .58f), new Color(1f, .49f, .65f), .25f, .79f, .37f, 30),
                new TrailSparks.Burst(new Vector2(.52f, .24f), new Color(.83f, .99f, .54f), .42f, .69f, .27f, 23));
            fireworks.AddToClassList("victory-fireworks");
            screenView.Add(fireworks);
            trailAudio.PlayResult(won);
            yield return new WaitForSecondsRealtime(FireworksDuration);
            fireworks.RemoveFromHierarchy();
            if (completedScreen.panel != null) showResult();
        }
    }

    internal sealed class TrailSparks : VisualElement
    {
        internal readonly struct Burst
        {
            internal readonly Vector2 Center;
            internal readonly Color Color;
            internal readonly float Delay, Duration, Radius;
            internal readonly int Count;
            internal readonly bool Twinkle;

            internal Burst(Vector2 center, Color color, float delay, float duration, float radius, int count, bool twinkle = false)
            {
                Center = center;
                Color = color;
                Delay = delay;
                Duration = duration;
                Radius = radius;
                Count = count;
                Twinkle = twinkle;
            }
        }

        private readonly Burst[] bursts;
        private readonly float started = Time.unscaledTime;

        internal TrailSparks(float lifetime, params Burst[] bursts)
        {
            this.bursts = bursts;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.top = style.bottom = style.left = style.right = 0;
            generateVisualContent += Draw;
            schedule.Execute(MarkDirtyRepaint).Every(16).Until(() => Time.unscaledTime - started >= lifetime);
            schedule.Execute(RemoveFromHierarchy).StartingIn(Mathf.CeilToInt(lifetime * 1000f));
        }

        private void Draw(MeshGenerationContext context)
        {
            float time = Time.unscaledTime - started;
            Vector2 size = contentRect.size;
            float scale = Mathf.Min(size.x, size.y);
            if (scale <= 0) return;
            var painter = context.painter2D;
            painter.lineCap = LineCap.Round;
            foreach (var burst in bursts)
            {
                float progress = (time - burst.Delay) / burst.Duration;
                if (progress < 0 || progress >= 1) continue;

                float radius = burst.Radius * scale;
                Vector2 center = Vector2.Scale(size, burst.Center);
                if (burst.Twinkle)
                {
                    float pulse = Mathf.Sin(progress * Mathf.PI);
                    DrawStar(painter, center + new Vector2(.74f, -.72f - .28f * progress) * radius,
                        radius * (.28f + .42f * pulse), burst.Color, pulse);
                    if (burst.Count > 1)
                        DrawStar(painter, center + new Vector2(-.87f, .69f) * radius, radius * .36f, burst.Color, pulse);
                    continue;
                }

                float spread = 1f - Mathf.Pow(1f - progress, 2f);
                Vector2 drop = Vector2.up * (radius * progress * progress * .32f);
                for (int i = 0; i < burst.Count; i++)
                {
                    float angle = (i + .18f * (i % 3)) * 2f * Mathf.PI / burst.Count + burst.Delay;
                    Vector2 ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (radius * (.55f + .45f * ((i * 7) % 11) / 10f));
                    Vector2 tip = center + ray * spread + drop;
                    Vector2 tail = tip - ray * Mathf.Min(spread, .19f * (1f - progress));
                    Color light = Color.Lerp(burst.Color, Color.white, i % 3 == 0 ? .72f : .10f);
                    light.a = Mathf.SmoothStep(1f, 0f, progress);
                    painter.strokeColor = light;
                    painter.lineWidth = (i % 3 == 0 ? 3.5f : 2.1f) * (1f - .45f * progress);
                    painter.BeginPath();
                    painter.MoveTo(tail);
                    painter.LineTo(tip);
                    painter.Stroke();
                }
            }
        }

        private static void DrawStar(Painter2D painter, Vector2 center, float radius, Color color, float opacity)
        {
            Color light = Color.Lerp(color, Color.white, .83f);
            light.a = opacity;
            painter.fillColor = light;
            painter.strokeColor = new Color(.44f, .32f, .16f, opacity * .65f);
            painter.lineWidth = 1f;
            float waist = radius * .23f;
            painter.BeginPath();
            painter.MoveTo(center + Vector2.down * radius);
            painter.LineTo(center + new Vector2(waist, -waist));
            painter.LineTo(center + Vector2.right * radius);
            painter.LineTo(center + new Vector2(waist, waist));
            painter.LineTo(center + Vector2.up * radius);
            painter.LineTo(center + new Vector2(-waist, waist));
            painter.LineTo(center + Vector2.left * radius);
            painter.LineTo(center + new Vector2(-waist, -waist));
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }
    }
}
