using System;
using System.Collections.Generic;

namespace WinterWalk
{
    // Every orders text the host sends is read back on the host with the joiners' own reader before it goes (2026-12-09:
    // Mothra's reader wanted 20 fields where her writer wrote 19, so every joiner threw every order away and only the host
    // ever saw her; nothing said so, since a reader that refuses a text just returns). A text the reader refuses, or reads
    // to something else, is logged once per kind with the text; State lists each kind's count of texts checked and refused.
    internal static class OrdersCheck
    {
        static readonly Dictionary<string, (int sent, int bad)> counts = new Dictionary<string, (int, int)>();
        static readonly HashSet<string> told = new HashSet<string>();

        // what: whose orders; ok: the joiners' reader took the text and read back what was meant
        internal static void Sent(string what, string text, bool ok)
        {
            counts.TryGetValue(what, out var c);
            c.sent++;
            if (!ok)
            {
                c.bad++;
                if (told.Add(what)) Plugin.L.LogWarning("Winter Walk: " + what + "'s orders cannot be read by a joiner's PC (they would see nothing of it): " + (text != null && text.Length > 300 ? text.Substring(0, 300) + "..." : text));
            }
            counts[what] = c;
        }

        internal static string State
        {
            get
            {
                if (counts.Count == 0) return "no orders sent";
                var parts = new List<string>();
                foreach (var kv in counts) parts.Add(kv.Key + " " + kv.Value.sent + (kv.Value.bad > 0 ? " (" + kv.Value.bad + " UNREADABLE)" : ""));
                return string.Join(", ", parts);
            }
        }
    }
}
