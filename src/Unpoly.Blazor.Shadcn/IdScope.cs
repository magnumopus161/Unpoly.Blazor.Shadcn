using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.AspNetCore.Components;

namespace Unpoly.Blazor.Shadcn;

/// <summary>
/// Ids for components the caller did not name. An id built from a random value or a process-wide
/// counter differs on every render, so <c>up-target="#…"</c> and <c>up-validate</c> find nothing
/// in the response. These come from what the component is (its parameters) and, only where two
/// are identical, the order they were created in.
/// </summary>
internal static class IdScope
{
    // NavigationManager is one per request on static SSR, and one per WebView elsewhere.
    static readonly ConditionalWeakTable<NavigationManager, Dictionary<string, int>> Seen = [];

    public static string Next(NavigationManager scope, string prefix, params object?[] seed)
    {
        var id = seed.Length == 0 ? prefix : $"{prefix}-{Hash(string.Join('\u001f', seed)):x8}";
        var counts = Seen.GetOrCreateValue(scope);
        lock (counts)
        {
            var count = counts.GetValueOrDefault(id) + 1;
            counts[id] = count;
            return count == 1 ? id : $"{id}-{count}";
        }
    }

    // FNV-1a: string.GetHashCode is randomised per process.
    static uint Hash(string text)
    {
        var hash = 2166136261u;
        foreach (var b in Encoding.UTF8.GetBytes(text))
            hash = (hash ^ b) * 16777619u;
        return hash;
    }
}
