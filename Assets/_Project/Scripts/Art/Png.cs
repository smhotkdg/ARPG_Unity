// 최소 PNG 인코더 (RGBA 8비트, 필터 없음) — 헤드리스 도구·에디터 굽기용. zlib = 헤더 + Deflate + Adler32.
using System;
using System.IO;
using System.IO.Compression;

namespace Game.Art
{
    public static class Png
    {
        static readonly uint[] crcTable = MakeCrc();
        static uint[] MakeCrc()
        {
            var t = new uint[256];
            for (uint n = 0; n < 256; n++) { var c = n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xedb88320u ^ (c >> 1) : c >> 1; t[n] = c; }
            return t;
        }
        static uint Crc(byte[] type, byte[] data)
        {
            uint c = 0xffffffff;
            foreach (var b in type) c = crcTable[(c ^ b) & 0xff] ^ (c >> 8);
            foreach (var b in data) c = crcTable[(c ^ b) & 0xff] ^ (c >> 8);
            return c ^ 0xffffffff;
        }
        static void BE(Stream s, uint v) { s.WriteByte((byte)(v >> 24)); s.WriteByte((byte)(v >> 16)); s.WriteByte((byte)(v >> 8)); s.WriteByte((byte)v); }
        static void Chunk(Stream s, string type, byte[] data)
        {
            var t = System.Text.Encoding.ASCII.GetBytes(type);
            BE(s, (uint)data.Length); s.Write(t, 0, 4); s.Write(data, 0, data.Length); BE(s, Crc(t, data));
        }
        /// <summary>rgba: 위쪽 행부터 W*H*4</summary>
        public static byte[] Encode(int w, int h, byte[] rgba)
        {
            var raw = new byte[(w * 4 + 1) * h];
            for (int y = 0; y < h; y++) { raw[y * (w * 4 + 1)] = 0; Buffer.BlockCopy(rgba, y * w * 4, raw, y * (w * 4 + 1) + 1, w * 4); }
            byte[] deflated;
            using (var ms = new MemoryStream())
            {
                using (var ds = new DeflateStream(ms, CompressionLevel.Optimal, true)) ds.Write(raw, 0, raw.Length);
                deflated = ms.ToArray();
            }
            uint a = 1, b = 0; foreach (var x in raw) { a = (a + x) % 65521; b = (b + a) % 65521; }
            var z = new byte[deflated.Length + 6];
            z[0] = 0x78; z[1] = 0x9c; Buffer.BlockCopy(deflated, 0, z, 2, deflated.Length);
            var ad = (b << 16) | a; z[z.Length - 4] = (byte)(ad >> 24); z[z.Length - 3] = (byte)(ad >> 16); z[z.Length - 2] = (byte)(ad >> 8); z[z.Length - 1] = (byte)ad;
            using (var o = new MemoryStream())
            {
                o.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
                var hdr = new byte[13];
                hdr[0] = (byte)(w >> 24); hdr[1] = (byte)(w >> 16); hdr[2] = (byte)(w >> 8); hdr[3] = (byte)w;
                hdr[4] = (byte)(h >> 24); hdr[5] = (byte)(h >> 16); hdr[6] = (byte)(h >> 8); hdr[7] = (byte)h;
                hdr[8] = 8; hdr[9] = 6; hdr[10] = 0; hdr[11] = 0; hdr[12] = 0;
                Chunk(o, "IHDR", hdr); Chunk(o, "IDAT", z); Chunk(o, "IEND", new byte[0]);
                return o.ToArray();
            }
        }
        public static void Save(string path, Canvas c) => File.WriteAllBytes(path, Encode(c.W, c.H, c.ToBytes()));
    }
}
