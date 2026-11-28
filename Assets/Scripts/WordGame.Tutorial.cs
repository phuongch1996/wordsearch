using System.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    public sealed partial class WordGame
    {
        private VisualElement swipeGuide;
        private Label swipeGuideNote;
        private TrailIconButton rotateButton;
        private TrailIcon? guidedControl;
        private VisualElement controlArrow;

        private void PointToControl(TrailIcon icon, TrailIconButton button)
        {
            ClearControlGuide();
            guidedControl = icon;
            button.AddToClassList("tutorial-pointed");
            var arrow = Add<VisualElement>(button, "tutorial-control-arrow");
            arrow.pickingMode = PickingMode.Ignore;
            arrow.Add(new TrailGlyph(TrailIcon.Next, Color.white));
            controlArrow = arrow;
            arrow.schedule.Execute(() =>
            {
                float lift = -6f * (.5f + .5f * Mathf.Sin(Time.unscaledTime * 8f));
                arrow.style.translate = new Translate(0, lift, 0);
            }).Every(25);
        }

        private void ClearControlGuide()
        {
            controlArrow?.parent?.RemoveFromClassList("tutorial-pointed");
            controlArrow?.RemoveFromHierarchy();
            controlArrow = null;
            guidedControl = null;
        }

        private static int TrialBit(TrailIcon icon) => icon switch
        {
            TrailIcon.Hint => 1,
            TrailIcon.Burst => 2,
            TrailIcon.Wind => 4,
            _ => 0
        };

        private void ShowControlUnlockTutorial()
        {
            (TrailIcon icon, TrailIconButton button, string title, string description, bool canTry) unlock =
                (progress.level + 1) switch
            {
                RotateLevel when !profile.rotateTutorialSeen => (TrailIcon.Rotate, rotateButton, L("Rotate the board", "Xoay bảng"),
                    L("Turn the board 180°. Found words stay marked.", "Xoay bảng 180°. Các từ đã tìm vẫn được đánh dấu."), true),
                HintLevel when !profile.hintTutorialSeen => (TrailIcon.Hint, hintButton, L("Hint unlocked", "Đã mở Gợi ý"),
                    L("Reveal the first letter of a word.", "Hiện chữ cái đầu của một từ."), AvailableHints() != 0),
                BurstLevel => (TrailIcon.Burst, burstButton, L("Burst Hint unlocked", "Đã mở Gợi ý x3"),
                    L("Reveal the first letters of up to three words.", "Hiện chữ cái đầu của tối đa ba từ."), AvailableHints() != 0),
                WindLevel => (TrailIcon.Wind, windButton, L("Wind unlocked", "Đã mở Gió"),
                    L("Hide extra letters.", "Ẩn chữ cái thừa."), !progress.wind),
                _ => default
            };
            if (unlock.button == null) return;
            int bit = TrialBit(unlock.icon);
            if (((profile.boosterTutorialsSeen | profile.boosterTrialsUsed) & bit) != 0) return;

            var card = OpenModal(unlock.title, dismissible: false, fitContent: true);
            IconEntry(card, unlock.icon, unlock.title, unlock.description);
            if (unlock.canTry)
                ActionButton(card, "primary", L("Try it", "Thử ngay"), () =>
                {
                    CloseModal();
                    PointToControl(unlock.icon, unlock.button);
                    RefreshBoosterLabels();
                });
            ActionButton(card, "secondary", L("Got it", "Đã hiểu"), () =>
            {
                if (unlock.icon == TrailIcon.Rotate) profile.rotateTutorialSeen = true;
                else profile.boosterTutorialsSeen |= bit;
                Save();
                CloseModal();
            });
        }

        private void FinishBoosterTrial(TrailIcon icon)
        {
            profile.boosterTrialsUsed |= TrialBit(icon);
            ClearControlGuide();
        }

        private void RefreshBoosterLabels()
        {
            SetBoosterLabel(hintButton, TrailIcon.Hint, L("Hint", "Gợi ý"), HintPrice, HintUses);
            SetBoosterLabel(burstButton, TrailIcon.Burst, L("Burst hint", "Gợi ý x3"), BurstPrice, profile.freeBurstUsed ? 0 : 1);
            windButton.SetIcon(progress.wind ? TrailIcon.Check : TrailIcon.Wind);
            if (progress.wind)
            {
                windButton.SetValue(profile.freeWindUsed ? "" : "1");
                windButton.tooltip = L("Wind used", "Đã dùng Gió");
            }
            else
                SetBoosterLabel(windButton, TrailIcon.Wind, L("Wind", "Gió"), WindPrice, profile.freeWindUsed ? 0 : 1);
        }

        private int HintUses => (profile.freeHintUsed ? 0 : 1) + profile.purchasedHints;

        private void SetBoosterLabel(TrailIconButton button, TrailIcon symbol, string name, int price, int uses)
        {
            bool trial = guidedControl == symbol;
            button.SetValue(trial ? L("FREE", "THỬ") : uses > 0 ? uses.ToString() : price.ToString(), !trial && uses == 0);
            string detail = trial ? L("Free trial", "Thử miễn phí") : uses > 0 ? L($"{uses} left", $"còn {uses} lượt")
                : L($"{price} coins", $"{price} xu");
            button.tooltip = $"{name} · {detail}";
        }

        private void ShowFirstSwipeGuide()
        {
            var guide = Add<VisualElement>(board, "swipe-guide");
            guide.pickingMode = PickingMode.Ignore;
            guide.generateVisualContent += DrawGuideHand;
            swipeGuide = guide;

            swipeGuideNote = Text(boardSlot, "swipe-guide-note",
                L("Swipe across the letters to find your first word.", "Vuốt qua các chữ cái để tìm từ đầu tiên."));
            swipeGuideNote.pickingMode = PickingMode.Ignore;
            targets[0].AddToClassList("tutorial-target");
            board.MarkDirtyRepaint();

            var path = puzzle.Paths[0];
            StartCoroutine(AnimateGuideHand(guide, path.start, path.end));
        }

        private void ClearFirstSwipeGuide()
        {
            if (swipeGuide == null) return;
            swipeGuide.RemoveFromHierarchy();
            swipeGuideNote.RemoveFromHierarchy();
            swipeGuide = null;
            swipeGuideNote = null;
        }

        private IEnumerator AnimateGuideHand(VisualElement guide, Vector2 from, Vector2 to)
        {
            float started = Time.unscaledTime;
            while (guide.panel != null)
            {
                float phase = Mathf.Repeat(Time.unscaledTime - started, 2f);
                float swipe = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.25f, 1.33f, phase));
                float size = board.layout.width / puzzle.Size;
                Vector2 location = (Vector2.Lerp(from, to, swipe) + Vector2.one * .5f) * size - new Vector2(12, 8);
                guide.style.opacity = activePointer >= 0 || modal != null ? 0f :
                    Mathf.Min(Mathf.Clamp01(phase * 10f), Mathf.InverseLerp(1.85f, 1.55f, phase));
                if (float.IsFinite(size) && size > 0)
                    guide.style.translate = new Translate(location.x, location.y, 0);
                yield return null;
            }
        }

        private static void DrawGuideHand(MeshGenerationContext context)
        {
            var painter = context.painter2D;
            painter.fillColor = new Color(1f, .82f, .37f);
            painter.strokeColor = new Color(.27f, .22f, .13f);
            painter.lineWidth = 1.6f;
            painter.BeginPath();
            painter.MoveTo(new Vector2(9, 20));
            painter.LineTo(new Vector2(9, 8));
            painter.QuadraticCurveTo(new Vector2(12, 1), new Vector2(16, 8));
            painter.LineTo(new Vector2(16, 17));
            painter.QuadraticCurveTo(new Vector2(19, 14), new Vector2(21, 18));
            painter.QuadraticCurveTo(new Vector2(25, 16), new Vector2(26, 21));
            painter.QuadraticCurveTo(new Vector2(32, 19), new Vector2(32, 26));
            painter.LineTo(new Vector2(30, 33));
            painter.QuadraticCurveTo(new Vector2(27, 39), new Vector2(19, 38));
            painter.QuadraticCurveTo(new Vector2(14, 38), new Vector2(10, 32));
            painter.LineTo(new Vector2(4, 24));
            painter.QuadraticCurveTo(new Vector2(3, 19), new Vector2(9, 20));
            painter.ClosePath();
            painter.Fill();
            painter.Stroke();
        }
    }
}
