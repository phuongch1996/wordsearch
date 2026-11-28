using System;
using System.Collections;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
#if UNITY_ANDROID && !UNITY_EDITOR
using GoogleMobileAds.Api;
#endif
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
#endif

namespace WordPuzzle
{
    internal sealed partial class TrailAds : MonoBehaviour
    {
        internal bool RewardsEnabled { get; private set; }
        internal bool IsShowingFullScreen { get; private set; }
        internal bool StorePurchaseInProgress { get; set; }

        internal void FinishStorePurchase()
        {
            StorePurchaseInProgress = false;
#if UNITY_ANDROID && !UNITY_EDITOR
            ignoreResumeUntil = Now + 2f;
#endif
        }
        internal void EntitlementChanged()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (config == null) return;
            if (noAds())
            {
                DestroyBanner();
                DestroyShopAd();
                StopLoading();
            }
            RefreshInventory();
#endif
        }
        internal bool PrivacyOptionsRequired
        {
            get
            {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
                return ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;
#else
                return false;
#endif
            }
        }

        internal IEnumerator CheckStartupPrivacy()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            MobileAdsEventExecutor.Initialize();
            if (Application.internetReachability != NetworkReachability.NotReachable)
            {
                bool updated = false;
                FormError updateError = null;
                ConsentInformation.Update(new ConsentRequestParameters(), error => OnMain(() =>
                {
                    updateError = error;
                    updated = true;
                }));

                float updateDeadline = Time.realtimeSinceStartup + 8f;
                while (!updated && Time.realtimeSinceStartup < updateDeadline)
                    yield return null;

                if (!updated || updateError != null)
                    Debug.LogWarning("AdMob consent update: " + (updateError?.Message ?? "Timed out."));
                else
                {
                    bool formFinished = false;
                    ConsentForm.LoadAndShowConsentFormIfRequired(error => OnMain(() =>
                    {
                        if (error != null) Debug.LogWarning("AdMob consent form: " + error.Message);
#if UNITY_ANDROID
                        consentFlowSucceeded = error == null;
#endif
                        formFinished = true;
                    }));
                    // A visible consent form must remain open until the player responds.
                    while (!formFinished) yield return null;
                }
            }
#endif
#if UNITY_IOS && !UNITY_EDITOR
            while (TrailTrackingCheckAuthorization() == 0)
                yield return null;
#endif
            yield break;
        }

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int TrailTrackingCheckAuthorization();
#endif

#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        private bool privacyOptionsShowing;
        private void OnMain(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(() => { if (this) action(); });
#endif

        internal void Begin(Func<int> currentLevel, Func<bool> hasNoAds, Action<bool> showLoading, bool allowColdOpen)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            level = currentLevel;
            noAds = hasNoAds;
            loading = showLoading;
            config = TrailAdConfig.Load();
            started = Now;
            nextCollapse = started + Mathf.Max(1, config.ads_collapse_duration);
            launches = PlayerPrefs.GetInt("wordtrail.ad-launches") + 1;
            PlayerPrefs.SetInt("wordtrail.ad-launches", launches);
            PlayerPrefs.Save();
            startingSession = allowColdOpen && consentFlowSucceeded && ConsentInformation.CanRequestAds();
            ApplyConfig();
            StartConnection();
            startingSession = false;
#endif
        }

        internal void ShowPrivacyOptions()
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (privacyOptionsShowing || !PrivacyOptionsRequired) return;
            privacyOptionsShowing = true;
#if UNITY_ANDROID
            HideOverlays();
#endif
            ConsentForm.ShowPrivacyOptionsForm(error => OnMain(() =>
            {
                privacyOptionsShowing = false;
                if (error != null) Debug.LogWarning("AdMob privacy: " + error.Message);
#if UNITY_ANDROID
                ignoreResumeUntil = Now + 2f;
                if (error == null)
                {
                    consentFlowSucceeded = true;
                    configVersion++;
                    ClearInventory();
                    retryOpen = retryInter = retryBreak = retryReward = retryBanner = 0;
                }
                StartConnection();
                RefreshInventory();
#endif
            }));
#endif
        }

        internal void FinishStartup()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            startupComplete = true;
            SyncBanner();
