# seshBox icon pipeline: source art (logo.png) -> transparent mark -> logo-256.png + multi-size seshbox.ico
# Handles both transparent-background and white-background source art.
# Small ico sizes are encoded as 32bpp BMP with alpha + AND mask so Windows renders
# transparency correctly in the taskbar; only the 256px entry uses PNG.
# Usage: powershell -NoProfile -ExecutionPolicy Bypass -File make-icons.ps1

$assets = 'C:\Users\bhara\projects\seshBox\Assets'

$cs = @"
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

public static class IconMaker
{
    // White matte -> transparency (un-blended), crop to mark, compose transparent master tile.
    public static void Process(string srcPath, string outDir)
    {
        Bitmap bmp;
        using (var src = new Bitmap(srcPath))
        {
            bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                g.DrawImage(src, new Rectangle(0, 0, src.Width, src.Height));
        }

        int w = bmp.Width, h = bmp.Height;
        var rect = new Rectangle(0, 0, w, h);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int stride = data.Stride;
        byte[] buf = new byte[stride * h];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);

        int minX = w, minY = h, maxX = -1, maxY = -1;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * stride + x * 4;
                byte srcA = buf[i + 3];

                // Source pixel already transparent: keep it transparent.
                if (srcA == 0)
                {
                    buf[i] = buf[i + 1] = buf[i + 2] = buf[i + 3] = 0;
                    continue;
                }

                // Semi-transparent source pixel (anti-aliased edge): trust its alpha as-is.
                if (srcA < 250)
                {
                    if (x < minX) minX = x;
                    if (x > maxX) maxX = x;
                    if (y < minY) minY = y;
                    if (y > maxY) maxY = y;
                    continue;
                }

                // Opaque pixel: key out white matte (for white-background source art).
                int b = buf[i], g2 = buf[i + 1], r = buf[i + 2];
                int mn = Math.Min(b, Math.Min(g2, r));
                double a;
                if (mn >= 245) a = 0;
                else if (mn <= 180) a = 1;
                else a = (245.0 - mn) / 65.0;

                if (a <= 0)
                {
                    buf[i] = buf[i + 1] = buf[i + 2] = buf[i + 3] = 0;
                    continue;
                }
                buf[i + 2] = (byte)Math.Max(0, Math.Min(255, (r - (1 - a) * 255) / a));
                buf[i + 1] = (byte)Math.Max(0, Math.Min(255, (g2 - (1 - a) * 255) / a));
                buf[i]     = (byte)Math.Max(0, Math.Min(255, (b - (1 - a) * 255) / a));
                buf[i + 3] = (byte)(a * 255);

                if (x < minX) minX = x;
                if (x > maxX) maxX = x;
                if (y < minY) minY = y;
                if (y > maxY) maxY = y;
            }
        }
        Marshal.Copy(buf, 0, data.Scan0, buf.Length);
        bmp.UnlockBits(data);
        if (maxX < 0) throw new Exception("Mark not found in source image");

        int pad = 2;
        minX = Math.Max(0, minX - pad); minY = Math.Max(0, minY - pad);
        maxX = Math.Min(w - 1, maxX + pad); maxY = Math.Min(h - 1, maxY + pad);
        var markRect = new Rectangle(minX, minY, maxX - minX + 1, maxY - minY + 1);

        const int canvas = 1024;
        const double ratio = 1.0; // full-bleed like other app icons
        using (var tile = new Bitmap(canvas, canvas, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(tile))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                double target = canvas * ratio;
                double scale = Math.Min(target / markRect.Width, target / markRect.Height);
                float fw = (float)(markRect.Width * scale);
                float fh = (float)(markRect.Height * scale);
                g.DrawImage(bmp, new RectangleF((canvas - fw) / 2f, (canvas - fh) / 2f, fw, fh),
                            markRect, GraphicsUnit.Pixel);
            }
            using (var b256 = Resize(tile, 256))
                b256.Save(Path.Combine(outDir, "logo-256.png"), ImageFormat.Png);

            WriteIco(tile, Path.Combine(outDir, "seshbox.ico"), new[] { 256, 64, 48, 32, 24, 16 });
        }
        bmp.Dispose();
    }

    public static Bitmap Resize(Bitmap src, int size)
    {
        var b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(b))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(src, new Rectangle(0, 0, size, size));
        }
        return b;
    }

    static void WriteIco(Bitmap tile, string icoPath, int[] sizes)
    {
        var entries = new List<byte[]>();
        foreach (int s in sizes)
            using (var b = Resize(tile, s))
                entries.Add(s >= 256 ? PngBytes(b) : BmpBytes(b));

        using (var fs = File.Create(icoPath))
        using (var bw = new BinaryWriter(fs))
        {
            bw.Write((ushort)0); bw.Write((ushort)1); bw.Write((ushort)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int k = 0; k < sizes.Length; k++)
            {
                int s = sizes[k];
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)(s >= 256 ? 0 : s));
                bw.Write((byte)0); bw.Write((byte)0);
                bw.Write((ushort)1); bw.Write((ushort)32);
                bw.Write((uint)entries[k].Length); bw.Write((uint)offset);
                offset += entries[k].Length;
            }
            foreach (var e in entries) bw.Write(e);
        }
    }

    static byte[] PngBytes(Bitmap b)
    {
        using (var ms = new MemoryStream()) { b.Save(ms, ImageFormat.Png); return ms.ToArray(); }
    }

    // 32bpp BMP ico entry: BITMAPINFOHEADER + bottom-up BGRA pixels + 1bpp AND mask.
    static byte[] BmpBytes(Bitmap b)
    {
        int s = b.Width;
        int xorStride = s * 4;
        int andStride = ((s + 31) / 32) * 4;

        var rect = new Rectangle(0, 0, s, s);
        var data = b.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        byte[] buf = new byte[data.Stride * s];
        Marshal.Copy(data.Scan0, buf, 0, buf.Length);
        b.UnlockBits(data);

        using (var ms = new MemoryStream())
        using (var w2 = new BinaryWriter(ms))
        {
            w2.Write(40); w2.Write(s); w2.Write(s * 2);
            w2.Write((ushort)1); w2.Write((ushort)32);
            w2.Write(0); w2.Write(xorStride * s + andStride * s);
            w2.Write(0); w2.Write(0); w2.Write(0); w2.Write(0);

            for (int y = s - 1; y >= 0; y--)
                w2.Write(buf, y * data.Stride, xorStride);

            for (int y = s - 1; y >= 0; y--)
            {
                byte[] row = new byte[andStride];
                for (int x = 0; x < s; x++)
                {
                    byte a = buf[y * data.Stride + x * 4 + 3];
                    if (a == 0) row[x / 8] |= (byte)(0x80 >> (x % 8));
                }
                w2.Write(row);
            }
            w2.Flush();
            return ms.ToArray();
        }
    }
}
"@
Add-Type -TypeDefinition $cs -ReferencedAssemblies System.Drawing

[IconMaker]::Process("$assets\logo.png", $assets)
Write-Output 'Done'
Get-ChildItem $assets | Select-Object Name, Length
