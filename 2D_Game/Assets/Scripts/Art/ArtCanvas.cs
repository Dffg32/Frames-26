using System;
using System.Collections.Generic;

// A small vector painter used to draw the game's sprites in code, so no image assets are needed.
// Shapes are signed distance functions (negative inside), which gives smooth anti-aliased edges
// at any resolution. Nothing here depends on Unity: PixelArt turns the result into sprites.
// All coordinates are in world units, with (0, 0) at the bottom-left corner of the picture.

// A color with straight (not premultiplied) alpha, every channel in 0..1.
public struct ArtColor
{
    public float R, G, B, A;

    public ArtColor(float r, float g, float b, float a = 1f) { R = r; G = g; B = b; A = a; }

    public static readonly ArtColor Clear = new(0f, 0f, 0f, 0f);
    public static readonly ArtColor White = new(1f, 1f, 1f);

    // "#rrggbb" or "#rrggbbaa".
    public static ArtColor Hex(string hex)
    {
        int Part(int i) => Convert.ToInt32(hex.Substring(1 + i * 2, 2), 16);
        return new ArtColor(Part(0) / 255f, Part(1) / 255f, Part(2) / 255f, hex.Length > 7 ? Part(3) / 255f : 1f);
    }

    public ArtColor WithAlpha(float a) => new(R, G, B, a);

    public ArtColor Mix(ArtColor other, float t) => new(
        R + (other.R - R) * t, G + (other.G - G) * t, B + (other.B - B) * t, A + (other.A - A) * t);

    // Lighter toward a warm white and darker toward a deep violet, which reads better than gray.
    public ArtColor Lighter(float t) => Mix(new ArtColor(1f, 0.98f, 0.92f, A), t);
    public ArtColor Darker(float t) => Mix(new ArtColor(0.12f, 0.06f, 0.2f, A), t);

    public static implicit operator Paint(ArtColor c) => (x, y) => c;
}

// The color of a shape at each point.
public delegate ArtColor Paint(float x, float y);

public static class Paints
{
    // A gradient from c0 at (x0, y0) to c1 at (x1, y1).
    public static Paint Linear(float x0, float y0, ArtColor c0, float x1, float y1, ArtColor c1)
    {
        float dx = x1 - x0, dy = y1 - y0, len2 = dx * dx + dy * dy;
        return (x, y) => c0.Mix(c1, Clamp01(((x - x0) * dx + (y - y0) * dy) / len2));
    }

    public static Paint Vertical(float y0, ArtColor c0, float y1, ArtColor c1) => Linear(0f, y0, c0, 0f, y1, c1);

    // c0 at the center, c1 at the given radius and beyond.
    public static Paint Radial(float cx, float cy, float radius, ArtColor c0, ArtColor c1) =>
        (x, y) => c0.Mix(c1, Clamp01(MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radius));

    // Several colors spread evenly from the center outward.
    public static Paint Radial(float cx, float cy, float radius, params ArtColor[] stops) => (x, y) =>
    {
        float t = Clamp01(MathF.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) / radius) * (stops.Length - 1);
        int i = Math.Min((int)t, stops.Length - 2);
        return stops[i].Mix(stops[i + 1], t - i);
    };

    // Adds a little texture: the paint gets darker where the noise is high.
    public static Paint Grain(this Paint paint, float amount, float cells, int seed) => (x, y) =>
        paint(x, y).Darker((Noise.Fractal(x, y, cells, seed) - 0.5f) * 2f * amount);

    public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
}

public sealed class Shape
{
    const float Far = 1e4f;

    public readonly Func<float, float, float> Sdf;
    public readonly float MinX, MinY, MaxX, MaxY;

    public Shape(Func<float, float, float> sdf, float minX, float minY, float maxX, float maxY)
    {
        Sdf = sdf;
        MinX = minX; MinY = minY; MaxX = maxX; MaxY = maxY;
    }

    static float Len(float x, float y) => MathF.Sqrt(x * x + y * y);

    public static Shape Circle(float cx, float cy, float r) =>
        new((x, y) => Len(x - cx, y - cy) - r, cx - r, cy - r, cx + r, cy + r);