#endif
        }

        internal void ContinueAfterLevel(int completedLevel, Action continuation)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (IsShowingFullScreen) return;
            int first = Mathf.Max(1, config.ads_inter_start_level);
            if (AutoAds && !fullScreen && completedLevel >= first &&
                Now - started >= Mathf.Max(0, config.ads_inter_first_show) && Now >= nextInterstitial)
            {
                bool regular = config.ads_inter_shown_on_level_end && (completedLevel - first) % Mathf.Max(1, config.ads_inter_level_range) == 0;
                bool adBreak = config.ads_inter_ad_break_show && Now - lastBreak >= Mathf.Max(1, config.ads_inter_ad_break_time);
                if ((regular && interstitial?.CanShowAd() == true) || (adBreak && breakAd?.CanShowAd() == true))
                {
                    bool useBreak = !regular || interstitial?.CanShowAd() != true;
                    var ad = useBreak ? breakAd : interstitial;
                    if (useBreak) breakAd = null;
                    else interstitial = null;
                    lastBreak = Now;
                    nextInterstitial = Now + Mathf.Max(1, config.ads_inter_duration);
                    ShowFullScreen(ad.Show, ad.Destroy, continuation,
                        done => { ad.OnAdFullScreenContentClosed += done; ad.OnAdFullScreenContentFailed += _ => done(); });
                    return;
                }
            }
#endif
            continuation();
        }

        internal void ShowReward(Action earned, Action<bool> finished)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (CanRequest && RewardsEnabled && !fullScreen && rewarded?.CanShowAd() == true)
            {
                var ad = rewarded;
                rewarded = null;
                bool granted = false;
                ShowFullScreen(() => ad.Show(_ => OnMain(() =>
                    {
                        if (granted) return;
                        granted = true;
                        earned?.Invoke();
                    })), ad.Destroy, () => finished(granted),
                    done => { ad.OnAdFullScreenContentClosed += done; ad.OnAdFullScreenContentFailed += _ => done(); });
                return;
            }
