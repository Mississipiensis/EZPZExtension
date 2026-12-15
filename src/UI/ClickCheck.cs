// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System.Collections.Generic;
using Oxide.Core;

namespace EZPZ.UI
{
    // Warns about an image drawn over buttons that were drawn before it. Images catch clicks even when
    // they are fully clear, so the buttons underneath stop responding. Each window is checked once.
    internal static class ClickCheck
    {
        private static readonly HashSet<string> Checked = new HashSet<string>();

        internal static void Check(BaseContainer root)
        {
            List<BaseContainer> elements = root?.Elements;
            if (elements == null || elements.Count < 2 || root.UnnamedRoot) return;
            lock (Checked)
            {
                if (Checked.Count > 2000 || !Checked.Add(root.Name)) return;
            }

            Dictionary<string, string> parents = new Dictionary<string, string>(elements.Count);
            foreach (BaseContainer e in elements)
                if (e.Name != null) parents[e.Name] = e.ParentName;

            for (int i = 1; i < elements.Count; i++)
            {
                BaseContainer cover = elements[i];
                if (!(cover is ImageContainer || cover is RawImageContainer) || !FillsParent(cover)) continue;
                for (int j = 0; j < i; j++)
                {
                    BaseContainer button = elements[j];
                    if (!(button is ButtonContainer || button is InputFieldContainer)) continue;
                    // The button is under the cover's parent, and not inside the cover itself.
                    if (!IsUnder(button.Name, cover.ParentName, parents) || IsUnder(button.Name, cover.Name, parents)) continue;
                    Interface.Oxide?.LogWarning("[EZPZ] In window {0}, {1} fills its parent and is drawn after a button, so it catches that button's clicks even if clear. Draw full-size panels before buttons.", root.Name, cover.Name);
                    return;
                }
            }
        }

        private static bool FillsParent(BaseContainer e)
            => e.Anchor.Min.x <= 0f && e.Anchor.Min.y <= 0f && e.Anchor.Max.x >= 1f && e.Anchor.Max.y >= 1f
               && e.Offset.Min.x <= 1f && e.Offset.Min.y <= 1f && e.Offset.Max.x >= -1f && e.Offset.Max.y >= -1f;

        private static bool IsUnder(string name, string ancestor, Dictionary<string, string> parents)
        {
            for (int depth = 0; name != null && depth < 64; depth++)
            {
                if (!parents.TryGetValue(name, out string parent)) return false;
                if (parent == ancestor) return true;
                name = parent;
            }
            return false;
        }
    }
}