    public static Shape Ellipse(float cx, float cy, float rx, float ry) => new((x, y) =>
    {
        float px = x - cx, py = y - cy;
        float k0 = Len(px / rx, py / ry), k1 = Len(px / (rx * rx), py / (ry * ry));
        return k1 < 1e-6f ? -MathF.Min(rx, ry) : k0 * (k0 - 1f) / k1;
    }, cx - rx, cy - ry, cx + rx, cy + ry);

    // A box from its center and half sizes, with rounded corners of radius r.
    public static Shape Box(float cx, float cy, float hw, float hh, float r = 0f) => new((x, y) =>
    {
        float qx = MathF.Abs(x - cx) - hw + r, qy = MathF.Abs(y - cy) - hh + r;
        return Len(MathF.Max(qx, 0f), MathF.Max(qy, 0f)) + MathF.Min(MathF.Max(qx, qy), 0f) - r;
    }, cx - hw, cy - hh, cx + hw, cy + hh);

    // A box from two corners.
    public static Shape Rect(float x0, float y0, float x1, float y1, float r = 0f) =>
        Box((x0 + x1) / 2f, (y0 + y1) / 2f, MathF.Abs(x1 - x0) / 2f, MathF.Abs(y1 - y0) / 2f, r);

    public static Shape Capsule(float ax, float ay, float bx, float by, float r) => Tapered(ax, ay, r, bx, by, r);

    // A line from a to b whose thickness goes from radius ra to rb: limbs, spikes, flame tongues.
    public static Shape Tapered(float ax, float ay, float ra, float bx, float by, float rb)
    {
        float dx = bx - ax, dy = by - ay, len2 = MathF.Max(dx * dx + dy * dy, 1e-9f);
        return new((x, y) =>
        {
            float px = x - ax, py = y - ay;
            float h = Paints.Clamp01((px * dx + py * dy) / len2);
            return Len(px - dx * h, py - dy * h) - (ra + (rb - ra) * h);
        }, MathF.Min(ax - ra, bx - rb), MathF.Min(ay - ra, by - rb), MathF.Max(ax + ra, bx + rb), MathF.Max(ay + ra, by + rb));
    }

    // A chain of tapered segments through the given points (x, y, radius triples).
    public static Shape Path(params float[] xyr)
    {
        Shape s = null;
        for (int i = 0; i + 5 < xyr.Length; i += 3)
        {
            var seg = Tapered(xyr[i], xyr[i + 1], xyr[i + 2], xyr[i + 3], xyr[i + 4], xyr[i + 5]);
            s = s == null ? seg : s | seg;
        }
        return s;
    }

    // Any polygon, from its corners as x, y pairs.
    public static Shape Polygon(params float[] xy)
    {
        int n = xy.Length / 2;
        float minX = Far, minY = Far, maxX = -Far, maxY = -Far;
        for (int i = 0; i < n; i++)
        {
            minX = MathF.Min(minX, xy[i * 2]); maxX = MathF.Max(maxX, xy[i * 2]);
            minY = MathF.Min(minY, xy[i * 2 + 1]); maxY = MathF.Max(maxY, xy[i * 2 + 1]);
        }
        return new((x, y) =>
        {
            float d = (x - xy[0]) * (x - xy[0]) + (y - xy[1]) * (y - xy[1]);
            float s = 1f;
            for (int i = 0, j = n - 1; i < n; j = i, i++)
            {
                float vix = xy[i * 2], viy = xy[i * 2 + 1], vjx = xy[j * 2], vjy = xy[j * 2 + 1];
                float ex = vjx - vix, ey = vjy - viy, wx = x - vix, wy = y - viy;
                float h = Paints.Clamp01((wx * ex + wy * ey) / (ex * ex + ey * ey));
                float bx = wx - ex * h, by = wy - ey * h;
                d = MathF.Min(d, bx * bx + by * by);
                bool c1 = y >= viy, c2 = y < vjy, c3 = ex * wy > ey * wx;
                if ((c1 && c2 && c3) || (!c1 && !c2 && !c3)) s = -s;
            }
            return s * MathF.Sqrt(d);
        }, minX, minY, maxX, maxY);
    }

    // A star with n points; rotation in degrees (0 = a point straight up).
    public static Shape Star(float cx, float cy, float outer, float inner, int points, float rotation = 0f)
    {
        var xy = new float[points * 4];
        for (int i = 0; i < points * 2; i++)
        {
            float angle = (90f + rotation) * MathF.PI / 180f + i * MathF.PI / points;
            float r = i % 2 == 0 ? outer : inner;
            xy[i * 2] = cx + MathF.Cos(angle) * r;
            xy[i * 2 + 1] = cy + MathF.Sin(angle) * r;
        }
        return Polygon(xy);
    }