#endif
            finished(false);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private TrailAdConfig config;
        private Func<int> level;
        private Func<bool> noAds;
        private Action<bool> loading;
        private string appliedConfig;
        private bool consentFlowSucceeded, remoteStarted, sdkStarting, sdkReady, paused, startingSession, startupComplete;
        private bool fullScreen => IsShowingFullScreen;
        private int launches, configVersion;
        private float started, nextUpdate, coldDeadline, nextOpen, ignoreResumeUntil;
        private float nextInterstitial, lastBreak, appOpenExpiration;
        private float retryOpen, retryInter, retryBreak, retryReward;
        private AppOpenAd appOpen;
        private InterstitialAd interstitial, breakAd;
        private RewardedAd rewarded;

        private static float Now => Time.realtimeSinceStartup;
        private bool Online => Application.internetReachability != NetworkReachability.NotReachable;
        private bool CanRequest => sdkReady && Online && !privacyOptionsShowing &&
            consentFlowSucceeded && ConsentInformation.CanRequestAds();
        private bool AutoAds => CanRequest && !noAds();

        private void StartConnection()
        {
            if (!Online) return;
            if (!remoteStarted)
            {
                remoteStarted = true;
                StartCoroutine(config.Fetch(ApplyConfig));
            }
            EnsureSdk();
        }

        private void EnsureSdk()
        {
            if (sdkStarting || !consentFlowSucceeded || !ConsentInformation.CanRequestAds()) return;
            sdkStarting = true;
            MobileAds.Initialize(_ => OnMain(() =>
            {
                sdkReady = true;
                Debug.Log("Word Trail AdMob initialized.");
                RefreshInventory();
            }));
        }

        private void ApplyConfig()
        {
            string serialized = JsonUtility.ToJson(config);
            if (appliedConfig == serialized) return;
            appliedConfig = serialized;
            configVersion++;
            RewardsEnabled = config.ads_reward_show && config.Unit(config.ads_reward_id_admob, "5224354917") != null;
            retryOpen = retryInter = retryBreak = retryReward = 0;
            ClearInventory();
            if (!MayOpen(false)) StopLoading();
            else if (startingSession && coldDeadline == 0)
            {
                coldDeadline = started + 3.5f;
                loading(true);
            }
            RefreshInventory();
        }

        private bool MayOpen(bool resume) =>
            Online && !noAds() && (resume ? config.ads_aoa_resume_game_show : config.ads_aoa_show) &&
            launches >= Mathf.Max(1, config.ads_aoa_open_count) && level() >= Mathf.Max(1, config.ads_aoa_start_level) &&
            config.Unit(config.ads_aoa_id_admob, "9257395921") != null;

        private void StopLoading()
        {
            if (coldDeadline == 0) return;
            coldDeadline = 0;
            loading(false);
        }

        private void OnApplicationPause(bool isPaused)
        {
            bool wasPaused = paused;
            paused = isPaused;
            if (isPaused || !wasPaused || config == null || StorePurchaseInProgress || Now < ignoreResumeUntil) return;
            TryOpen(resume: true);
        }

        private void Update()
        {
            if (config == null || paused) return;
            if (coldDeadline > 0 && (Now >= coldDeadline || !MayOpen(false))) StopLoading();
            if (Now < nextUpdate) return;
            nextUpdate = Now + 1f;
            StartConnection();
            RefreshInventory();
        }

        private void TryOpen(bool resume)
        {
            if (!AutoAds || !MayOpen(resume) || fullScreen || Now < nextOpen ||
                appOpen?.CanShowAd() != true || Now >= appOpenExpiration) return;
            var ad = appOpen;
            appOpen = null;
            nextOpen = Now + Mathf.Max(1, config.ads_aoa_duration);
            ShowFullScreen(ad.Show, ad.Destroy, StopLoading,
                done => { ad.OnAdFullScreenContentClosed += done; ad.OnAdFullScreenContentFailed += _ => done(); });
        }

        private void ShowFullScreen(Action show, Action destroy, Action continuation, Action<Action> attach)
        {
            IsShowingFullScreen = true;
            HideOverlays();
            bool completed = false;
            void Complete()
            {
                if (completed) return;
                completed = true;
                destroy();
                IsShowingFullScreen = false;
                ignoreResumeUntil = Now + 2f;
                if (!this) return;
                continuation();
                RefreshInventory();
            }
            attach(() => MobileAdsEventExecutor.ExecuteInUpdate(Complete));
            try { show(); }
            catch (Exception error)
            {
                Debug.LogWarning("AdMob could not show: " + error.Message);
                Complete();
            }
        }

        private void RefreshInventory()
        {
            if (config == null || paused || fullScreen || privacyOptionsShowing) return;
            SyncBanner();
            SyncShopAd();
            if (!CanRequest) return;
            int version = configVersion;
            if (AutoAds)
            {
                if (appOpen != null && Now >= appOpenExpiration)
                {
                    appOpen.Destroy();
                    appOpen = null;
                }
                if ((coldDeadline > 0 || MayOpen(true)) && appOpen == null && Now >= retryOpen)
                {
                    retryOpen = Now + 30f;
                    AppOpenAd.Load(config.Unit(config.ads_aoa_id_admob, "9257395921"), new AdRequest(), (ad, error) =>
                        MobileAdsEventExecutor.ExecuteInUpdate(() =>
                        {
                            if (!this || version != configVersion || error != null) { ad?.Destroy(); return; }
                            appOpen = ad;
                            appOpenExpiration = Now + 3f * 60f * 60f;
                            if (coldDeadline > Now) TryOpen(resume: false);
                        }));
                }
                LoadInterstitial(false, version);
                LoadInterstitial(true, version);
            }
            if (!RewardsEnabled || rewarded?.CanShowAd() == true || Now < retryReward) return;
            retryReward = Now + 30f;
            RewardedAd.Load(config.Unit(config.ads_reward_id_admob, "5224354917"), new AdRequest(), (ad, error) =>
                MobileAdsEventExecutor.ExecuteInUpdate(() =>
                {
                    if (!this || version != configVersion || error != null) { ad?.Destroy(); return; }
                    rewarded?.Destroy();
                    rewarded = ad;
                    retryReward = 0;
                    if (ad != null) Debug.Log("AdMob rewarded ad ready.");
                }));
        }

        private void LoadInterstitial(bool timed, int version)
        {
            bool enabled = timed ? config.ads_inter_ad_break_show : config.ads_inter_shown_on_level_end;
            var id = config.Unit(timed ? config.ads_inter_ad_break_id_admob : config.ads_inter_id_admob, "1033173712");
            if (!enabled || id == null || (timed ? breakAd : interstitial)?.CanShowAd() == true ||
                Now < (timed ? retryBreak : retryInter)) return;
            if (timed) retryBreak = Now + 30f;
            else retryInter = Now + 30f;
            InterstitialAd.Load(id, new AdRequest(), (ad, error) => MobileAdsEventExecutor.ExecuteInUpdate(() =>
            {
                if (!this || version != configVersion || error != null) { ad?.Destroy(); return; }
                if (timed)
                {
                    breakAd?.Destroy();
                    breakAd = ad;
                    retryBreak = 0;
                }
                else
                {
                    interstitial?.Destroy();
                    interstitial = ad;
                    retryInter = 0;
                }
            }));
        }

        private void ClearInventory()
        {
            appOpen?.Destroy();
            interstitial?.Destroy();
            breakAd?.Destroy();
            rewarded?.Destroy();
            appOpen = null;
            interstitial = breakAd = null;
            rewarded = null;
            DestroyBanner();
            DestroyShopAd();
        }

        private void OnDestroy() => ClearInventory();
#endif
    }
}
