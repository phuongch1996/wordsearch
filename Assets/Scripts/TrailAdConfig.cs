using System;
#if UNITY_ANDROID && !UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Threading.Tasks;
using Firebase;
using Firebase.RemoteConfig;
#endif
using UnityEngine;

namespace WordPuzzle
{
    [Serializable]
    internal sealed class TrailAdConfig
    {
        public bool testAds;
        public bool ads_banner_show = true, ads_reward_show = true;
        public bool ads_aoa_show, ads_aoa_resume_game_show, ads_inter_shown_on_level_end, ads_inter_ad_break_show;
        public bool ads_mrec_show, ads_native_show, ads_collapse_show;
        public int ads_aoa_open_count = 1, ads_aoa_start_level = 1, ads_aoa_duration = 10;
        public int ads_inter_start_level = 1, ads_inter_level_range = 1, ads_inter_duration = 60;
        public int ads_inter_first_show = 60, ads_inter_ad_break_time = 60;
        public int ads_banner_admob_type = 2, ads_collapse_duration = 60, ads_collapse_start_level = 1;
        public string ads_aoa_id_admob, ads_inter_id_admob, ads_inter_ad_break_id_admob, ads_banner_id_admob;
        public string ads_reward_id_admob, ads_mrec_id, ads_native_id, ads_collapse_id;

        internal string Unit(string configured, string demoSuffix)
        {
            if (testAds) return "ca-app-pub-3940256099942544/" + demoSuffix;
            string id = configured?.Trim();
            return id != null && id.StartsWith("ca-app-pub-", StringComparison.Ordinal) && id.Contains("/") ? id : null;
        }

        internal static TrailAdConfig Load()
        {
            var config = LoadDefaults();
#if UNITY_ANDROID && !UNITY_EDITOR
            string cached = PlayerPrefs.GetString(RemoteCacheKey, "");
            if (!string.IsNullOrEmpty(cached))
            {
                var values = JsonUtility.FromJson<RemoteSettings>(cached);
                if (values?.entries != null) config.MergeRemote(values.entries);
            }
#endif
            return config;
        }

        private static TrailAdConfig LoadDefaults()
        {
            var config = new TrailAdConfig();
            var resource = Resources.Load<TextAsset>("WordTrailAds");
            if (resource != null) JsonUtility.FromJsonOverwrite(resource.text, config);
            return config;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private const string RemoteCacheKey = "wordtrail.ads.remote-config";
        private const string RemoteUnitsFetchedKey = "wordtrail.ads.remote-units-fetched";
        [Serializable] private sealed class RemoteSettings { public RemoteEntry[] entries; }
        [Serializable] private sealed class RemoteEntry { public string key, value; }

        internal IEnumerator Fetch(Action updated)
        {
            var dependencies = FirebaseApp.CheckAndFixDependenciesAsync();
            yield return WaitFor(dependencies);
            if (dependencies.Status != TaskStatus.RanToCompletion ||
                dependencies.Result != DependencyStatus.Available)
            {
                Debug.LogWarning("Word Trail Firebase dependencies unavailable. Using local ad settings.");
                yield break;
            }

            FirebaseRemoteConfig remote = null;
            try
            {
                remote = FirebaseRemoteConfig.DefaultInstance;
            }
            catch (Exception error)
            {
                Debug.LogWarning("Word Trail Remote Config could not start: " + error.Message);
            }
            if (remote == null) yield break;

            var initialized = remote.EnsureInitializedAsync();
            yield return WaitFor(initialized);
            if (initialized.Status != TaskStatus.RanToCompletion) yield break;
            ApplyRemote(remote, updated);
            Debug.Log("Word Trail Firebase Remote Config initialized.");

            bool firstRemoteUnitsFetch = !testAds && !PlayerPrefs.HasKey(RemoteUnitsFetchedKey);
            var fetch = remote.FetchAsync(firstRemoteUnitsFetch ? TimeSpan.Zero : TimeSpan.FromMinutes(30));
            yield return WaitFor(fetch);
            if (fetch.Status != TaskStatus.RanToCompletion || remote.Info.LastFetchStatus != LastFetchStatus.Success)
            {
                Debug.LogWarning("Word Trail Remote Config fetch unavailable. Using cached ad settings.");
                yield break;
            }
            var activate = remote.ActivateAsync();
            yield return WaitFor(activate);
            if (activate.Status != TaskStatus.RanToCompletion) yield break;
            int count = ApplyRemote(remote, updated);
            if (firstRemoteUnitsFetch)
            {
                PlayerPrefs.SetInt(RemoteUnitsFetchedKey, 1);
                PlayerPrefs.Save();
            }
            Debug.Log($"Word Trail Firebase Remote Config fetched and activated. Ads keys: {count}. " +
                $"Built-in test ads: {testAds}. Banner unit configured: {Unit(ads_banner_id_admob, "9214589741") != null}. " +
                $"Rewarded unit configured: {Unit(ads_reward_id_admob, "5224354917") != null}.");
        }

        private static IEnumerator WaitFor(Task task)
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (!task.IsCompleted && Time.realtimeSinceStartup < deadline) yield return null;
            if (task.IsFaulted) _ = task.Exception;
        }

        private int ApplyRemote(FirebaseRemoteConfig remote, Action updated)
        {
            var entries = new List<RemoteEntry>();
            foreach (var pair in remote.AllValues)
                if (pair.Key.StartsWith("ads_", StringComparison.Ordinal) && pair.Value.Source == ValueSource.RemoteValue)
                    entries.Add(new RemoteEntry { key = pair.Key, value = pair.Value.StringValue });

            var settings = new RemoteSettings { entries = entries.ToArray() };
            JsonUtility.FromJsonOverwrite(JsonUtility.ToJson(LoadDefaults()), this);
            MergeRemote(settings.entries);
            string json = JsonUtility.ToJson(settings);
            if (PlayerPrefs.GetString(RemoteCacheKey, "") != json)
            {
                PlayerPrefs.SetString(RemoteCacheKey, json);
                PlayerPrefs.Save();
            }
            updated();
            return entries.Count;
        }

        private void MergeRemote(RemoteEntry[] entries)
        {
            foreach (var entry in entries)
            {
                if (entry?.key == null || !entry.key.StartsWith("ads_", StringComparison.Ordinal)) continue;
                var field = GetType().GetField(entry.key, BindingFlags.Instance | BindingFlags.Public);
                if (field == null) continue;
                if (field.FieldType == typeof(string)) field.SetValue(this, entry.value);
                else if (field.FieldType == typeof(bool) && bool.TryParse(entry.value, out bool flag)) field.SetValue(this, flag);
                else if (field.FieldType == typeof(int) && int.TryParse(entry.value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number))
                    field.SetValue(this, number);
            }
        }
#endif
    }
}
