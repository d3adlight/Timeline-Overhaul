using System;
using System.IO;
using System.Text;
using Newtonsoft.Json.Linq;

namespace Timeline.Updates
{
    public class Release
    {
        public Version version;
        public string url;
        public string sha256;
        public long size;
    }

    // The part of updating that needs nothing from the game, so it can run in the background and be tested without it.
    public static class UpdateFile
    {
        public const string Latest = "https://api.github.com/repos/d3adlight/Timeline-Overhaul/releases/latest";
        const string Downloads = "https://github.com/d3adlight/Timeline-Overhaul/releases/download/";
        const string FileName = "TimelineOverhaul.dll";
        const long Biggest = 64 * 1024 * 1024;

        // Throws when anything about the answer is not as expected.
        public static Release Read(string json) {
            JObject release = JObject.Parse(json);

            if ((bool?) release["draft"] == true || (bool?) release["prerelease"] == true) {
                throw new InvalidDataException("the newest version is not finished");
            }

            string tag = (string) release["tag_name"] ?? "";
            if (!Version.TryParse(tag.TrimStart('v'), out Version version)) {
                throw new InvalidDataException("unknown version name");
            }

            foreach (JToken asset in (release["assets"] as JArray) ?? new JArray()) {
                if ((string) asset["name"] != FileName) {
                    continue;
                }

                string url = (string) asset["browser_download_url"] ?? "";
                string digest = (string) asset["digest"] ?? "";
                long size = (long?) asset["size"] ?? 0;

                if (url != Downloads + tag + "/" + FileName) {
                    throw new InvalidDataException("the download is somewhere else");
                }
                if (!digest.StartsWith("sha256:") || digest.Length != 7 + 64) {
                    throw new InvalidDataException("there is no checksum");
                }
                if (size <= 0 || size > Biggest) {
                    throw new InvalidDataException("the size is wrong");
                }
                return new Release() { version = version, url = url, sha256 = digest.Substring(7).ToLowerInvariant(), size = size };
            }

            throw new InvalidDataException("the file is not there yet");
        }

        public static bool IsNewer(Version version, string current) {
            return version > Version.Parse(current);
        }

        // Puts the download in the place of the mod. The old file stays whole until the new one is known to be good.
        public static void Install(byte[] data, Release release, string modPath) {
            Check(data, release);

            // MelonLoader only loads files that end in .dll.
            string fresh = modPath + ".new";
            try {
                using (FileStream file = new FileStream(fresh, FileMode.Create, FileAccess.Write)) {
                    file.Write(data, 0, data.Length);
                    file.Flush(true);
                }
                Check(File.ReadAllBytes(fresh), release);

                File.WriteAllBytes(modPath + ".old", File.ReadAllBytes(modPath));

                // One step, so there is always a whole mod in the folder.
                File.Move(fresh, modPath, true);
            }
            finally {
                try {
                    File.Delete(fresh);
                }
                catch (Exception) {
                }
            }
        }

        static void Check(byte[] data, Release release) {
            if (data.LongLength != release.size) {
                throw new InvalidDataException("the download is not complete");
            }
            if (Sha256(data) != release.sha256) {
                throw new InvalidDataException("the download is damaged");
            }
        }

        // The one in .NET goes through Android itself, which is not set up inside the game.
        public static string Sha256(byte[] data) {
            uint[] h = { 0x6a09e667, 0xbb67ae85, 0x3c6ef372, 0xa54ff53a, 0x510e527f, 0x9b05688c, 0x1f83d9ab, 0x5be0cd19 };
            uint[] w = new uint[64];

            int whole = data.Length / 64 * 64;
            for (int i = 0; i < whole; i += 64) {
                Block(data, i, h, w);
            }

            int rest = data.Length - whole;
            byte[] end = new byte[rest < 56 ? 64 : 128];
            Array.Copy(data, whole, end, 0, rest);
            end[rest] = 0x80;
            ulong bits = (ulong) data.LongLength * 8;
            for (int i = 0; i < 8; i++) {
                end[end.Length - 1 - i] = (byte) (bits >> (8 * i));
            }
            for (int i = 0; i < end.Length; i += 64) {
                Block(end, i, h, w);
            }

            StringBuilder text = new StringBuilder(64);
            foreach (uint part in h) {
                text.Append(part.ToString("x8"));
            }
            return text.ToString();
        }

        static uint Turn(uint x, int by) {
            return (x >> by) | (x << (32 - by));
        }

        static void Block(byte[] data, int at, uint[] h, uint[] w) {
            for (int i = 0; i < 16; i++, at += 4) {
                w[i] = (uint) (data[at] << 24 | data[at + 1] << 16 | data[at + 2] << 8 | data[at + 3]);
            }
            for (int i = 16; i < 64; i++) {
                uint s0 = Turn(w[i - 15], 7) ^ Turn(w[i - 15], 18) ^ (w[i - 15] >> 3);
                uint s1 = Turn(w[i - 2], 17) ^ Turn(w[i - 2], 19) ^ (w[i - 2] >> 10);
                w[i] = w[i - 16] + s0 + w[i - 7] + s1;
            }

            uint a = h[0], b = h[1], c = h[2], d = h[3], e = h[4], f = h[5], g = h[6], k = h[7];
            for (int i = 0; i < 64; i++) {
                uint t1 = k + (Turn(e, 6) ^ Turn(e, 11) ^ Turn(e, 25)) + ((e & f) ^ (~e & g)) + K[i] + w[i];
                uint t2 = (Turn(a, 2) ^ Turn(a, 13) ^ Turn(a, 22)) + ((a & b) ^ (a & c) ^ (b & c));
                k = g; g = f; f = e; e = d + t1;
                d = c; c = b; b = a; a = t1 + t2;
            }
            h[0] += a; h[1] += b; h[2] += c; h[3] += d; h[4] += e; h[5] += f; h[6] += g; h[7] += k;
        }

        static readonly uint[] K = {
            0x428a2f98, 0x71374491, 0xb5c0fbcf, 0xe9b5dba5, 0x3956c25b, 0x59f111f1, 0x923f82a4, 0xab1c5ed5,
            0xd807aa98, 0x12835b01, 0x243185be, 0x550c7dc3, 0x72be5d74, 0x80deb1fe, 0x9bdc06a7, 0xc19bf174,
            0xe49b69c1, 0xefbe4786, 0x0fc19dc6, 0x240ca1cc, 0x2de92c6f, 0x4a7484aa, 0x5cb0a9dc, 0x76f988da,
            0x983e5152, 0xa831c66d, 0xb00327c8, 0xbf597fc7, 0xc6e00bf3, 0xd5a79147, 0x06ca6351, 0x14292967,
            0x27b70a85, 0x2e1b2138, 0x4d2c6dfc, 0x53380d13, 0x650a7354, 0x766a0abb, 0x81c2c92e, 0x92722c85,
            0xa2bfe8a1, 0xa81a664b, 0xc24b8b70, 0xc76c51a3, 0xd192e819, 0xd6990624, 0xf40e3585, 0x106aa070,
            0x19a4c116, 0x1e376c08, 0x2748774c, 0x34b0bcb5, 0x391c0cb3, 0x4ed8aa4a, 0x5b9cca4f, 0x682e6ff3,
            0x748f82ee, 0x78a5636f, 0x84c87814, 0x8cc70208, 0x90befffa, 0xa4506ceb, 0xbef9a3f7, 0xc67178f2
        };
    }
}