    // Everything above (or below) a horizontal line; useful to cut shapes.
    public static Shape Above(float y0) => new((x, y) => y0 - y, -Far, y0, Far, Far);
    public static Shape Below(float y0) => new((x, y) => y - y0, -Far, -Far, Far, y0);
    public static Shape LeftOf(float x0) => new((x, y) => x - x0, -Far, -Far, x0, Far);
    public static Shape RightOf(float x0) => new((x, y) => x0 - x, x0, -Far, Far, Far);

    // Below a wavy line: y < baseline + amplitude * sin(2π (x * waves + phase)).
    public static Shape Wave(float baseline, float amplitude, float waves, float phase = 0f) => new(
        (x, y) => (y - baseline - amplitude * MathF.Sin(2f * MathF.PI * (x * waves + phase))) * 0.7f,
        -Far, -Far, Far, baseline + MathF.Abs(amplitude));

    public Shape Grow(float d) => new((x, y) => Sdf(x, y) - d, MinX - d, MinY - d, MaxX + d, MaxY + d);

    // Just the rim of the shape, `width` wide and centered on its edge.
    public Shape Ring(float width) => new((x, y) => MathF.Abs(Sdf(x, y)) - width / 2f,
        MinX - width, MinY - width, MaxX + width, MaxY + width);

    public Shape Move(float dx, float dy) => new((x, y) => Sdf(x - dx, y - dy), MinX + dx, MinY + dy, MaxX + dx, MaxY + dy);

    // Mirrored around the vertical line x = axis.
    public Shape MirrorX(float axis) => new((x, y) => Sdf(2f * axis - x, y), 2f * axis - MaxX, MinY, 2f * axis - MinX, MaxY);

    // Rotated by `degrees` (counterclockwise) around (cx, cy).
    public Shape Rotate(float degrees, float cx, float cy)
    {
        float a = degrees * MathF.PI / 180f, cos = MathF.Cos(a), sin = MathF.Sin(a);
        // The bounding box of the rotated bounds.
        float hw = (MaxX - MinX) / 2f, hh = (MaxY - MinY) / 2f, mx = (MinX + MaxX) / 2f - cx, my = (MinY + MaxY) / 2f - cy;
        float rx = cx + mx * cos - my * sin, ry = cy + mx * sin + my * cos;
        float ex = MathF.Abs(hw * cos) + MathF.Abs(hh * sin), ey = MathF.Abs(hw * sin) + MathF.Abs(hh * cos);
        return new((x, y) =>
        {
            float px = x - cx, py = y - cy;
            return Sdf(cx + px * cos + py * sin, cy - px * sin + py * cos);
        }, rx - ex, ry - ey, rx + ex, ry + ey);
    }

    // Squashes or stretches the shape around (cx, cy). Distances stay roughly right for mild scales.
    public Shape Scale(float sx, float sy, float cx, float cy) => new(
        (x, y) => Sdf(cx + (x - cx) / sx, cy + (y - cy) / sy) * MathF.Min(sx, sy),
        cx + (MinX - cx) * sx, cy + (MinY - cy) * sy, cx + (MaxX - cx) * sx, cy + (MaxY - cy) * sy);

    // A union whose joins are rounded off over the distance k: blobby shapes like slime and clouds.
    public Shape Blend(Shape other, float k) => new((x, y) =>
    {
        float a = Sdf(x, y), b = other.Sdf(x, y);
        float h = Paints.Clamp01(0.5f + 0.5f * (b - a) / k);
        return b + (a - b) * h - k * h * (1f - h);
    }, MathF.Min(MinX, other.MinX) - k, MathF.Min(MinY, other.MinY) - k, MathF.Max(MaxX, other.MaxX) + k, MathF.Max(MaxY, other.MaxY) + k);

    public static Shape operator |(Shape a, Shape b) => new((x, y) => MathF.Min(a.Sdf(x, y), b.Sdf(x, y)),
        MathF.Min(a.MinX, b.MinX), MathF.Min(a.MinY, b.MinY), MathF.Max(a.MaxX, b.MaxX), MathF.Max(a.MaxY, b.MaxY));

