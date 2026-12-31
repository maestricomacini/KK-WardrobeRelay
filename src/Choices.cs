using System;
using System.Collections.Generic;

namespace WardrobeRelay
{
    internal enum Context { None, Maker, Talk, Scene, Campus }

    internal static class Choices
    {
        // Never fall through to a random background character when a scene is starting.
        internal static Context Resolve(bool maker, bool scene, bool talk, bool campus)
        {
            if (maker) return Context.Maker;
            if (scene) return Context.Scene;
            if (talk) return Context.Talk;
            return campus ? Context.Campus : Context.None;
        }

        internal static T Select<T>(IList<T> targets, T previous, T focus) where T : class
        {
            foreach (var target in targets) if (ReferenceEquals(target, previous)) return target;
            // A departing target must not silently redirect a pending click.
            if (!ReferenceEquals(previous, null)) return null;
            foreach (var target in targets) if (ReferenceEquals(target, focus)) return target;
            return targets.Count == 1 ? targets[0] : null;
        }

        internal static string Label(string text, int length = 32)
        {
            if (string.IsNullOrEmpty(text)) return "—";
            text = text.Replace('\n', ' ').Replace('\r', ' ').Replace('\t', ' ').Trim();
            return text.Length <= length ? text : text.Substring(0, length - 1) + "…";
        }

        internal static bool[] Copy(bool[] bits) => bits == null ? null : (bool[])bits.Clone();
    }
}
