using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Purchasing;
using UnityEngine.UIElements;

namespace WordPuzzle
{
    public sealed partial class WordGame
    {
        private const string NoAdsProductId = "no_ads_3_hints";
        private const string CoinsProductId = "coins_1000";
        private const int CoinsPerPurchase = 1000;
        private const int HintsPerNoAds = 3;
#if UNITY_IOS
        private const string PurchaseStoreName = AppleAppStore.Name;
#else
        private const string PurchaseStoreName = GooglePlay.Name;
#endif

        private StoreController purchaseStore;
        private bool loadingPurchases, purchaseInProgress, purchasesReady, restoringPurchases;
        private string purchaseMessage = "";

        private TrailProfile PurchasesProfile
        {
            get
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                return profileBeforeTest ?? profile;
#else
                return profile;
#endif
            }
        }

        private void AddShopPurchases(VisualElement body, VisualElement noAds, VisualElement gold)
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (TestMode)
            {
                Text(noAds, "shop-availability", L("Purchases disabled in Test Mode", "Tắt mua hàng trong Chế độ test"));
                Text(gold, "shop-availability", L("Purchases disabled in Test Mode", "Tắt mua hàng trong Chế độ test"));
                return;
            }
#endif
            var removeAds = ActionButton(noAds, "secondary", "", () => BuyProduct(NoAdsProductId));
            var buyCoins = ActionButton(gold, "secondary", "", () => BuyProduct(CoinsProductId));
            AddRestorePurchasesButton(body);

            void Refresh()
            {
                UpdatePurchaseButton(removeAds, NoAdsProductId, profile.noAds);
                UpdatePurchaseButton(buyCoins, CoinsProductId, false);
            }