    public static Shape operator &(Shape a, Shape b) => new((x, y) => MathF.Max(a.Sdf(x, y), b.Sdf(x, y)),
        MathF.Max(a.MinX, b.MinX), MathF.Max(a.MinY, b.MinY), MathF.Min(a.MaxX, b.MaxX), MathF.Min(a.MaxY, b.MaxY));

    public static Shape operator -(Shape a, Shape b) => new((x, y) => MathF.Max(a.Sdf(x, y), -b.Sdf(x, y)),
        a.MinX, a.MinY, a.MaxX, a.MaxY);
}

// Smooth random patterns that repeat every world unit, so tiles placed side by side join seamlessly.
public static class Noise
{
    static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
        }
    }

    static int Wrap(int v, int period) => ((v % period) + period) % period;

    // Value noise in 0..1 with `cells` cells per unit, repeating every unit.
    public static float Value(float x, float y, int cells, int seed)
    {
        float fx = x * cells, fy = y * cells;
        int x0 = (int)MathF.Floor(fx), y0 = (int)MathF.Floor(fy);
        float tx = fx - x0, ty = fy - y0;
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);
        float Corner(int dx, int dy) => Hash(Wrap(x0 + dx, cells), Wrap(y0 + dy, cells), seed);
        float top = Corner(0, 1) + (Corner(1, 1) - Corner(0, 1)) * tx;
        float bottom = Corner(0, 0) + (Corner(1, 0) - Corner(0, 0)) * tx;
        return bottom + (top - bottom) * ty;
    }

    // Three octaves of value noise, in 0..1.
    public static float Fractal(float x, float y, float cells, int seed)
    {
        int c = Math.Max(1, (int)cells);
        return Value(x, y, c, seed) * 0.57f + Value(x, y, c * 2, seed + 1) * 0.29f + Value(x, y, c * 4, seed + 2) * 0.14f;
    }

    // Cells around random points that repeat every unit (cobblestones, cracks).
    // Returns the distance to the nearest point, the gap to the second nearest, and the nearest point's id.
    public static (float nearest, float edge, int id) Cells(float x, float y, int count, int seed)
    {
        float d1 = 9f, d2 = 9f;
        int id = 0;
        float fx = x - MathF.Floor(x), fy = y - MathF.Floor(y);
        for (int i = 0; i < count; i++)
        {
            float px = Hash(i, 0, seed), py = Hash(i, 1, seed);
            for (int ox = -1; ox <= 1; ox++)
                for (int oy = -1; oy <= 1; oy++)
                {
                    float dx = px + ox - fx, dy = py + oy - fy;
                    float d = MathF.Sqrt(dx * dx + dy * dy);
                    if (d < d1) { d2 = d1; d1 = d; id = i; }
                    else if (d < d2) d2 = d;
                }
        }
        return (d1, d2 - d1, id);
    }

    public static float Random(int i, int seed) => Hash(i, 7, seed);
}

// The picture being drawn: premultiplied colors, row 0 at the bottom (as Unity textures expect).
public sealed class ArtCanvas
{
    public readonly int Width, Height;
    public readonly float Res; // pixels per world unit
    readonly float[] r, g, b, a;

    public ArtCanvas(float widthUnits, float heightUnits, float res)
    {
        Res = res;
        Width = Math.Max(1, (int)MathF.Round(widthUnits * res));
        Height = Math.Max(1, (int)MathF.Round(heightUnits * res));
        r = new float[Width * Height]; g = new float[Width * Height]; b = new float[Width * Height]; a = new float[Width * Height];
    }

    public float WidthUnits => Width / Res;
    public float HeightUnits => Height / Res;

    // Paints the shape, with anti-aliased edges.
    public void Fill(Shape shape, Paint paint, float opacity = 1f) => Cover(shape, 1f / Res, (d, px) =>
        Paints.Clamp01(0.5f - d * Res) * opacity, paint);

    // A soft halo that fades out over `radius` around the shape (and fills its inside).
    public void Glow(Shape shape, ArtColor color, float radius, float strength = 1f) => Cover(shape, radius, (d, px) =>
    {
        float t = d <= 0f ? 1f : Paints.Clamp01(1f - d / radius);
        return t * t * strength;
    }, color);

