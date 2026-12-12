// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

#if FERRITE
using Ferrite;
using Ferrite.UI;
#else
using UnityEngine;
using UnityEngine.UI;
#endif

namespace EZPZ.UI
{
    // A reusable bundle of look settings. Images read the image fields, text and input fields read
    // the font fields, and outlines read the outline fields.
    public class Style
    {
        public Color ImageColor = Color.DEFAULT;
        public Color FontColor = Color.DEFAULT;
        public string Texture;
        public string Sprite;
        public string Material;
        public Image.Type ImageType = Image.Type.Simple;
        public Font Font = Font.RobotoCondensedBold;
        public int FontSize = 14;
        public TextAnchor Alignment = TextAnchor.UpperLeft;
        public VerticalWrapMode WrapMode = VerticalWrapMode.Truncate;
        public InputField.LineType LineType = InputField.LineType.SingleLine;
        public Color OutlineColor = Color.DEFAULT;
        public Vector2 EffectDistance = OutlineComponent.DefaultDistance;
        public bool UseGraphicAlpha;

        public static readonly Style Default = new Style();

        public Style() { }

        public Style(Style other)
        {
            if (other == null) return;
            ImageColor = other.ImageColor;
            FontColor = other.FontColor;
            Texture = other.Texture;
            Sprite = other.Sprite;
            Material = other.Material;
            ImageType = other.ImageType;
            Font = other.Font;
            FontSize = other.FontSize;
            Alignment = other.Alignment;
            WrapMode = other.WrapMode;
            LineType = other.LineType;
            OutlineColor = other.OutlineColor;
            EffectDistance = other.EffectDistance;
            UseGraphicAlpha = other.UseGraphicAlpha;
        }
    }

    // A full set of styles for one look, so a whole window can be re-themed by swapping one object.
    public class StylePreset
    {
        public Style Background = new Style(EzStyle.Background);
        public Style Button = new Style(EzStyle.Button);
        public Style Dropdown = new Style(EzStyle.DropdownButton);
        public Style DropdownBody = new Style(EzStyle.DropdownBody);
        public Style DropdownItem = new Style(EzStyle.DropdownItem);
        public Style DropdownToggle = new Style(EzStyle.Toggle);
        public Style DisabledButton = new Style(EzStyle.DisabledButton);
        public Style Header = new Style(EzStyle.Header);
        public Style Panel = new Style(EzStyle.Panel);
        public Style Toggle = new Style(EzStyle.Toggle);
        public Style Title = new Style(EzStyle.Title);
        public Style Close = new Style(EzStyle.Close);
    }

    public class OutlineComponent
    {
        public static readonly Vector2 DefaultDistance = new Vector2(1f, -1f);

        public Color Color { get; set; } = Color.DEFAULT;
        public Vector2 EffectDistance { get; set; } = DefaultDistance;
        public bool UseGraphicAlpha { get; set; }

        public OutlineComponent() { }
        public OutlineComponent(Color color) { Color = color; }
        public OutlineComponent(Color color, Vector2 distance) { Color = color; EffectDistance = distance; }
        public OutlineComponent(Color color, float distance) { Color = color; EffectDistance = new Vector2(distance, -distance); }

        public OutlineComponent WithEffectDistance(Vector2 distance) { EffectDistance = distance; return this; }
        public OutlineComponent WithEffectDistance(float distance) { EffectDistance = new Vector2(distance, -distance); return this; }
        public OutlineComponent WithGraphicAlpha() { UseGraphicAlpha = true; return this; }

        public OutlineComponent WithStyle(Style style)
        {
            if (style == null) return this;
            Color = style.OutlineColor;
            EffectDistance = style.EffectDistance;
            UseGraphicAlpha = style.UseGraphicAlpha;
            return this;
        }

        internal void Write(Json json)
        {
            json.BeginObject();
            json.PropRaw("type", "UnityEngine.UI.Outline");
            if (!Color.IsDefault) json.PropColor("color", Color);
            if (EffectDistance != DefaultDistance) json.PropVector("distance", EffectDistance.x, EffectDistance.y);
            if (UseGraphicAlpha) json.Prop("useGraphicAlpha", true);
            json.EndObject();
        }
    }

    // A text countdown the client runs on its own, so a timer costs one send instead of one per second.
    public class CountdownComponent
    {
        public enum TimerFormat
        {
            None,
            SecondsHundreth,
            MinutesSeconds,
            MinutesSecondsHundreth,
            HoursMinutes,
            HoursMinutesSeconds,
            HoursMinutesSecondsMilliseconds,
            HoursMinutesSecondsTenths,
            DaysHoursMinutes,
            DaysHoursMinutesSeconds,
            Custom
        }

        public int EndTime { get; set; }
        public int StartTime { get; set; }
        public int Step { get; set; } = 1;
        public string Command { get; set; }
        public TimerFormat Format { get; set; } = TimerFormat.None;
        public string NumberFormat { get; set; }
        public bool DestroyIfDone { get; set; } = true;

        public CountdownComponent() { }

        public CountdownComponent(int startTime, int endTime = 0, int step = 1, string command = null)
        {
            StartTime = startTime;
            EndTime = endTime;
            Step = step;
            Command = command;
        }

        public CountdownComponent WithEndTime(int value) { EndTime = value; return this; }
        public CountdownComponent WithStartTime(int value) { StartTime = value; return this; }
        public CountdownComponent WithStep(int value) { Step = value; return this; }
        public CountdownComponent WithTimerFormat(TimerFormat value) { Format = value; return this; }
        public CountdownComponent WithNumberFormat(string value) { NumberFormat = value; return this; }
        public CountdownComponent WithDestroyIfDone(bool value) { DestroyIfDone = value; return this; }

        internal void Write(Json json)
        {
            json.BeginObject();
            json.PropRaw("type", "Countdown");
            json.Prop("endTime", EndTime);
            json.Prop("startTime", StartTime);
            if (Step != 1) json.Prop("step", Step);
            if (Format != TimerFormat.None) json.PropRaw("timerFormat", Format.ToString());
            if (!string.IsNullOrEmpty(NumberFormat)) json.Prop("numberFormat", NumberFormat);
            if (!DestroyIfDone) json.Prop("destroyIfDone", false);
            if (!string.IsNullOrEmpty(Command)) json.Prop("command", Command);
            json.EndObject();
        }
    }
}