            LoadPurchases(false);
            Refresh();
            body.schedule.Execute(Refresh).Every(150);
        }

        private void AddRestorePurchasesButton(VisualElement body)
        {
            string caption = L("Restore purchases", "Khôi phục giao dịch");
            var restore = IconButton(body, "secondary", TrailIcon.Restart, caption, () => LoadPurchases(true), caption);
            restore.name = "restore-purchases";
            var status = Text(body, "shop-availability", "");
            void Refresh()
            {
                restore.SetEnabled(!loadingPurchases && !purchaseInProgress);
                status.text = restoringPurchases ? L("Restoring…", "Đang khôi phục…") : purchaseMessage;
                status.style.display = string.IsNullOrEmpty(status.text) ? DisplayStyle.None : DisplayStyle.Flex;
            }
            Refresh();
            body.schedule.Execute(Refresh).Every(150);
        }

        private void UpdatePurchaseButton(Button button, string id, bool owned)
        {
            var product = purchaseStore?.GetProductById(id);
            string price = product?.metadata?.localizedPriceString;
            bool available = purchasesReady && product?.availableToPurchase == true && !string.IsNullOrEmpty(price);
            button.text = owned ? L("Active", "Đã kích hoạt")
                : loadingPurchases ? L("Loading…", "Đang tải…")
                : available ? price : L("Unavailable", "Chưa khả dụng");
            button.SetEnabled(available && !owned && !loadingPurchases && !purchaseInProgress);
        }

        private async void LoadPurchases(bool restore)
        {
            if (loadingPurchases || purchaseInProgress || (!restore && purchasesReady)) return;
            loadingPurchases = true;
            restoringPurchases = restore;
            purchaseMessage = "";
            try
            {
                if (purchaseStore == null)
                {
                    purchaseStore = UnityIAPServices.StoreController(PurchaseStoreName);
                    purchaseStore.ProcessPendingOrdersOnPurchasesFetched(false);
                    purchaseStore.OnStoreDisconnected += StoreDisconnected;
                    purchaseStore.OnProductsFetched += ProductsFetched;
                    purchaseStore.OnProductsFetchFailed += ProductsFailed;
                    purchaseStore.OnPurchasesFetched += PurchasesFetched;
                    purchaseStore.OnPurchasesFetchFailed += PurchasesFailed;
                    purchaseStore.OnPurchasePending += ProcessPurchase;
                    purchaseStore.OnPurchaseFailed += PurchaseFailed;
                    purchaseStore.OnPurchaseDeferred += PurchaseDeferred;
                    purchaseStore.OnPurchaseConfirmed += PurchaseConfirmed;
                }
                await purchaseStore.Connect();
                if (!this || !loadingPurchases) return;
#if UNITY_IOS
                if (restore && purchasesReady)
                {
                    FetchOrRestorePurchases();
                    return;
                }
#endif
                purchaseStore.FetchProductsWithNoRetries(new List<ProductDefinition>
                    {
                        new ProductDefinition(NoAdsProductId, ProductType.NonConsumable),
                        new ProductDefinition(CoinsProductId, ProductType.Consumable)
                    });
            }
            catch (Exception error)
            {
                if (!this) return;
                Debug.LogWarning("Word Search Billing: " + error.GetType().Name);
                StoreUnavailable();
            }
        }

        private void StoreDisconnected(StoreConnectionFailureDescription _) => StoreUnavailable();
        private void ProductsFailed(ProductFetchFailed _) => StoreUnavailable();
        private void PurchasesFailed(PurchasesFetchFailureDescription _) => StoreUnavailable();

        private void StoreUnavailable()
        {
            if (purchaseInProgress) trailAds.FinishStorePurchase();
            loadingPurchases = restoringPurchases = purchaseInProgress = purchasesReady = false;
            purchaseMessage = L("The store is unavailable. Try again.", "Cửa hàng chưa khả dụng. Hãy thử lại.");
        }

        private void ProductsFetched(List<Product> _) => FetchOrRestorePurchases();

        private void FetchOrRestorePurchases()
        {
#if UNITY_IOS
            if (restoringPurchases)
            {
                purchaseStore.RestoreTransactions((success, _) =>
                {
                    if (this && !success) StoreUnavailable();
                });
                return;
            }
#endif
            purchaseStore.FetchPurchases();
        }

        private static bool IsNoAdsOrder(Order order) =>
            order.CartOrdered.Items().Any(item => item.Product.definition.id == NoAdsProductId);

        private void PurchasesFetched(Orders orders)
        {
            bool ownsNoAds = orders.ConfirmedOrders.Any(IsNoAdsOrder) || orders.PendingOrders.Any(IsNoAdsOrder);
            var account = PurchasesProfile;
            if (orders.ConfirmedOrders.Any(IsNoAdsOrder)) GrantNoAds(account);
            foreach (var order in orders.PendingOrders) ProcessPurchase(order);
            if (!ownsNoAds && account.noAds)
            {
                account.noAds = false;
                account.Save(saveKey);
                if (ReferenceEquals(account, profile)) trailAds.EntitlementChanged();
            }
            if (restoringPurchases)
                purchaseMessage = ownsNoAds ? L("Purchases restored.", "Đã khôi phục giao dịch.")
                    : L("No restorable purchases found.", "Không có giao dịch để khôi phục.");
            loadingPurchases = restoringPurchases = false;
            purchasesReady = true;
        }

        private void BuyProduct(string id)
        {
            if (!purchasesReady || loadingPurchases || purchaseInProgress || (id == NoAdsProductId && profile.noAds)) return;
            var product = purchaseStore.GetProductById(id);
            if (product?.availableToPurchase != true) return;
            purchaseInProgress = true;
            trailAds.StorePurchaseInProgress = true;
            purchaseMessage = "";
            try { purchaseStore.PurchaseProduct(product); }
            catch (Exception)
            {
                purchaseInProgress = false;
                trailAds.FinishStorePurchase();
                purchaseMessage = L("Purchase could not start. Try again.", "Không thể bắt đầu giao dịch. Hãy thử lại.");
            }
        }

        private void ProcessPurchase(PendingOrder order)
        {
            string transaction = order.Info.TransactionID;
            var items = order.CartOrdered.Items();
            if (string.IsNullOrEmpty(transaction) || items.Count == 0 ||
                items.Any(item => item.Product.definition.id != NoAdsProductId && item.Product.definition.id != CoinsProductId))
            {
                purchaseInProgress = false;
                trailAds.FinishStorePurchase();
                purchaseMessage = L("Purchase could not be processed.", "Chưa thể xử lý giao dịch.");
                return;
            }

            var account = PurchasesProfile;
            if (IsNoAdsOrder(order)) GrantNoAds(account);
            int packs = items.Where(item => item.Product.definition.id == CoinsProductId).Sum(item => item.Quantity);
            if (GrantCoins(account, transaction, packs) && ReferenceEquals(account, profile))
            {
                trailAudio.PlayCoins();
                RefreshPurchaseUi();
            }
            purchaseStore.ConfirmPurchase(order);
        }

        private bool GrantCoins(TrailProfile account, string transaction, int packs)
        {
            account.creditedCoinOrders ??= new List<string>();
            if (packs <= 0 || string.IsNullOrEmpty(transaction) || account.creditedCoinOrders.Contains(transaction))
                return false;
            account.coins += CoinsPerPurchase * packs;
            account.creditedCoinOrders.Add(transaction);
            account.Save(saveKey);
            return true;
        }

        private void GrantNoAds(TrailProfile account)
        {
            if (account.noAds && account.noAdsHintsGranted) return;
            account.noAds = true;
            if (!account.noAdsHintsGranted)
            {
                account.noAdsHintsGranted = true;
                account.purchasedHints += HintsPerNoAds;
            }
            account.Save(saveKey);
            if (ReferenceEquals(account, profile))
            {
                trailAds.EntitlementChanged();
                RefreshPurchaseUi();
            }
        }

        private void RefreshPurchaseUi()
        {
            if (board != null) RefreshBoard();
            screenView.Q<TrailIconButton>(className: "wallet")?.SetValue(profile.coins.ToString());
            var balance = modal?.Q<Label>(className: "shop-balance");
            if (balance != null) balance.text = profile.coins.ToString();
        }

        private void PurchaseFailed(FailedOrder order)
        {
            purchaseInProgress = false;
            trailAds.FinishStorePurchase();
            purchaseMessage = order.FailureReason == PurchaseFailureReason.UserCancelled
                ? L("Purchase canceled.", "Đã hủy giao dịch.")
                : L("Purchase failed. Try again.", "Giao dịch thất bại. Hãy thử lại.");
        }

        private void PurchaseDeferred(DeferredOrder _)
        {
            purchaseInProgress = false;
            trailAds.FinishStorePurchase();
            purchaseMessage = L("Payment pending approval.", "Thanh toán đang chờ xác nhận.");
        }

        private void PurchaseConfirmed(Order order)
        {
            purchaseInProgress = false;
            trailAds.FinishStorePurchase();
            purchaseMessage = order is FailedOrder
                ? L("Confirmation pending. Use Restore purchases to retry.", "Đang chờ xác nhận. Dùng Khôi phục giao dịch để thử lại.")
                : L("Purchase complete.", "Đã mua thành công.");
        }

        private void OnDestroy()
        {
            if (purchaseStore == null) return;
            purchaseStore.OnStoreDisconnected -= StoreDisconnected;
            purchaseStore.OnProductsFetched -= ProductsFetched;
            purchaseStore.OnProductsFetchFailed -= ProductsFailed;
            purchaseStore.OnPurchasesFetched -= PurchasesFetched;
            purchaseStore.OnPurchasesFetchFailed -= PurchasesFailed;
            purchaseStore.OnPurchasePending -= ProcessPurchase;
            purchaseStore.OnPurchaseFailed -= PurchaseFailed;
            purchaseStore.OnPurchaseDeferred -= PurchaseDeferred;
            purchaseStore.OnPurchaseConfirmed -= PurchaseConfirmed;
        }
    }
}