    // The cartoon look: a dark outline `width` thick, then the shape over it.
    public void Outlined(Shape shape, Paint paint, ArtColor line, float width)
    {
        Fill(shape.Grow(width), line);
        Fill(shape, paint);
    }

    void Cover(Shape shape, float margin, Func<float, float, float> coverage, Paint paint)
    {
        int x0 = Math.Max(0, (int)MathF.Floor((shape.MinX - margin) * Res) - 1);
        int y0 = Math.Max(0, (int)MathF.Floor((shape.MinY - margin) * Res) - 1);
        int x1 = Math.Min(Width - 1, (int)MathF.Ceiling((shape.MaxX + margin) * Res) + 1);
        int y1 = Math.Min(Height - 1, (int)MathF.Ceiling((shape.MaxY + margin) * Res) + 1);
        for (int py = y0; py <= y1; py++)
        {
            float y = (py + 0.5f) / Res;
            for (int px = x0; px <= x1; px++)
            {
                float x = (px + 0.5f) / Res;
                float cov = coverage(shape.Sdf(x, y), x);
                if (cov <= 0f) continue;
                var c = paint(x, y);
                float sa = c.A * cov;
                if (sa <= 0f) continue;
                int i = py * Width + px;
                float keep = 1f - sa;
                r[i] = c.R * sa + r[i] * keep;
                g[i] = c.G * sa + g[i] * keep;
                b[i] = c.B * sa + b[i] * keep;
                a[i] = sa + a[i] * keep;
            }
        }
    }

    // Copies another canvas onto this one, its bottom-left corner at (x, y) in units.
    public void Draw(ArtCanvas src, float x, float y, bool flipX = false, float opacity = 1f)
    {
        int ox = (int)MathF.Round(x * Res), oy = (int)MathF.Round(y * Res);
        for (int sy = 0; sy < src.Height; sy++)
            for (int sx = 0; sx < src.Width; sx++)
            {
                int dx = ox + (flipX ? src.Width - 1 - sx : sx), dy = oy + sy;
                if (dx < 0 || dy < 0 || dx >= Width || dy >= Height) continue;
                int si = sy * src.Width + sx, di = dy * Width + dx;
                float sa = src.a[si] * opacity;
                if (sa <= 0f) continue;
                float keep = 1f - sa;
                r[di] = src.r[si] * opacity + r[di] * keep;
                g[di] = src.g[si] * opacity + g[di] * keep;
                b[di] = src.b[si] * opacity + b[di] * keep;
                a[di] = sa + a[di] * keep;
            }
    }

    // RGBA bytes, bottom row first, with straight alpha. Transparent pixels take the color of their
    // neighbors so that smooth filtering doesn't bleed dark fringes into the edges.
    public byte[] ToRgba32()
    {
        int n = Width * Height;
        var cr = new float[n]; var cg = new float[n]; var cb = new float[n];
        var known = new bool[n];
        for (int i = 0; i < n; i++)
        {
            if (a[i] <= 1e-4f) continue;
            cr[i] = r[i] / a[i]; cg[i] = g[i] / a[i]; cb[i] = b[i] / a[i];
            known[i] = true;
        }
        for (int pass = 0; pass < 3; pass++)
        {
            var next = (bool[])known.Clone();
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    int i = y * Width + x;
                    if (known[i]) continue;
                    float sr = 0f, sg = 0f, sb = 0f; int count = 0;
                    for (int oy = -1; oy <= 1; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = x + ox, ny = y + oy;
                            if (nx < 0 || ny < 0 || nx >= Width || ny >= Height) continue;
                            int j = ny * Width + nx;
                            if (!known[j]) continue;
                            sr += cr[j]; sg += cg[j]; sb += cb[j]; count++;
                        }
                    if (count == 0) continue;
                    cr[i] = sr / count; cg[i] = sg / count; cb[i] = sb / count;
                    next[i] = true;
                }
            known = next;
        }
        var bytes = new byte[n * 4];
        for (int i = 0; i < n; i++)
        {
            bytes[i * 4] = ToByte(cr[i]);
            bytes[i * 4 + 1] = ToByte(cg[i]);
            bytes[i * 4 + 2] = ToByte(cb[i]);
            bytes[i * 4 + 3] = ToByte(a[i]);
        }
        return bytes;
    }

    static byte ToByte(float v) => (byte)MathF.Round(Paints.Clamp01(v) * 255f);
}
