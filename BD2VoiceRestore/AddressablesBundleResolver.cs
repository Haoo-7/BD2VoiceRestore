using System;
using System.Collections.Generic;
using UnityEngine.AddressableAssets;
using UnityEngine.AddressableAssets.ResourceLocators;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace BD2VoiceRestore
{
    /// <summary>
    /// Queries Unity Addressables ResourceLocators to find the backing bundle key for voice assets
    /// that are packed inside folder-level bundles (such as character 021001) rather than per-file bundles.
    /// </summary>
    internal static class AddressablesBundleResolver
    {
        private static bool _loggedError;

        internal static string TryResolveBundleKey(string assetPath, out bool isReady)
        {
            isReady = false;
            if (string.IsNullOrEmpty(assetPath))
            {
                return null;
            }

            try
            {
                IEnumerable<IResourceLocator> locators = Addressables.ResourceLocators;
                if (locators == null)
                {
                    return null;
                }

                bool anyLocator = false;
                foreach (IResourceLocator locator in locators)
                {
                    if (locator == null)
                    {
                        continue;
                    }

                    anyLocator = true;
                    if (!locator.Locate(assetPath, null, out IList<IResourceLocation> locations) ||
                        locations == null ||
                        locations.Count == 0)
                    {
                        continue;
                    }

                    for (int i = 0; i < locations.Count; i++)
                    {
                        IResourceLocation loc = locations[i];
                        if (loc == null || !loc.HasDependencies || loc.Dependencies == null)
                        {
                            continue;
                        }

                        IList<IResourceLocation> deps = loc.Dependencies;
                        for (int d = 0; d < deps.Count; d++)
                        {
                            IResourceLocation dep = deps[d];
                            if (dep == null || string.IsNullOrEmpty(dep.InternalId))
                            {
                                continue;
                            }

                            string key = VoiceBundleIndex.ExtractBundleKey(dep.InternalId);
                            if (!string.IsNullOrEmpty(key))
                            {
                                isReady = true;
                                return key;
                            }
                        }
                    }
                }

                isReady = anyLocator;
                return null;
            }
            catch (Exception ex)
            {
                if (!_loggedError)
                {
                    _loggedError = true;
                    Plugin.Log?.LogWarning($"[AddressablesBundleResolver] Lookup failed for {assetPath}: {ex.Message}");
                }
                isReady = false;
                return null;
            }
        }
    }
}
