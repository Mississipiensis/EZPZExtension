// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

namespace EZPZ.UI
{
    // A small GIF decoder and PNG encoder, so animated images can be split into frames on any server
    // without image libraries. Pure managed code, safe to run off the main thread.
    internal static class ImageCodec
    {
        internal sealed class Frame
        {
            public byte[] Rgba;
            public int DelayMs;
        }

        // Decodes every frame of a GIF, composited the way browsers show it. Returns null if the data is
        // not a GIF or breaks the limits.
        internal static List<Frame> DecodeGif(byte[] data, int maxFrames, int maxSide, out int width, out int height)
        {
            width = height = 0;
            if (data == null || data.Length < 13 || data[0] != 'G' || data[1] != 'I' || data[2] != 'F') return null;
            int pos = 6;
            width = data[pos] | data[pos + 1] << 8;
            height = data[pos + 2] | data[pos + 3] << 8;
            if (width <= 0 || height <= 0 || width > maxSide || height > maxSide) return null;
            int flags = data[pos + 4];
            pos += 7;
            byte[] globalTable = null;
            if ((flags & 0x80) != 0)
            {
                int size = 3 << ((flags & 7) + 1);
                if (pos + size > data.Length) return null;
                globalTable = new byte[size];
                Buffer.BlockCopy(data, pos, globalTable, 0, size);
                pos += size;
            }

            List<Frame> frames = new List<Frame>();
            byte[] canvas = new byte[width * height * 4];
            byte[] previous = null;
            int delay = 100, disposal = 0, transparent = -1;

            while (pos < data.Length)
            {
                int block = data[pos++];
                if (block == 0x3B) break;
                if (block == 0x21)
                {
                    if (pos >= data.Length) break;
                    int label = data[pos++];
                    if (label == 0xF9 && pos + 5 < data.Length && data[pos] == 4)
                    {
                        int packed = data[pos + 1];
                        disposal = (packed >> 2) & 7;
                        delay = (data[pos + 2] | data[pos + 3] << 8) * 10;
                        transparent = (packed & 1) != 0 ? data[pos + 4] : -1;
                    }
                    pos = SkipBlocks(data, pos);
                    continue;
                }
                if (block != 0x2C || pos + 9 > data.Length) break;

                int left = data[pos] | data[pos + 1] << 8, top = data[pos + 2] | data[pos + 3] << 8;
                int w = data[pos + 4] | data[pos + 5] << 8, h = data[pos + 6] | data[pos + 7] << 8;
                int imageFlags = data[pos + 8];
                pos += 9;
                // A frame may hang past the canvas and is clipped, but never larger than the canvas in all.
                if (w <= 0 || h <= 0 || (long)w * h > (long)width * height) break;
                byte[] table = globalTable;
                if ((imageFlags & 0x80) != 0)
                {
                    int size = 3 << ((imageFlags & 7) + 1);
                    if (pos + size > data.Length) break;
                    table = new byte[size];
                    Buffer.BlockCopy(data, pos, table, 0, size);
                    pos += size;
                }
                if (table == null || pos >= data.Length) break;
                int minCode = data[pos++];
                byte[] lzw = ReadBlocks(data, ref pos);
                byte[] indices = Lzw(lzw, minCode, w * h);
                if (indices == null) break;

                if (disposal == 3) previous = (byte[])canvas.Clone();
                bool interlaced = (imageFlags & 0x40) != 0;
                for (int row = 0; row < h; row++)
                {
                    int y = top + (interlaced ? InterlacedRow(row, h) : row);
                    if (y < 0 || y >= height) continue;
                    for (int x = 0; x < w; x++)
                    {
                        int cx = left + x;
                        if (cx < 0 || cx >= width) continue;
                        int index = indices[row * w + x];
                        if (index == transparent || index * 3 + 2 >= table.Length) continue;
                        int o = (y * width + cx) * 4;
                        canvas[o] = table[index * 3];
                        canvas[o + 1] = table[index * 3 + 1];
                        canvas[o + 2] = table[index * 3 + 2];
                        canvas[o + 3] = 255;
                    }
                }
                frames.Add(new Frame { Rgba = (byte[])canvas.Clone(), DelayMs = delay <= 10 ? 100 : delay });
                if (frames.Count >= maxFrames) break;

                if (disposal == 2)
                {
                    for (int row = 0; row < h; row++)
                    {
                        int y = top + row;
                        if (y < 0 || y >= height) continue;
                        for (int x = 0; x < w; x++)
                        {
                            int cx = left + x;
                            if (cx >= 0 && cx < width) Array.Clear(canvas, (y * width + cx) * 4, 4);
                        }
                    }
                }
                else if (disposal == 3 && previous != null)
                {
                    canvas = previous;
                }
                delay = 100;
                disposal = 0;
                transparent = -1;
            }
            return frames.Count > 0 ? frames : null;
        }

        private static int InterlacedRow(int row, int height)
        {
            int pass1 = (height + 7) / 8, pass2 = (height + 3) / 8, pass3 = (height + 1) / 4;
            if (row < pass1) return row * 8;
            row -= pass1;
            if (row < pass2) return 4 + row * 8;
            row -= pass2;
            if (row < pass3) return 2 + row * 4;
            row -= pass3;
            return 1 + row * 2;
        }

        private static int SkipBlocks(byte[] data, int pos)
        {
            while (pos < data.Length)
            {
                int size = data[pos++];
                if (size == 0) break;
                pos += size;
            }
            return pos;
        }

        private static byte[] ReadBlocks(byte[] data, ref int pos)
        {
            MemoryStream ms = new MemoryStream();
            while (pos < data.Length)
            {
                int size = data[pos++];
                if (size == 0) break;
                if (pos + size > data.Length) size = data.Length - pos;
                ms.Write(data, pos, size);
                pos += size;
            }
            return ms.ToArray();
        }

