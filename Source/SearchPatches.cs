using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using RimWorld;
using RimWorld.Planet;
using Verse;

namespace CompositeSearch
{
    internal static class MultiTagSearch
    {
        private const int MaxPreviewLength = 80;

        public static bool TryGetMultiTerms(string? searchText, out string[] terms)
        {
            terms = Array.Empty<string>();
            if (string.IsNullOrWhiteSpace(searchText))
            {
                return false;
            }

            var normalized = searchText ?? string.Empty;
            if (!normalized.Contains(';'))
            {
                return false;
            }

            terms = normalized
                .Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries)
                .Select(t => t.Trim())
                .Where(t => t.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray();

            return terms.Length > 0;
        }

        public static bool MatchesAllTerms(string label, string[] terms)
        {
            foreach (var term in terms)
            {
                if (!Contains(label, term))
                {
                    CSLog.Debug($"Text '{Shorten(label)}' missing term '{term}'.");
                    return false;
                }
            }

            return true;
        }

        public static bool MatchesAllTerms(WorldSearchElement element, string[] terms)
        {
            foreach (var term in terms)
            {
                if (!MatchesTerm(element, term))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool MatchesAllTerms(Thing? thing, string[] terms)
        {
            foreach (var term in terms)
            {
                if (!MatchesTerm(thing, term))
                {
                    return false;
                }
            }

            return true;
        }

        private static bool MatchesTerm(WorldSearchElement? element, string term)
        {
            if (element == null)
            {
                CSLog.Error($"WorldSearchElement null while checking '{term}'.");
                return false;
            }

            if (Contains(element.DisplayLabel, term))
            {
                return true;
            }

            var worldObject = element.worldObject;
            if (worldObject != null)
            {
                if (Contains(worldObject.Label, term) || Contains(worldObject.LabelCap, term))
                {
                    return true;
                }

                try
                {
                    if (Contains(worldObject.GetInspectString(), term))
                    {
                        return true;
                    }
                }
                catch
                {
                    // ignore
                }
            }

            var landmark = element.landmark;
            if (landmark != null)
            {
                if (Contains(landmark.name, term) || Contains(landmark.def?.label, term))
                {
                    return true;
                }
            }

            if (element.mutators != null)
            {
                foreach (var mutator in element.mutators)
                {
                    if (Contains(mutator?.label, term))
                    {
                        return true;
                    }

                    try
                    {
                        var mutatorLabel = mutator?.Label(element.tile);
                        if (Contains(mutatorLabel, term))
                        {
                            return true;
                        }
                    }
                    catch
                    {
                        // ignore
                    }
                }
            }

            try
            {
                if (Contains(element.tile.ToString(), term))
                {
                    return true;
                }
            }
            catch
            {
                // ignore
            }

            CSLog.Debug($"WorldSearchElement '{Shorten(element.DisplayLabel)}' missing term '{term}'.");
            return false;
        }

        private static bool MatchesTerm(Thing? thing, string term)
        {
            if (thing == null)
            {
                CSLog.Error($"Thing null while checking term '{term}'.");
                return false;
            }

            if (Contains(thing.Label, term) || Contains(thing.LabelCap, term))
            {
                return true;
            }

            if (thing.def != null)
            {
                if (Contains(thing.def.label, term) || Contains(thing.def.description, term))
                {
                    return true;
                }
            }

            if (thing.Stuff != null && Contains(thing.Stuff.label, term))
            {
                return true;
            }

            try
            {
                if (Contains(thing.GetInspectString(), term))
                {
                    return true;
                }
            }
            catch
            {
                // ignore
            }

            try
            {
                if (Contains(thing.ToString(), term))
                {
                    return true;
                }
            }
            catch
            {
                // ignore
            }

            var summary = Shorten(thing.LabelCap ?? thing.Label ?? thing.ToString() ?? "<thing>");
            CSLog.Debug($"Thing '{summary}' missing term '{term}'.");
            return false;
        }

        private static bool Contains(string? value, string term)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }

            return value.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static string Shorten(string? value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return string.Empty;
            }

            return value.Length <= MaxPreviewLength
                ? value
                : value.Substring(0, MaxPreviewLength) + "...";
        }
    }

