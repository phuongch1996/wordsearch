using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
#endif

namespace WordPuzzle
{
    internal sealed partial class TrailAds
    {
        internal void AtTransition()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (config == null || !startupComplete || !AutoAds || fullScreen || !config.ads_collapse_show ||
                level() < Mathf.Max(1, config.ads_collapse_start_level) || Now < nextCollapse) return;
            nextCollapse = Now + Mathf.Max(1, config.ads_collapse_duration);
            LoadBanner(collapsible: true);
#endif
        }

        internal Vector2 ShopAdSize { get; private set; }

        internal void SetShopAdSlot(Rect region)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (shopRegion == region) return;
            shopRegion = region;
            SyncShopAd();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private BannerView banner, mrec;
        private NativeOverlayAd native;
        private float retryBanner, bannerUntil, nextCollapse;
        private int bannerScreenWidth, shopGeneration;
        private bool bannerLoaded, bannerIsCollapsible, shopAttempted, preferNative, nativeRendered, mrecLoaded;
        private Rect shopRegion;

        private void SyncBanner()
        {
            if (!startupComplete || paused || fullScreen) return;
            if (banner != null && (bannerScreenWidth != Screen.width || (bannerIsCollapsible && Now >= bannerUntil)))
                DestroyBanner();
            if (!AutoAds || !config.ads_banner_show)
            {
                if (banner != null && (!AutoAds || !bannerIsCollapsible)) DestroyBanner();
                return;
            }
            if (banner == null && Now >= retryBanner) LoadBanner(collapsible: false);
            else if (bannerLoaded && !ShopAdVisible) banner?.Show();
        }

        private void LoadBanner(bool collapsible)
        {
            string id = collapsible
                ? config.Unit(config.ads_collapse_id, "2014213617")
                : config.Unit(config.ads_banner_id_admob, config.ads_banner_admob_type == 1 ? "6300978111" : "9214589741");
            if (id == null || shopRegion.width > 0) return;

            int safeWidth = MobileAds.Utils.GetDeviceSafeWidth();
            if (safeWidth < 320) return;
            float scale = Mathf.Max(1, MobileAds.Utils.GetDeviceScale());
            float reserved = Screen.height * .11f - Screen.safeArea.yMin;
            var size = config.ads_banner_admob_type == 1 && !collapsible ? AdSize.Banner :
                AdSize.GetCurrentOrientationAnchoredAdaptiveBannerAdSizeWithWidth(safeWidth);
            if (size == null || size.Height <= 0 || size.Height * scale > reserved) size = AdSize.Banner;
            if (size.Height * scale > reserved) return;

            DestroyBanner();
            bannerLoaded = false;
            bannerIsCollapsible = collapsible;
            bannerUntil = nextCollapse;
            bannerScreenWidth = Screen.width;
            var ad = new BannerView(id, size, AdPosition.Bottom);
            banner = ad;
            ad.Hide();
            ad.OnBannerAdLoaded += () => OnMain(() =>
            {
                if (banner != ad) return;
                bannerLoaded = true;
                Debug.Log("AdMob bottom banner loaded.");
                if (AutoAds && !paused && !fullScreen && !ShopAdVisible) ad.Show();
            });
            ad.OnBannerAdLoadFailed += error => OnMain(() =>
            {
                if (banner != ad) return;
                Debug.Log("AdMob banner unavailable: " + error.GetCode());
                DestroyBanner();
                retryBanner = Now + (collapsible ? 0f : 30f);
            });
            var request = new AdRequest();
            if (collapsible) request.Extras.Add("collapsible", "bottom");
            ad.LoadAd(request);
        }

        private void DestroyBanner()
        {
            banner?.Destroy();
            banner = null;
            bannerLoaded = bannerIsCollapsible = false;
        }

        private bool ShopAdVisible => shopRegion.width > 0 && (mrecLoaded || native != null);

        private void SyncShopAd()
        {
            bool allow = config != null && AutoAds;
            string rectangleId = allow && config.ads_mrec_show ? config.Unit(config.ads_mrec_id, "6300978111") : null;
            string nativeId = allow && config.ads_native_show ? config.Unit(config.ads_native_id, "2247696110") : null;
            float scale = allow ? Mathf.Max(1, MobileAds.Utils.GetDeviceScale()) : 1f;
            ShopAdSize = rectangleId != null ? new Vector2(300, 250) * scale
                : nativeId != null ? new Vector2(300, 106) * scale : Vector2.zero;
            if (ShopAdSize.x > Screen.safeArea.width) ShopAdSize = Vector2.zero;
            if (!allow || fullScreen || paused || shopRegion.width <= 0 || ShopAdSize == Vector2.zero)
            {
                mrec?.Hide();
                native?.Hide();
                return;
            }

            if (mrec != null && mrecLoaded)
            {
                banner?.Hide();
                mrec.SetPosition(Mathf.RoundToInt(shopRegion.center.x - 150f * scale),
                    Mathf.RoundToInt(shopRegion.center.y - 125f * scale));
                mrec.Show();
                return;
            }
            if (native != null)
            {
                banner?.Hide();
                int x = Mathf.RoundToInt(shopRegion.center.x - 150f * scale);
                int y = Mathf.RoundToInt(shopRegion.center.y - 53f * scale);
                if (!nativeRendered)
                {
                    var style = new NativeTemplateStyle
                    {
                        TemplateId = NativeTemplateId.Small,
                        MainBackgroundColor = new Color(.91f, .94f, .90f),
                        CallToActionText = new NativeTemplateTextStyle
                        {
                            BackgroundColor = new Color(.18f, .34f, .27f),
                            TextColor = Color.white
                        }
                    };
                    native.RenderTemplate(style, new AdSize(300, 106), x, y);
                    nativeRendered = true;
                }
                else
                {
                    native.SetTemplatePosition(x, y);
                    native.Show();
                }
                return;
            }
            if (shopAttempted) return;
            shopAttempted = true;
            int generation = shopGeneration;
            if (rectangleId != null && !preferNative)
            {
                var ad = new BannerView(rectangleId, AdSize.MediumRectangle, AdPosition.Bottom);
                mrec = ad;
                ad.Hide();
                ad.OnBannerAdLoaded += () => OnMain(() =>
                {
                    if (mrec != ad) return;
                    mrecLoaded = true;
                    SyncShopAd();
                });
                ad.OnBannerAdLoadFailed += _ => OnMain(() =>
                {
                    if (mrec != ad) return;
                    mrec.Destroy();
                    mrec = null;
                    preferNative = true;
                    shopAttempted = false;
                    SyncShopAd();
                });
                ad.LoadAd(new AdRequest());
            }
            else if (nativeId != null)
            {
                NativeOverlayAd.Load(nativeId, new AdRequest(), new NativeAdOptions(), (ad, error) =>
                    MobileAdsEventExecutor.ExecuteInUpdate(() =>
                    {
                        if (!this || shopGeneration != generation || error != null) { ad?.Destroy(); return; }
                        native = ad;
                        SyncShopAd();
                    }));
            }
        }

        internal void CloseShopAd()
        {
            shopRegion = default;
            DestroyShopAd();
        }

        private void DestroyShopAd()
        {
            shopGeneration++;
            mrec?.Destroy();
            native?.Destroy();
            mrec = null;
            native = null;
            nativeRendered = mrecLoaded = shopAttempted = preferNative = false;
        }

        private void HideOverlays()
        {
            banner?.Hide();
            mrec?.Hide();
            native?.Hide();
        }
#else
        internal void CloseShopAd() { }
#endif
    }
}
