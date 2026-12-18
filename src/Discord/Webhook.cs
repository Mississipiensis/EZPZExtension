// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Oxide.Core;
using Oxide.Core.Libraries;
using Oxide.Core.Plugins;

namespace EZPZ.Discord
{
    // Posts messages to a Discord webhook URL through Oxide's web request queue.
    public class DiscordWebhook
    {
        public class Response
        {
            public int Code { get; internal set; }
            public string Body { get; internal set; }
            public bool IsSuccess => Code >= 200 && Code < 300;
        }

        private static readonly Dictionary<string, string> Headers = new Dictionary<string, string> { ["Content-Type"] = "application/json" };
        private static readonly JsonSerializerSettings Settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, DefaultValueHandling = DefaultValueHandling.Ignore };

        private readonly Plugin _plugin;
        private readonly string _url;

        public DiscordWebhook(Plugin plugin, string url)
        {
            _plugin = plugin;
            _url = url;
        }

        public bool IsValid => !string.IsNullOrEmpty(_url) && _url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);

        // The message is serialized right away, so it can be disposed as soon as this returns.
        public void SendAsync(DiscordMessage message, Action<Response> callback = null)
        {
            if (message == null) return;
            if (!IsValid)
            {
                Interface.Oxide.LogWarning($"[{_plugin?.Name}] The Discord webhook URL is empty or not https, so the message was not sent.");
                return;
            }
            string body = JsonConvert.SerializeObject(message, Settings);
            Interface.Oxide.GetLibrary<WebRequests>().Enqueue(_url, body, (code, text) =>
            {
                if (code == 429)
                    WarnRateLimited();
                else if (code < 200 || code >= 300)
                    Interface.Oxide.LogWarning($"[{_plugin?.Name}] Discord webhook returned {code}: {text}");
                callback?.Invoke(new Response { Code = code, Body = text });
            }, _plugin, RequestMethod.POST, Headers);
        }

        private int _rateLimitedAt;
        private bool _rateLimitedOnce;

        // Discord dropped a message for sending too fast. Said at most once a minute per webhook, so a burst
        // shows up in the log without filling it.
        private void WarnRateLimited()
        {
            int now = Environment.TickCount;
            if (_rateLimitedOnce && unchecked(now - _rateLimitedAt) < 60000) return;
            _rateLimitedOnce = true;
            _rateLimitedAt = now;
            Interface.Oxide.LogWarning($"[{_plugin?.Name}] Discord is rate limiting this webhook, so some messages were not delivered. Send fewer at once.");
        }
    }

    public class DiscordMessage : IDisposable
    {
        [JsonProperty("content")] public string Content { get; set; }
        [JsonProperty("username")] public string Username { get; set; }
        [JsonProperty("avatar_url")] public string AvatarUrl { get; set; }
        [JsonProperty("tts")] public bool Tts { get; set; }
        [JsonProperty("embeds")] public List<DiscordEmbed> Embeds { get; set; }

        public static DiscordMessage Create() => new DiscordMessage();

        // Discord takes up to 2000 characters of content; longer text would get the whole message refused.
        public DiscordMessage WithContent(string content) { Content = content != null && content.Length > 2000 ? content.Substring(0, 2000) : content; return this; }
        public DiscordMessage WithUsername(string username) { Username = username; return this; }
        public DiscordMessage WithAvatarUrl(string url) { AvatarUrl = url; return this; }

        // Discord allows up to 10 embeds per message; extra ones are dropped.
        public DiscordMessage WithEmbed(DiscordEmbed embed)
        {
            if (embed == null) return this;
            Embeds ??= new List<DiscordEmbed>();
            if (Embeds.Count < 10) Embeds.Add(embed);
            return this;
        }

        public void Dispose() { Embeds = null; }
    }

    public class DiscordEmbed
    {
        public class EmbedField
        {
            [JsonProperty("name")] public string Name { get; set; }
            [JsonProperty("value")] public string Value { get; set; }
            [JsonProperty("inline")] public bool Inline { get; set; }
        }

        public class EmbedMedia
        {
            [JsonProperty("url")] public string Url { get; set; }
            [JsonProperty("proxy_url")] public string ProxyUrl { get; set; }
            [JsonProperty("height")] public int Height { get; set; }
            [JsonProperty("width")] public int Width { get; set; }
        }

        public class EmbedFooter
        {
            [JsonProperty("text")] public string Text { get; set; }
            [JsonProperty("icon_url")] public string IconUrl { get; set; }
        }

        public class EmbedAuthor
        {
            [JsonProperty("name")] public string Name { get; set; }
            [JsonProperty("url")] public string Url { get; set; }
            [JsonProperty("icon_url")] public string IconUrl { get; set; }
        }

        [JsonProperty("title")] public string Title { get; set; }
        [JsonProperty("description")] public string Description { get; set; }
        [JsonProperty("url")] public string Url { get; set; }
        [JsonProperty("color")] public int Color { get; set; }
        [JsonProperty("timestamp")] public string Timestamp { get; set; }
        [JsonProperty("image")] public EmbedMedia Image { get; set; }
        [JsonProperty("thumbnail")] public EmbedMedia Thumbnail { get; set; }
        [JsonProperty("footer")] public EmbedFooter Footer { get; set; }
        [JsonProperty("author")] public EmbedAuthor Author { get; set; }
        [JsonProperty("fields")] public List<EmbedField> Fields { get; set; }

        public static DiscordEmbed Create() => new DiscordEmbed();

        public DiscordEmbed WithTitle(string title) { Title = Limit(title, 256); return this; }
        public DiscordEmbed WithDescription(string description) { Description = Limit(description, 4096); return this; }
        public DiscordEmbed WithUrl(string url) { Url = url; return this; }
        public DiscordEmbed WithColor(DiscordColor color) { Color = color.Value; return this; }
        public DiscordEmbed WithTimestamp(DateTime time) { Timestamp = time.ToUniversalTime().ToString("o"); return this; }
        public DiscordEmbed WithImage(string url, string proxyUrl = null, int height = 0, int width = 0) { Image = new EmbedMedia { Url = url, ProxyUrl = proxyUrl, Height = height, Width = width }; return this; }
        public DiscordEmbed WithThumbnail(string url, string proxyUrl = null, int height = 0, int width = 0) { Thumbnail = new EmbedMedia { Url = url, ProxyUrl = proxyUrl, Height = height, Width = width }; return this; }
        public DiscordEmbed WithFooter(string text, string iconUrl = null) { Footer = new EmbedFooter { Text = Limit(text, 2048), IconUrl = iconUrl }; return this; }
        public DiscordEmbed WithAuthor(string name, string url = null, string iconUrl = null) { Author = new EmbedAuthor { Name = Limit(name, 256), Url = url, IconUrl = iconUrl }; return this; }

        public DiscordEmbed WithField(string name, string value, bool inline = false)
        {
            Fields ??= new List<EmbedField>();
            // Discord allows up to 25 fields and refuses the whole message for an empty name or value.
            if (Fields.Count >= 25) return this;
            Fields.Add(new EmbedField
            {
                Name = string.IsNullOrEmpty(name) ? "​" : Limit(name, 256),
                Value = string.IsNullOrEmpty(value) ? "​" : Limit(value, 1024),
                Inline = inline
            });
            return this;
        }

        private static string Limit(string s, int max) => s != null && s.Length > max ? s.Substring(0, max) : s;
    }

    public readonly struct DiscordColor
    {
        public readonly int Value;

        public DiscordColor(int rgb) { Value = rgb & 0xFFFFFF; }
        public DiscordColor(byte r, byte g, byte b) { Value = (r << 16) | (g << 8) | b; }

        public static DiscordColor Blurple => new DiscordColor(0x5865F2);
        public static DiscordColor Green => new DiscordColor(0x57F287);
        public static DiscordColor Yellow => new DiscordColor(0xFEE75C);
        public static DiscordColor Fuchsia => new DiscordColor(0xEB459E);
        public static DiscordColor Red => new DiscordColor(0xED4245);
        public static DiscordColor White => new DiscordColor(0xFFFFFF);
        public static DiscordColor Black => new DiscordColor(0x000000);
        public static DiscordColor Orange => new DiscordColor(0xE67E22);
        public static DiscordColor Gray => new DiscordColor(0x95A5A6);
    }
}
