using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    public sealed partial class WordGame
    {
        private void OfferBoosterAd(TrailIcon booster, Action apply)
        {
            if (!trailAds.RewardsEnabled)
            {
                ShowBoardFeedback(L("You need more coins. Open the shop.", "Bạn cần thêm xu. Mở cửa hàng để xem."));
                return;
            }

            var name = booster switch
            {
                TrailIcon.Hint => L("Hint", "Gợi ý"),
                TrailIcon.Burst => L("Burst Hint", "Gợi ý x3"),
                _ => L("Wind", "Gió")
            };
            var body = OpenModal(L("Not enough coins", "Không đủ xu"), fitContent: true);
            var offer = modal;
            var currentBoard = board;
            var run = progress;
            IconEntry(body, booster, name, L($"Watch one ad to use {name} now.", $"Xem một quảng cáo để dùng {name} ngay."));
            var status = Text(body, "body", "");
            status.style.display = DisplayStyle.None;
            ActionButton(body, "primary", L("Watch ad", "Xem quảng cáo"), () =>
            {
                offer.SetEnabled(false);
                status.style.display = DisplayStyle.None;
                trailAds.ShowReward(null, granted =>
                {
                    if (modal != offer || board != currentBoard || progress != run) return;
                    offer.SetEnabled(true);
                    if (granted)
                    {
                        CloseModal(false);
                        apply();
                    }
                    else
                    {
                        status.text = L("Ad unavailable or incomplete.", "Quảng cáo chưa có hoặc chưa xem hết.");
                        status.style.display = DisplayStyle.Flex;
                    }
                });
            });
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private const int VideoRewardGold = 25;

        private void AddShopAds(VisualElement body, Label balance)
        {
            string label = L("Watch ad · +25", "Xem quảng cáo · +25 xu");
            var status = Text(body, "shop-availability", "");
            status.style.display = DisplayStyle.None;
            Button button = null;
            button = ActionButton(body, "secondary", label, () =>
            {
                button.SetEnabled(false);
                status.style.display = DisplayStyle.None;
                trailAds.ShowReward(() =>
                {
                    profile.coins += VideoRewardGold;
                    balance.text = profile.coins.ToString();
                    screenView.Q<TrailIconButton>(className: "wallet")?.SetValue(balance.text);
                    trailAudio.PlayCoins();
                    Save();
                }, granted =>
                {
                    button.SetEnabled(true);
                    if (granted) return;
                    status.text = L("Video unavailable or incomplete.", "Video chưa có hoặc chưa xem hết.");
                    status.style.display = DisplayStyle.Flex;
                });
            });
            button.style.display = trailAds.RewardsEnabled ? DisplayStyle.Flex : DisplayStyle.None;

            var slot = Add<VisualElement>(body, "shop-ad-space");
            slot.style.flexShrink = 0;
            var viewport = modal.Q<TrailScrollView>(className: "modal-content").contentViewport;
            slot.schedule.Execute(() =>
            {
                button.style.display = trailAds.RewardsEnabled ? DisplayStyle.Flex : DisplayStyle.None;
                float panelHeight = root.worldBound.height;
                if (panelHeight <= 0) return;
                float pixelsPerUnit = Screen.height / panelHeight;
                var size = trailAds.ShopAdSize / pixelsPerUnit;
                bool fits = size.y > 0 && body.worldBound.width >= size.x && viewport.worldBound.height >= size.y;
                slot.style.height = fits ? size.y : 0;
                var rect = slot.worldBound;
                var view = viewport.worldBound;
                bool visible = fits && rect.height >= size.y - 1 && rect.yMin >= view.yMin - 1 && rect.yMax <= view.yMax + 1;
                trailAds.SetShopAdSlot(visible
                    ? new Rect(rect.position * pixelsPerUnit, rect.size * pixelsPerUnit)
                    : default);
            }).Every(150);
        }
#endif
    }
}
