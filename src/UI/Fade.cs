// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

namespace EZPZ.UI
{
    // How a window fades in when shown and out when destroyed, in seconds. Use it with WithFade on a
    // window and close the window with EzUI.DestroyAll, which removes every part by name, children
    // first, in the same moment: the client fades only the element it is told to destroy, so
    // destroying just the window would drop its children at once.
    public readonly struct EzFade
    {
        public readonly float In, Out, TextOut;

        // TextOut is the fade out for text; 0 uses Out. Solid text fading as long as faint panels
        // seems to linger after them, so a shorter text fade makes the parts vanish together.
        public EzFade(float fadeIn, float fadeOut, float textOut = 0f)
        {
            In = fadeIn; Out = fadeOut; TextOut = textOut;
        }

        // A gentle fade for HUD pieces such as a health bar or a save countdown.
        public static readonly EzFade Soft = new EzFade(0.35f, 0.5f, 0.35f);

        // A quick fade for windows opened and closed by a click.
        public static readonly EzFade Quick = new EzFade(0.15f, 0.2f, 0.15f);

        public static readonly EzFade None = default;
    }
}