    [HarmonyPatch(typeof(QuickSearchFilter), nameof(QuickSearchFilter.Matches), new[] { typeof(string) })]
    internal static class QuickSearchFilter_Matches_String_Patch
    {
        private static readonly AccessTools.FieldRef<QuickSearchFilter, string> SearchTextRef =
            AccessTools.FieldRefAccess<QuickSearchFilter, string>("searchText");

        private static readonly AccessTools.FieldRef<QuickSearchFilter, LRUCache<string, bool>> CacheRef =
            AccessTools.FieldRefAccess<QuickSearchFilter, LRUCache<string, bool>>("cachedMatches");

        static bool Prefix(QuickSearchFilter __instance, string value, ref bool __result)
        {
            var searchText = SearchTextRef(__instance);
            if (!MultiTagSearch.TryGetMultiTerms(searchText, out var terms))
            {
                return true;
            }

            var label = value ?? string.Empty;
            var cache = CacheRef(__instance);
            if (cache != null && cache.TryGetValue(label, out var cached))
            {
                __result = cached;
                return false;
            }

            CSLog.Debug($"Evaluating '{MultiTagSearch.Shorten(label)}' against {string.Join(", ", terms)}.");
            var result = MultiTagSearch.MatchesAllTerms(label, terms);
            CSLog.Debug($"Result for '{MultiTagSearch.Shorten(label)}': {result}.");
            cache?.Add(label, result);
            __result = result;
            return false;
        }
    }

    [HarmonyPatch]
    internal static class Dialog_WorldSearch_ElementMatch_Patch
    {
        private static readonly AccessTools.FieldRef<Dialog_WorldSearch, QuickSearchWidget> WidgetRef =
            AccessTools.FieldRefAccess<Dialog_WorldSearch, QuickSearchWidget>("quickSearchWidget");

        static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Dialog_WorldSearch), "ElementMatch");
        }

        static bool Prefix(Dialog_WorldSearch __instance, WorldSearchElement element, ref bool __result)
        {
            var widget = WidgetRef(__instance);
            if (widget == null)
            {
                CSLog.Error("WorldSearch quick search widget missing during ElementMatch.");
                return true;
            }

            var filter = widget.filter;
            if (!MultiTagSearch.TryGetMultiTerms(filter?.Text, out var terms))
            {
                return true;
            }

            __result = MultiTagSearch.MatchesAllTerms(element, terms);
            return false;
        }
    }

    [HarmonyPatch]
    internal static class Dialog_WorldSearch_TextMatch_Patch
    {
        private static readonly AccessTools.FieldRef<Dialog_WorldSearch, QuickSearchWidget> WidgetRef =
            AccessTools.FieldRefAccess<Dialog_WorldSearch, QuickSearchWidget>("quickSearchWidget");

        static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Dialog_Search<>).MakeGenericType(typeof(WorldSearchElement)), "TextMatch");
        }

        static bool Prefix(Dialog_WorldSearch __instance, string text, ref bool __result)
        {
            var widget = WidgetRef(__instance);
            if (widget == null)
            {
                CSLog.Error("WorldSearch quick search widget missing during TextMatch.");
                return true;
            }

            if (!MultiTagSearch.TryGetMultiTerms(widget.filter?.Text, out var terms))
            {
                return true;
            }

            __result = MultiTagSearch.MatchesAllTerms(text ?? string.Empty, terms);
            return false;
        }
    }

    [HarmonyPatch]
    internal static class Dialog_MapSearch_TextMatch_Patch
    {
        private static readonly AccessTools.FieldRef<Dialog_MapSearch, QuickSearchWidget> WidgetRef =
            AccessTools.FieldRefAccess<Dialog_MapSearch, QuickSearchWidget>("quickSearchWidget");

        static MethodBase TargetMethod()
        {
            return AccessTools.Method(typeof(Dialog_Search<>).MakeGenericType(typeof(Thing)), "TextMatch");
        }

        static bool Prefix(Dialog_MapSearch __instance, string text, ref bool __result)
        {
            var widget = WidgetRef(__instance);
            if (widget == null)
            {
                CSLog.Error("MapSearch quick search widget missing during TextMatch.");
                return true;
            }

            if (!MultiTagSearch.TryGetMultiTerms(widget.filter?.Text, out var terms))
            {
                return true;
            }

            __result = MultiTagSearch.MatchesAllTerms(text ?? string.Empty, terms);
            return false;
        }
    }
}