        private static byte[] Lzw(byte[] input, int minCode, int pixels)
        {
            if (minCode < 2 || minCode > 8) return null;
            int clear = 1 << minCode, end = clear + 1;
            int codeSize = minCode + 1, next = end + 1;
            short[] prefix = new short[4096];
            byte[] suffix = new byte[4096];
            byte[] stack = new byte[4097];
            for (int i = 0; i < clear; i++) suffix[i] = (byte)i;
            byte[] output = new byte[pixels];
            int outPos = 0, bits = 0, buffer = 0, oldCode = -1, first = 0, inPos = 0;

            while (outPos < pixels)
            {
                while (bits < codeSize)
                {
                    if (inPos >= input.Length) return output;
                    buffer |= input[inPos++] << bits;
                    bits += 8;
                }
                int code = buffer & ((1 << codeSize) - 1);
                buffer >>= codeSize;
                bits -= codeSize;

                if (code == clear) { codeSize = minCode + 1; next = end + 1; oldCode = -1; continue; }
                if (code == end) break;
                if (oldCode == -1)
                {
                    if (code >= clear) return output;
                    output[outPos++] = suffix[code];
                    oldCode = first = code;
                    continue;
                }
                int inCode = code, top = 0;
                if (code >= next)
                {
                    stack[top++] = (byte)first;
                    code = oldCode;
                }
                while (code >= clear)
                {
                    if (top >= stack.Length - 1) return output;
                    stack[top++] = suffix[code];
                    code = prefix[code];
                }
                first = suffix[code];
                stack[top++] = (byte)first;
                if (next < 4096)
                {
                    prefix[next] = (short)oldCode;
                    suffix[next] = (byte)first;
                    next++;
                    if (next == 1 << codeSize && codeSize < 12) codeSize++;
                }
                oldCode = inCode;
                while (top > 0 && outPos < pixels) output[outPos++] = stack[--top];
            }
            return output;
        }

        // Encodes RGBA pixels (top row first) as a PNG.
        internal static byte[] EncodePng(byte[] rgba, int width, int height)
        {
            MemoryStream raw = new MemoryStream(height * (width * 4 + 1));
            for (int y = 0; y < height; y++)
            {
                raw.WriteByte(0);
                raw.Write(rgba, y * width * 4, width * 4);
            }
            byte[] pixels = raw.ToArray();

            MemoryStream deflated = new MemoryStream();
            deflated.WriteByte(0x78);
            deflated.WriteByte(0x9C);
            using (DeflateStream deflate = new DeflateStream(deflated, CompressionLevel.Optimal, true)) deflate.Write(pixels, 0, pixels.Length);
            uint adler = Adler32(pixels);
            deflated.WriteByte((byte)(adler >> 24));
            deflated.WriteByte((byte)(adler >> 16));
            deflated.WriteByte((byte)(adler >> 8));
            deflated.WriteByte((byte)adler);

            MemoryStream png = new MemoryStream();
            png.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
            byte[] header = new byte[13];
            WriteBig(header, 0, (uint)width);
            WriteBig(header, 4, (uint)height);
            header[8] = 8;   // bit depth
            header[9] = 6;   // RGBA
            Chunk(png, "IHDR", header);
            Chunk(png, "IDAT", deflated.ToArray());
            Chunk(png, "IEND", new byte[0]);
            return png.ToArray();
        }

        private static void Chunk(Stream s, string type, byte[] data)
        {
            byte[] length = new byte[4];
            WriteBig(length, 0, (uint)data.Length);
            s.Write(length, 0, 4);
            byte[] typeBytes = { (byte)type[0], (byte)type[1], (byte)type[2], (byte)type[3] };
            s.Write(typeBytes, 0, 4);
            s.Write(data, 0, data.Length);
            uint crc = Crc32(typeBytes, 0xFFFFFFFFu);
            crc = Crc32(data, crc) ^ 0xFFFFFFFFu;
            byte[] crcBytes = new byte[4];
            WriteBig(crcBytes, 0, crc);
            s.Write(crcBytes, 0, 4);
        }

        private static void WriteBig(byte[] b, int at, uint v)
        {
            b[at] = (byte)(v >> 24); b[at + 1] = (byte)(v >> 16); b[at + 2] = (byte)(v >> 8); b[at + 3] = (byte)v;
        }

        private static uint[] _crcTable;

        private static uint Crc32(byte[] data, uint crc)
        {
            uint[] table = _crcTable;
            if (table == null)
            {
                table = new uint[256];
                for (uint n = 0; n < 256; n++)
                {
                    uint c = n;
                    for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                    table[n] = c;
                }
                _crcTable = table;
            }
            foreach (byte b in data) crc = table[(crc ^ b) & 0xFF] ^ (crc >> 8);
            return crc;
        }

        private static uint Adler32(byte[] data)
        {
            uint a = 1, b = 0;
            foreach (byte d in data)
            {
                a = (a + d) % 65521;
                b = (b + a) % 65521;
            }
            return (b << 16) | a;
        }

        internal static bool IsPng(byte[] d) => d != null && d.Length > 8 && d[0] == 137 && d[1] == 80 && d[2] == 78 && d[3] == 71;

        internal static bool IsJpg(byte[] d) => d != null && d.Length > 3 && d[0] == 0xFF && d[1] == 0xD8 && d[2] == 0xFF;

        internal static bool IsGif(byte[] d) => d != null && d.Length > 6 && d[0] == 'G' && d[1] == 'I' && d[2] == 'F';
    }
}
