using System;

// Every picture in the game, drawn with ArtCanvas in a smooth cartoon style: dark outlines,
// gradients, highlights and soft glows. Sizes are in world units (a tile is 1 x 1) and match
// the colliders set up in Game, so the art can change without touching the gameplay.
// Characters face right unless their comment says otherwise (the game flips them as needed).
public static class SpriteBook
{
    // Pixels per world unit. The game draws at 128; previews can use other values.
    public static float Res = 128f;

    static readonly ArtColor Ink = ArtColor.Hex("#2b1d38");
    static readonly ArtColor White = ArtColor.White;
    const float Line = 0.035f;

    static ArtColor Hex(string hex) => ArtColor.Hex(hex);
    static ArtCanvas New(float width, float height) => new(width, height, Res);

    // ---------------------------------------------------------------- shared helpers

    // A shape with an outline, lit from the top left: a gradient, then a highlight rim on the
    // upper-left edge and a shadow rim on the lower-right one.
    static void Shaded(ArtCanvas c, Shape s, ArtColor color, float depth = 0.05f, float line = Line, ArtColor? ink = null)
    {
        if (line > 0f) c.Fill(s.Grow(line), ink ?? Ink);
        c.Fill(s, Paints.Linear(s.MinX, s.MaxY, color.Lighter(0.15f), s.MaxX, s.MinY, color.Darker(0.1f)));
        c.Fill(s - s.Move(-depth, depth), color.Darker(0.35f), 0.6f);
        c.Fill(s - s.Move(depth * 0.7f, -depth * 0.7f), color.Lighter(0.45f), 0.55f);
    }

    // A cartoon eye. look is the direction of the pupil (-1..1 on each axis).
    static void Eye(ArtCanvas c, float x, float y, float rx, float ry, float lookX = 0f, float lookY = 0f, float line = Line * 0.6f)
    {
        var white = Shape.Ellipse(x, y, rx, ry);
        c.Outlined(white, White, Ink, line);
        float px = x + lookX * rx * 0.42f, py = y + lookY * ry * 0.3f - ry * 0.08f;
        c.Fill(Shape.Ellipse(px, py, rx * 0.6f, ry * 0.66f) & white, Ink);
        c.Fill(Shape.Circle(px - rx * 0.2f, py + ry * 0.28f, rx * 0.26f), White);
    }

    // A glossy spot that makes a surface look shiny.
    static void Gloss(ArtCanvas c, float x, float y, float rx, float ry, float angle, float opacity = 0.75f) =>
        c.Fill(Shape.Ellipse(x, y, rx, ry).Rotate(angle, x, y), White, opacity);

    static void Blush(ArtCanvas c, float x, float y, float r) =>
        c.Fill(Shape.Ellipse(x, y, r, r * 0.6f), Hex("#ff6f91"), 0.45f);

    // Small round stones scattered over a tile, repeating every unit so neighboring tiles join up.
    static Shape Pebbles(int count, int seed, float rMin, float rMax, float squash = 0.7f) => new((x, y) =>
    {
        float best = 9f;
        for (int i = 0; i < count; i++)
        {
            float cx = Noise.Random(i * 3, seed), cy = Noise.Random(i * 3 + 1, seed);
            float rx = rMin + (rMax - rMin) * Noise.Random(i * 3 + 2, seed), ry = rx * squash;
            float dx = x - cx, dy = y - cy;
            dx -= MathF.Round(dx);
            dy -= MathF.Round(dy);
            float k = MathF.Sqrt(dx * dx / (rx * rx) + dy * dy / (ry * ry));
            best = MathF.Min(best, (k - 1f) * ry);
        }
        return best;
    }, 0f, 0f, 1f, 1f);

    // ---------------------------------------------------------------- the hero

    public struct HeroLook
    {
        public ArtColor Bandana, Shirt, Pants, Buttons;
    }

    public static readonly HeroLook Normal = new()
    {
        Bandana = Hex("#e8333f"), Shirt = Hex("#3c78e6"), Pants = Hex("#2a4596"), Buttons = Hex("#ffd23f"),
    };

    // With the fire power: white bandana, red clothes, orange buttons.
    public static readonly HeroLook Fire = new()
    {
        Bandana = Hex("#f6f1ea"), Shirt = Hex("#e23b3b"), Pants = Hex("#8f1f30"), Buttons = Hex("#ff9a1f"),
    };

    static readonly ArtColor Skin = Hex("#ffc99a"), Boot = Hex("#6b4129"), Hair = Hex("#6b3a1f");

    // The small hero is 1 x 1, the big one 1 x 2. Pivot at the feet.
    public static ArtCanvas Hero(HeroLook look, bool big, bool walk)
    {
        var c = New(1f, big ? 2f : 1f);
        float k = big ? 1f : 0.62f; // limb thickness scale

        // Where things go, for each size and pose.
        float hipY = big ? 0.74f : 0.2f, footY = big ? 0.07f : 0.055f;
        float shoulderY = big ? 1.26f : 0.34f, handY = big ? 0.84f : 0.22f;
        float backFoot = walk ? (big ? 0.25f : 0.3f) : (big ? 0.38f : 0.41f);
        float frontFoot = walk ? (big ? 0.77f : 0.72f) : (big ? 0.63f : 0.62f);
        float backHand = walk ? (big ? 0.46f : 0.44f) : (big ? 0.24f : 0.29f);
        float frontHand = walk ? (big ? 0.6f : 0.58f) : (big ? 0.8f : 0.72f);

        // Back arm, behind everything else.
        var backArm = Shape.Capsule(0.36f, shoulderY, backHand, handY + 0.04f * k, 0.065f * k);
        Shaded(c, backArm, look.Shirt.Darker(0.25f));
        Shaded(c, Shape.Circle(backHand, handY, 0.065f * k), Skin.Darker(0.15f));

        // Legs and boots.
        foreach (var (hipX, footX, behind) in new[] { (0.42f, backFoot, true), (0.6f, frontFoot, false) })
        {
            var pants = behind ? look.Pants.Darker(0.2f) : look.Pants;
            var leg = Shape.Capsule(hipX, hipY, footX - 0.01f, footY + 0.07f * k, big ? 0.088f : 0.047f);
            Shaded(c, leg, pants);
            float tilt = walk ? (footX < 0.5f ? 14f : -6f) : 0f;
            var boot = Shape.Box(footX + 0.025f, footY, 0.095f * MathF.Max(k, 0.85f), 0.06f * MathF.Max(k, 0.85f), 0.045f)
                .Rotate(tilt, footX, footY);
            Shaded(c, boot, behind ? Boot.Darker(0.2f) : Boot, 0.03f);
        }

        // Body.
        float bodyTop = big ? 1.38f : 0.41f, bodyBottom = big ? 0.68f : 0.15f;
        var body = Shape.Rect(0.27f, bodyBottom, 0.75f, bodyTop, big ? 0.13f : 0.08f);
        Shaded(c, body, look.Shirt, 0.06f);
        // Belt with a gold buckle.
        float beltY = big ? 0.76f : 0.185f, beltH = big ? 0.05f : 0.03f;
        c.Fill(body & Shape.Rect(0f, beltY - beltH, 1f, beltY + beltH), Hex("#4a2c1c"));
        Shaded(c, Shape.Box(0.6f, beltY, beltH * 1.3f, beltH * 1.25f, 0.015f), Hex("#ffd23f"), 0.012f, Line * 0.5f);
        // Buttons.
        for (int i = 0; i < (big ? 2 : 1); i++)
        {
            float by = big ? 1.2f - i * 0.17f : 0.29f;
            Shaded(c, Shape.Circle(0.6f, by, big ? 0.032f : 0.024f), look.Buttons, 0.012f, Line * 0.45f);
        }

        // Front arm.
        var frontArm = Shape.Capsule(0.64f, shoulderY, frontHand, handY + 0.04f * k, 0.065f * k);
        Shaded(c, frontArm, look.Shirt);
        Shaded(c, Shape.Circle(frontHand, handY, 0.068f * k), Skin);

        Head(c, 0.52f, big ? 1.64f : 0.65f, big ? 0.29f : 0.25f, look);
        return c;
    }

    static void Head(ArtCanvas c, float cx, float cy, float r, HeroLook look)
    {
        // Bandana tails, behind the head.
        float kx = cx - r * 0.86f, ky = cy + r * 0.45f;
        var tails = Shape.Tapered(kx, ky, r * 0.15f, cx - r * 1.4f, cy + r * 0.12f, r * 0.05f)
            | Shape.Tapered(kx, ky, r * 0.15f, cx - r * 1.32f, cy + r * 0.62f, r * 0.05f);
        Shaded(c, tails, look.Bandana.Darker(0.12f), r * 0.1f);

        var head = Shape.Circle(cx, cy, r);
        c.Fill(head.Grow(Line), Ink);
        c.Fill(head, Paints.Radial(cx - r * 0.25f, cy + r * 0.3f, r * 1.35f, Skin.Lighter(0.25f), Skin.Darker(0.18f)));

        // Hair at the back of the head, below the bandana.
        var hair = head & Shape.Ellipse(cx - r * 0.62f, cy + r * 0.15f, r * 0.62f, r * 0.8f);
        c.Fill(hair, Paints.Vertical(cy - r * 0.6f, Hair.Darker(0.2f), cy + r * 0.4f, Hair.Lighter(0.15f)));
        c.Fill(hair & Shape.Circle(cx - r * 0.8f, cy + r * 0.45f, r * 0.35f), Hair.Lighter(0.35f), 0.5f);
        // Ear, outlined in a soft skin shade so it doesn't read as another eye.
        Shaded(c, Shape.Ellipse(cx - r * 0.3f, cy - r * 0.2f, r * 0.13f, r * 0.17f), Skin, r * 0.05f, Line * 0.55f, Skin.Darker(0.5f));
        c.Fill(Shape.Ellipse(cx - r * 0.29f, cy - r * 0.21f, r * 0.05f, r * 0.08f), Skin.Darker(0.3f), 0.8f);

        // Face, looking right.
        Eye(c, cx + r * 0.17f, cy, r * 0.15f, r * 0.24f, 0.8f, 0f);
        Eye(c, cx + r * 0.62f, cy, r * 0.13f, r * 0.23f, 0.8f, 0f);
        Blush(c, cx + r * 0.08f, cy - r * 0.36f, r * 0.15f);
        // Nose and smile.
        c.Fill(Shape.Circle(cx + r * 0.93f, cy - r * 0.18f, r * 0.13f) & head.Grow(r * 0.1f), Skin.Darker(0.12f));
        var smile = Shape.Circle(cx + r * 0.5f, cy - r * 0.28f, r * 0.22f).Ring(r * 0.08f) & Shape.Below(cy - r * 0.34f);
        c.Fill(smile, Hex("#8c2a2a"));

        // Bandana: a cap over the top of the head, with white dots and a knot at the back.
        var cap = head.Grow(r * 0.05f) & Shape.Above(cy + r * 0.3f);
        c.Fill(cap.Grow(Line), Ink);
        c.Fill(cap, Paints.Vertical(cy + r * 0.3f, look.Bandana.Darker(0.12f), cy + r, look.Bandana.Lighter(0.12f)));
        var dotColor = look.Bandana.R + look.Bandana.G + look.Bandana.B > 2.4f ? Hex("#e8333f") : White;
        foreach (var (dx, dy) in new[] { (0.1f, 0.72f), (0.5f, 0.55f), (-0.3f, 0.62f), (0.75f, 0.38f) })
            c.Fill(Shape.Circle(cx + r * dx, cy + r * dy, r * 0.07f) & cap, dotColor, 0.9f);
        c.Fill(cap - cap.Move(r * 0.06f, -r * 0.06f), White, 0.35f);
        c.Fill(cap & Shape.Below(cy + r * 0.42f), look.Bandana.Darker(0.25f), 0.6f);
        Shaded(c, Shape.Circle(kx, ky, r * 0.16f), look.Bandana, r * 0.06f);
    }

    // ---------------------------------------------------------------- ground and blocks

    // A ground tile for each world (0 meadow, 1 desert, 2 cave, 3 castle). The fill is 1 x 1;
    // a top tile is 1 x 1.25 so grass and moss can poke above it (the tile itself is the bottom 1 x 1).
    public static ArtCanvas Ground(int theme, bool top)
    {
        var c = New(1f, top ? 1.25f : 1f);
        switch (theme)
        {
            case 1: Desert(c, top); break;
            case 2: Cave(c, top); break;
            case 3: Castle(c, top); break;
            default: Meadow(c, top); break;
        }
        return c;
    }

    static readonly Shape Tile = Shape.Rect(0f, 0f, 1f, 1f);

    static void Meadow(ArtCanvas c, bool top)
    {
        ArtColor dirt = Hex("#a5683b"), dark = Hex("#6b3c20");
        c.Fill(Tile, ((Paint)dirt).Grain(0.35f, 4, 11));
        var pebbles = Pebbles(6, top ? 23 : 21, 0.035f, 0.065f);
        c.Fill(pebbles.Move(0.012f, -0.014f), dark.Darker(0.3f), 0.55f);
        c.Fill(pebbles, Hex("#c08a5c"));
        c.Fill(pebbles - pebbles.Move(0.01f, -0.012f), Hex("#e2b98d"), 0.8f);
        // Little dark specks.
        c.Fill(Pebbles(7, 41, 0.012f, 0.02f, 1f), dark, 0.7f);
        if (!top) return;

        var grass = Tile - Shape.Wave(0.7f, 0.035f, 3f);
        c.Fill(grass.Move(0f, -0.06f) & Tile, dark, 0.45f);
        c.Fill(grass.Grow(0.03f) & Tile, Hex("#2f6b2a"));
        c.Fill(grass, Paints.Vertical(0.66f, Hex("#3e9a38"), 1f, Hex("#86dc55")).Grain(0.12f, 4, 5));
        // Lighter rim at the top of the grass, and darker strokes for texture.
        c.Fill(grass & Shape.Above(0.95f), Hex("#b6f07a"), 0.55f);
        for (int i = 0; i < 6; i++)
        {
            float x = 0.1f + i * 0.16f + (Noise.Random(i, 3) - 0.5f) * 0.05f, y = 0.8f + Noise.Random(i, 4) * 0.08f;
            c.Fill(Shape.Tapered(x, y - 0.05f, 0.014f, x + 0.02f, y + 0.03f, 0.003f), Hex("#2f7a2c"), 0.7f);
        }
        // Blades sticking out above the tile.
        for (int i = 0; i < 9; i++)
        {
            float x = 0.07f + i * 0.107f + (Noise.Random(i, 9) - 0.5f) * 0.03f;
            float h = 0.07f + Noise.Random(i, 10) * 0.12f, lean = (Noise.Random(i, 11) - 0.5f) * 0.08f;
            var blade = Shape.Tapered(x, 0.97f, 0.032f, x + lean, 1f + h, 0.005f);
            c.Fill(blade.Grow(0.018f) & Shape.Above(0.99f), Hex("#2f6b2a"));
            c.Fill(blade, Paints.Vertical(0.97f, Hex("#86dc55"), 1f + h, Hex("#c4f58a")));
        }
    }

    static void Desert(ArtCanvas c, bool top)
    {
        ArtColor stone = Hex("#dc9d57"), band = Hex("#b9753c");
        Paint strata = (x, y) =>
        {
            float t = MathF.Sin(2f * MathF.PI * (y * 3f + 0.1f * MathF.Sin(2f * MathF.PI * x)));
            return stone.Mix(band, Paints.Clamp01((t - 0.45f) * 2.5f) * 0.75f);
        };
        c.Fill(Tile, strata.Grain(0.25f, 4, 7));
        var holes = Pebbles(5, 17, 0.018f, 0.035f, 0.6f);
        c.Fill(holes, band.Darker(0.35f), 0.8f);
        c.Fill(holes - holes.Move(0f, -0.012f), Hex("#f2c58a"), 0.7f);
        if (!top) return;

        var sand = Tile - Shape.Wave(0.6f, 0.035f, 2f);
        c.Fill(sand.Move(0f, -0.05f) & Tile, band.Darker(0.3f), 0.4f);
        c.Fill(sand.Grow(0.025f) & Tile, Hex("#a8672f"));
        c.Fill(sand, Paints.Vertical(0.58f, Hex("#efbd62"), 1f, Hex("#ffe6a6")).Grain(0.1f, 6, 3));
        // Ripples in the sand.
        foreach (var (y, phase) in new[] { (0.71f, 0.15f), (0.8f, 0f), (0.89f, 0.35f) })
            c.Fill(Shape.Wave(y, 0.012f, 2f, phase).Ring(0.012f) & sand, Hex("#d9a24f"), 0.7f);
        c.Fill(sand & Shape.Above(0.96f), White, 0.35f);
    }

    static void Cave(ArtCanvas c, bool top)
    {
        ArtColor rock = Hex("#5f6a8e"), gap = Hex("#23263a");
        Paint stones = (x, y) =>
        {
            var (_, edge, id) = Noise.Cells(x, y, 7, 31);
            var color = rock.Mix(Hex("#7e89ab"), Noise.Random(id, 5) * 0.7f);
            // A light rim on the upper-left side of each stone and a dark one on the lower-right.
            if (Noise.Cells(x - 0.03f, y + 0.03f, 7, 31).id != id) color = color.Lighter(0.22f);
            else if (Noise.Cells(x + 0.03f, y - 0.03f, 7, 31).id != id) color = color.Darker(0.3f);
            return gap.Mix(color, Paints.Clamp01((edge - 0.02f) / 0.025f));
        };
        c.Fill(Tile, stones.Grain(0.18f, 5, 13));
        if (!top) return;

        var moss = Tile - Shape.Wave(0.8f, 0.04f, 3f, 0.2f);
        foreach (var x in new[] { 0.22f, 0.55f, 0.84f })
            moss |= Shape.Tapered(x, 0.8f, 0.04f, x + 0.01f, 0.66f + Noise.Random((int)(x * 10), 2) * 0.06f, 0.022f);
        for (int i = 0; i < 7; i++)
        {
            float x = 0.08f + i * 0.14f;
            moss |= Shape.Circle(x, 0.99f, 0.05f + Noise.Random(i, 8) * 0.025f);
        }
        moss &= Shape.Rect(0f, 0f, 1f, 1.2f);
        c.Fill(moss.Grow(0.025f) & Shape.Rect(0f, 0f, 1f, 1.25f), Hex("#1d4a2c"));
        c.Fill(moss, Paints.Vertical(0.68f, Hex("#2f7a46"), 1.05f, Hex("#74c46e")).Grain(0.15f, 6, 9));
        c.Fill(moss - moss.Move(0.015f, -0.02f), Hex("#a6e89a"), 0.5f);
    }

    static void Castle(ArtCanvas c, bool top)
    {
        ArtColor mortar = Hex("#3a2f49"), brick = Hex("#7f7196");
        c.Fill(Tile, mortar);
        int n = 0;
        foreach (var (y0, xs) in new[] { (0f, new[] { 0f, 0.5f, 1f }), (0.5f, new[] { -0.25f, 0.25f, 0.75f, 1.25f }) })
            for (int i = 0; i + 1 < xs.Length; i++)
            {
                var b = Shape.Rect(xs[i] + 0.02f, y0 + 0.025f, xs[i + 1] - 0.02f, y0 + 0.475f, 0.035f);
                var color = brick.Mix(Hex("#998cb0"), Noise.Random(n++, 4) * 0.8f);
                c.Fill(b & Tile, Paints.Vertical(y0, color.Darker(0.1f), y0 + 0.5f, color.Lighter(0.08f)).Grain(0.2f, 6, 21 + n));
                c.Fill(b - b.Move(0f, -0.03f) & Tile, color.Lighter(0.35f), 0.6f);
                c.Fill(b - b.Move(0f, 0.03f) & Tile, color.Darker(0.35f), 0.6f);
            }
        if (!top) return;

        var cap = Shape.Rect(-0.5f, 0.8f, 1.5f, 1f);
        c.Fill(Shape.Rect(-0.5f, 0.74f, 1.5f, 0.8f) & Tile, mortar.Darker(0.3f), 0.7f);
        c.Fill(cap & Tile, Paints.Vertical(0.8f, Hex("#8f80a8"), 1f, Hex("#b8abcf")).Grain(0.15f, 6, 33));
        c.Fill(Shape.Rect(-0.5f, 0.965f, 1.5f, 1f) & Tile, Hex("#e0d6f0"), 0.7f);
        c.Fill(Shape.Rect(-0.5f, 0.8f, 1.5f, 0.82f) & Tile, mortar, 0.8f);
    }

    // A breakable stone block (1 x 1).
    public static ArtCanvas Stone()
    {
        var c = New(1f, 1f);
        var block = Shape.Rect(0.02f, 0.02f, 0.98f, 0.98f, 0.06f);
        c.Fill(block.Grow(0.02f), Ink);
        c.Fill(block, Hex("#3f4157"));
        ArtColor stone = Hex("#a6a9bf");
        int n = 0;
        foreach (var (y0, y1, xs) in new[]
        {
            (0.5f, 0.98f, new[] { 0.02f, 0.46f, 0.98f }),
            (0.02f, 0.5f, new[] { 0.02f, 0.25f, 0.75f, 0.98f }),
        })
            for (int i = 0; i + 1 < xs.Length; i++)
            {
                var b = Shape.Rect(xs[i] + 0.025f, y0 + 0.025f, xs[i + 1] - 0.025f, y1 - 0.025f, 0.04f) & block;
                var color = stone.Mix(Hex("#8e91a8"), Noise.Random(n++, 6) * 0.8f);
                c.Fill(b, ((Paint)color).Grain(0.15f, 6, 40 + n));
                c.Fill(b - b.Move(0.025f, -0.035f), color.Lighter(0.45f), 0.8f);
                c.Fill(b - b.Move(-0.025f, 0.035f), color.Darker(0.35f), 0.8f);
            }
        return c;
    }

    // A bonus block (1 x 1): gold with an exclamation mark. Once used, it turns to plain bronze.
    public static ArtCanvas Bonus(bool used)
    {
        var c = New(1f, 1f);
        var block = Shape.Rect(0.025f, 0.025f, 0.975f, 0.975f, 0.09f);
        ArtColor face = used ? Hex("#a7764c") : Hex("#ffc22e");
        c.Fill(block.Grow(0.02f), used ? Hex("#3b2516") : Hex("#5a2d06"));
        c.Fill(block, Paints.Linear(0f, 1f, face.Lighter(0.3f), 1f, 0f, face.Darker(0.2f)));
        // Bevel.
        var inner = Shape.Rect(0.11f, 0.11f, 0.89f, 0.89f, 0.05f);
        c.Fill(block - inner, face.Darker(0.15f), 0.35f);
        c.Fill(block - block.Move(0.05f, -0.05f), face.Lighter(0.6f), 0.7f);
        c.Fill(block - block.Move(-0.05f, 0.05f), face.Darker(0.4f), 0.7f);
        c.Fill(inner.Ring(0.012f), face.Darker(0.35f), 0.5f);
        // Rivets in the corners.
        foreach (var (x, y) in new[] { (0.13f, 0.13f), (0.87f, 0.13f), (0.13f, 0.87f), (0.87f, 0.87f) })
            Shaded(c, Shape.Circle(x, y, 0.035f), face.Darker(0.15f), 0.012f, 0.012f, face.Darker(0.55f));

        if (!used)
        {
            var mark = Shape.Tapered(0.5f, 0.76f, 0.085f, 0.5f, 0.42f, 0.055f) | Shape.Circle(0.5f, 0.25f, 0.075f);
            c.Fill(mark.Move(0.035f, -0.035f), Hex("#b4600a"), 0.8f);
            c.Fill(mark.Grow(0.025f), Hex("#5a2d06"));
            c.Fill(mark, Paints.Vertical(0.2f, Hex("#ffe6b0"), 0.85f, White));
        }
        else
        {
            // A dent where the mark used to be.
            c.Fill(Shape.Ellipse(0.5f, 0.5f, 0.16f, 0.12f), face.Darker(0.25f), 0.5f);
            c.Fill(Shape.Ellipse(0.5f, 0.5f, 0.16f, 0.12f) - Shape.Ellipse(0.52f, 0.48f, 0.16f, 0.12f), face.Darker(0.5f), 0.5f);
        }
        // Shine.
        c.Fill(Shape.Capsule(0.18f, 0.6f, 0.3f, 0.85f, 0.03f) & block, White, used ? 0.2f : 0.55f);
        return c;
    }

    // A wooden one-way platform (1 x 1, board at the top). Tiles side by side form one long plank.
    public static ArtCanvas Plank()
    {
        var c = New(1f, 1f);
        ArtColor wood = Hex("#c98a4b");
        // Brackets under the board.
        foreach (var x in new[] { 0.18f, 0.82f })
            Shaded(c, Shape.Polygon(x - 0.05f, 0.76f, x + 0.05f, 0.76f, x, 0.6f).Grow(0.01f), Hex("#8a5530"), 0.02f, 0.025f);
        var board = Shape.Rect(-0.5f, 0.75f, 1.5f, 0.985f);
        var tile = Shape.Rect(0f, 0f, 1f, 1f);
        c.Fill(board.Grow(0.025f) & tile, Ink);
        Paint grain = (x, y) =>
        {
            float t = MathF.Sin(2f * MathF.PI * (y * 14f + 0.35f * MathF.Sin(2f * MathF.PI * x * 2f)));
            return wood.Mix(Hex("#9a6131"), Paints.Clamp01(t * 1.5f - 0.6f) * 0.6f);
        };
        c.Fill(board & tile, grain.Grain(0.12f, 5, 3));
        c.Fill(Shape.Rect(-0.5f, 0.94f, 1.5f, 0.985f) & tile, Hex("#f0bf86"), 0.75f);
        c.Fill(Shape.Rect(-0.5f, 0.75f, 1.5f, 0.785f) & tile, Hex("#7a4422"), 0.7f);
        // Board ends and nails.
        c.Fill(Shape.Rect(0f, 0.75f, 0.012f, 0.985f) | Shape.Rect(0.988f, 0.75f, 1f, 0.985f), Hex("#6d3c1e"), 0.8f);
        foreach (var x in new[] { 0.1f, 0.9f })
            Shaded(c, Shape.Circle(x, 0.865f, 0.025f), Hex("#9aa0b5"), 0.01f, 0.01f);
        return c;
    }

    // Lava: the bubbling surface tile and the glowing fill under it (both 1 x 1).
    public static ArtCanvas Lava(bool surface)
    {
        var c = New(1f, 1f);
        ArtColor hot = Hex("#ff8a1f"), deep = Hex("#d9381a"), crust = Hex("#7a1a10");
        Paint molten = (x, y) =>
        {
            float n = Noise.Fractal(x, y, 3, 77);
            var color = deep.Mix(hot, Paints.Clamp01(n * 1.6f - 0.4f));
            float t = Paints.Clamp01((Noise.Fractal(x + 0.3f, y, 4, 91) - 0.58f) * 8f);
            color = color.Mix(crust, t * 0.75f);
            if (surface) color = color.Mix(Hex("#ffd23a"), Paints.Clamp01((y - 0.45f) / 0.35f) * 0.85f);
            return color;
        };
        if (!surface)
        {
            c.Fill(Tile, molten);
            return c;
        }
        var body = Shape.Wave(0.78f, 0.03f, 2f) & Shape.Above(0f);
        c.Glow(body, Hex("#ff9a2a").WithAlpha(0.5f), 0.18f);
        c.Fill(body, molten);
        c.Fill(Shape.Wave(0.78f, 0.03f, 2f).Ring(0.035f) & Tile, Hex("#fff0a0"), 0.9f);
        // Bubbles popping at the surface.
        foreach (var (x, y, r) in new[] { (0.27f, 0.84f, 0.05f), (0.71f, 0.79f, 0.035f), (0.52f, 0.62f, 0.03f) })
        {
            var bubble = Shape.Circle(x, y, r);
            c.Fill(bubble.Grow(0.015f), Hex("#fff0a0"));
            c.Fill(bubble, Paints.Radial(x - r * 0.3f, y + r * 0.3f, r * 1.3f, Hex("#ffe17a"), hot));
            c.Fill(Shape.Circle(x - r * 0.35f, y + r * 0.35f, r * 0.3f), White, 0.8f);
        }
        return c;
    }

    // A puffy cloud (1 x 1; the game scales it up and tints it a little transparent).
    public static ArtCanvas Cloud()
    {
        var c = New(1f, 1f);
        var cloud = Shape.Circle(0.3f, 0.45f, 0.14f)
            .Blend(Shape.Circle(0.5f, 0.55f, 0.2f), 0.05f)
            .Blend(Shape.Circle(0.7f, 0.46f, 0.15f), 0.05f)
            .Blend(Shape.Ellipse(0.5f, 0.38f, 0.4f, 0.09f), 0.06f);
        c.Fill(cloud.Grow(0.025f), Hex("#a9bde0"));
        c.Fill(cloud, Paints.Vertical(0.3f, Hex("#d6e3fa"), 0.62f, White));
        c.Fill(cloud - cloud.Move(-0.03f, 0.05f), Hex("#bccdee"), 0.7f);
        c.Fill(Shape.Ellipse(0.44f, 0.63f, 0.07f, 0.035f).Rotate(20f, 0.44f, 0.63f), White, 0.9f);
        return c;
    }

    // A piece of a broken stone block (0.25 x 0.25).
    public static ArtCanvas BrickBit()
    {
        var c = New(0.25f, 0.25f);
        var bit = Shape.Polygon(0.04f, 0.05f, 0.2f, 0.03f, 0.22f, 0.15f, 0.14f, 0.22f, 0.03f, 0.17f);
        Shaded(c, bit, Hex("#a6a9bf"), 0.025f, 0.018f);
        return c;
    }

    // ---------------------------------------------------------------- items

    // A gold coin (1 x 1). The game squeezes it sideways to make it spin.
    public static ArtCanvas Coin()
    {
        var c = New(1f, 1f);
        float cx = 0.5f, cy = 0.47f, rx = 0.25f, ry = 0.33f;
        var coin = Shape.Ellipse(cx, cy, rx, ry);
        c.Fill(coin.Grow(0.03f), Hex("#7a4a0a"));
        c.Fill(coin, Paints.Radial(cx - 0.08f, cy + 0.1f, 0.4f, Hex("#fff6b5"), Hex("#ffd02a"), Hex("#e8940f")));
        c.Fill(coin - coin.Move(-0.03f, 0.03f), Hex("#c47508"), 0.7f);
        c.Fill(Shape.Ellipse(cx, cy, rx * 0.72f, ry * 0.78f).Ring(0.022f), Hex("#d68a0c"), 0.8f);
        var mark = Shape.Capsule(cx, cy - 0.11f, cx, cy + 0.11f, 0.045f);
        c.Fill(mark.Move(0.015f, -0.015f), Hex("#b86d06"), 0.8f);
        c.Fill(mark, Hex("#ffe36b"));
        Gloss(c, cx - 0.1f, cy + 0.14f, 0.028f, 0.085f, -15f, 0.85f);
        return c;
    }

    // The grow power-up: a shiny red berry with leaves (1 x 1).
    public static ArtCanvas Berry()
    {
        var c = New(1f, 1f);
        var berry = Shape.Circle(0.5f, 0.42f, 0.33f).Blend(Shape.Circle(0.5f, 0.3f, 0.28f), 0.08f);
        c.Fill(berry.Grow(Line), Ink);
        c.Fill(berry, Paints.Radial(0.38f, 0.55f, 0.5f, Hex("#ff8a8a"), Hex("#e8283c"), Hex("#8c1230")));
        // Tiny seeds.
        foreach (var (x, y) in new[] { (0.36f, 0.32f), (0.5f, 0.22f), (0.64f, 0.34f), (0.56f, 0.46f), (0.42f, 0.44f), (0.68f, 0.2f), (0.3f, 0.18f) })
            c.Fill(Shape.Ellipse(x, y, 0.014f, 0.022f), Hex("#ffd9a0"), 0.75f);
        Gloss(c, 0.36f, 0.57f, 0.08f, 0.045f, 35f, 0.8f);
        c.Fill(Shape.Circle(0.47f, 0.62f, 0.02f), White, 0.8f);
        // Stem and leaves.
        Shaded(c, Shape.Tapered(0.5f, 0.7f, 0.025f, 0.46f, 0.88f, 0.018f), Hex("#6b8f2a"), 0.01f, 0.02f);
        foreach (var (x, angle) in new[] { (0.62f, 20f), (0.38f, 160f) })
        {
            var leaf = Shape.Ellipse(x, 0.76f, 0.13f, 0.055f).Rotate(angle, x, 0.76f);
            Shaded(c, leaf, Hex("#5cc24a"), 0.02f, 0.025f);
            c.Fill(Shape.Capsule(0.5f, 0.74f, x + (x - 0.5f) * 0.6f, 0.78f, 0.006f) & leaf, Hex("#2f7a2c"), 0.7f);
        }
        return c;
    }

    // The fire power-up: a hot chili pepper (1 x 1).
    public static ArtCanvas Pepper()
    {
        var c = New(1f, 1f);
        var pepper = Shape.Path(0.64f, 0.68f, 0.15f, 0.54f, 0.48f, 0.14f, 0.38f, 0.28f, 0.1f, 0.22f, 0.14f, 0.055f, 0.08f, 0.1f, 0.02f);
        c.Fill(pepper.Grow(Line), Ink);
        c.Fill(pepper, Paints.Linear(0.75f, 0.7f, Hex("#ffb52e"), 0.1f, 0.1f, Hex("#e0261c")));
        c.Fill(pepper - pepper.Move(-0.04f, 0.035f), Hex("#a3150f"), 0.45f);
        c.Fill(Shape.Path(0.58f, 0.66f, 0.035f, 0.47f, 0.47f, 0.03f, 0.35f, 0.32f, 0.015f), White, 0.55f);
        // Green cap and stem.
        var cap = Shape.Ellipse(0.66f, 0.78f, 0.15f, 0.065f).Rotate(-25f, 0.66f, 0.78f)
            | Shape.Star(0.66f, 0.76f, 0.13f, 0.06f, 5, 10f).Grow(0.01f);
        Shaded(c, cap, Hex("#4fb83c"), 0.03f);
        Shaded(c, Shape.Path(0.68f, 0.82f, 0.03f, 0.7f, 0.93f, 0.025f, 0.8f, 0.96f, 0.02f), Hex("#3f9a32"), 0.015f, 0.025f);
        return c;
    }

    // The invincibility power-up: a smiling gold star (1 x 1).
    public static ArtCanvas Star()
    {
        var c = New(1f, 1f);
        var star = Shape.Star(0.5f, 0.47f, 0.42f, 0.2f, 5).Grow(0.035f);
        c.Glow(star, Hex("#fff3a0").WithAlpha(0.5f), 0.06f);
        c.Fill(star.Grow(Line), Hex("#9c4a06"));
        c.Fill(star, Paints.Radial(0.45f, 0.55f, 0.48f, Hex("#fffbd0"), Hex("#ffd52a"), Hex("#f59a0b")));
        c.Fill(Shape.Star(0.5f, 0.47f, 0.28f, 0.13f, 5).Grow(0.02f), Hex("#fff3a0"), 0.35f);
        c.Fill(star - star.Move(-0.03f, 0.03f), Hex("#d0700a"), 0.6f);
        // Face.
        foreach (var x in new[] { 0.43f, 0.57f })
        {
            c.Fill(Shape.Ellipse(x, 0.5f, 0.03f, 0.055f), Ink);
            c.Fill(Shape.Circle(x - 0.008f, 0.52f, 0.012f), White);
        }
        c.Fill(Shape.Circle(0.5f, 0.42f, 0.055f).Ring(0.022f) & Shape.Below(0.41f), Ink);
        Blush(c, 0.37f, 0.42f, 0.04f);
        Blush(c, 0.63f, 0.42f, 0.04f);
        Gloss(c, 0.4f, 0.7f, 0.025f, 0.07f, -30f, 0.85f);
        return c;
    }

    // The goal: a big faceted gem (1 x 1; the game shows it 1.5 times bigger).
    public static ArtCanvas Gem()
    {
        var c = New(1f, 1f);
        float[] outline = { 0.3f, 0.86f, 0.7f, 0.86f, 0.94f, 0.64f, 0.5f, 0.08f, 0.06f, 0.64f };
        var gem = Shape.Polygon(outline);
        c.Glow(gem, Hex("#7af0ff").WithAlpha(0.45f), 0.1f);
        c.Fill(gem.Grow(Line), Hex("#0f3a5c"));
        ArtColor light = Hex("#b8f6ff"), mid = Hex("#45d2f2"), dark = Hex("#1a86b8");
        var facets = new (float[] xy, ArtColor color)[]
        {
            (new[] { 0.06f, 0.64f, 0.3f, 0.86f, 0.38f, 0.64f }, light.Mix(mid, 0.4f)),
            (new[] { 0.3f, 0.86f, 0.7f, 0.86f, 0.62f, 0.64f, 0.38f, 0.64f }, light),
            (new[] { 0.7f, 0.86f, 0.94f, 0.64f, 0.62f, 0.64f }, mid),
            (new[] { 0.06f, 0.64f, 0.38f, 0.64f, 0.5f, 0.08f }, mid),
            (new[] { 0.38f, 0.64f, 0.62f, 0.64f, 0.5f, 0.08f }, light.Mix(mid, 0.55f)),
            (new[] { 0.62f, 0.64f, 0.94f, 0.64f, 0.5f, 0.08f }, dark),
        };
        foreach (var (xy, color) in facets)
        {
            var f = Shape.Polygon(xy);
            c.Fill(f, Paints.Linear(f.MinX, f.MaxY, color.Lighter(0.15f), f.MaxX, f.MinY, color.Darker(0.05f)));
            c.Fill(f.Ring(0.012f) & gem, White, 0.45f);
        }
        // Sparkle.
        var sparkle = Shape.Star(0.3f, 0.75f, 0.1f, 0.022f, 4);
        c.Glow(sparkle, White.WithAlpha(0.6f), 0.04f);
        c.Fill(sparkle, White);
        return c;
    }

    // A fireball (0.5 x 0.5), thrown by the hero and the boss.
    public static ArtCanvas Fireball()
    {
        var c = New(0.5f, 0.5f);
        var flames = Shape.Star(0.25f, 0.25f, 0.2f, 0.13f, 8, 11f).Grow(0.015f);
        var ball = Shape.Circle(0.25f, 0.25f, 0.14f);
        c.Glow(flames, Hex("#ff7a1a").WithAlpha(0.55f), 0.05f);
        c.Fill(flames.Grow(0.018f), Hex("#b3200f"));
        c.Fill(flames, Hex("#ff5a1f"));
        c.Fill(ball, Paints.Radial(0.23f, 0.27f, 0.15f, White, Hex("#ffe066"), Hex("#ff8a1f")));
        c.Fill(Shape.Circle(0.21f, 0.3f, 0.035f), White, 0.9f);
        return c;
    }

    // A seed spat by the cactus (0.375 x 0.375).
    public static ArtCanvas Seed()
    {
        var c = New(0.375f, 0.375f);
        var seed = Shape.Ellipse(0.1875f, 0.1875f, 0.12f, 0.145f);
        c.Fill(seed.Grow(0.022f), Hex("#1f4a16"));
        c.Fill(seed, Paints.Radial(0.15f, 0.23f, 0.18f, Hex("#c8f07a"), Hex("#5aa832"), Hex("#2f6e1e")));
        Gloss(c, 0.15f, 0.24f, 0.025f, 0.045f, -20f, 0.85f);
        return c;
    }

    // The wave of fire the boss sends along the floor (1 x 1, flames in the bottom half).
    // It travels left; the game flips it when it goes right.
    public static ArtCanvas Shockwave()
    {
        var c = New(1f, 1f);
        var fire = Shape.Ellipse(0.5f, 0.08f, 0.46f, 0.08f);
        foreach (var (x, h, r) in new[] { (0.2f, 0.56f, 0.13f), (0.4f, 0.46f, 0.12f), (0.6f, 0.36f, 0.11f), (0.8f, 0.26f, 0.09f) })
            fire = fire.Blend(Shape.Tapered(x, 0.1f, r, x + 0.08f, h, 0.01f), 0.04f);
        c.Glow(fire, Hex("#ff7a1a").WithAlpha(0.5f), 0.1f);
        c.Fill(fire.Grow(0.022f), Hex("#9e1a0e"));
        c.Fill(fire, Paints.Vertical(0.02f, Hex("#ffd23a"), 0.55f, Hex("#e8331e")));
        var core = fire.Grow(-0.06f);
        c.Fill(core, Paints.Vertical(0.02f, White, 0.4f, Hex("#ffd23a")), 0.85f);
        return c;
    }

    // ---------------------------------------------------------------- enemies
    // All of them face left except the hedgehog (the game flips them as they turn).

    // A purple slime (1 x 1, sitting on the bottom of the tile).
    public static ArtCanvas Slime(bool flat)
    {
        var c = New(1f, 1f);
        ArtColor body = Hex("#b35ef0");
        if (flat)
        {
            var puddle = Shape.Ellipse(0.5f, 0.07f, 0.46f, 0.085f) | Shape.Ellipse(0.5f, 0.1f, 0.3f, 0.08f);
            c.Fill(puddle.Grow(Line), Ink);
            c.Fill(puddle, Paints.Vertical(0f, body.Darker(0.25f), 0.18f, body.Lighter(0.2f)));
            Gloss(c, 0.34f, 0.15f, 0.06f, 0.018f, 0f, 0.7f);
            // Dazed eyes.
            foreach (var x in new[] { 0.4f, 0.6f })
                c.Fill(Shape.Capsule(x - 0.03f, 0.08f, x + 0.03f, 0.13f, 0.012f) | Shape.Capsule(x - 0.03f, 0.13f, x + 0.03f, 0.08f, 0.012f), Ink);
            return c;
        }
        var slime = Shape.Ellipse(0.5f, 0.24f, 0.44f, 0.22f).Blend(Shape.Circle(0.5f, 0.36f, 0.27f), 0.1f) & Shape.Above(0.025f);
        c.Fill(Shape.Ellipse(0.5f, 0.03f, 0.42f, 0.04f), Ink, 0.25f);
        c.Fill(slime.Grow(Line), Ink);
        c.Fill(slime, Paints.Radial(0.4f, 0.5f, 0.55f, body.Lighter(0.35f), body, body.Darker(0.35f)));
        c.Fill(slime - slime.Move(0f, 0.05f), body.Darker(0.4f), 0.5f);
        Gloss(c, 0.33f, 0.52f, 0.075f, 0.04f, 30f, 0.8f);
        c.Fill(Shape.Circle(0.42f, 0.58f, 0.018f), White, 0.8f);
        Eye(c, 0.37f, 0.37f, 0.065f, 0.085f, -0.8f);
        Eye(c, 0.58f, 0.37f, 0.065f, 0.085f, -0.8f);
        c.Fill(Shape.Circle(0.47f, 0.25f, 0.045f).Ring(0.018f) & Shape.Below(0.24f), Ink);
        return c;
    }

    // A hedgehog covered in spikes that can't be stomped (1 x 1). Faces right.
    public static ArtCanvas Spiky()
    {
        var c = New(1f, 1f);
        float cx = 0.42f, cy = 0.3f;
        Shape spikes = null;
        for (int i = 0; i < 9; i++)
        {
            float a = (35f + i * 17f) * MathF.PI / 180f;
            float reach = 0.42f + (i % 2) * 0.04f;
            var spike = Shape.Tapered(cx + MathF.Cos(a) * 0.2f, cy + MathF.Sin(a) * 0.2f, 0.07f,
                cx + MathF.Cos(a) * reach, cy + MathF.Sin(a) * reach, 0.006f);
            spikes = spikes == null ? spike : spikes | spike;
        }
        Shaded(c, spikes, Hex("#7d7890"), 0.025f);
        // Feet.
        foreach (var x in new[] { 0.3f, 0.56f })
            Shaded(c, Shape.Ellipse(x, 0.05f, 0.075f, 0.045f), Hex("#5a3a2a"), 0.02f);
        var body = Shape.Ellipse(cx, cy, 0.31f, 0.24f) & Shape.Above(0.05f);
        Shaded(c, body, Hex("#8f8299"), 0.05f);
        // Short spikes drawn over the body for texture.
        for (int i = 0; i < 6; i++)
        {
            float a = (60f + i * 20f) * MathF.PI / 180f;
            c.Fill(Shape.Tapered(cx + MathF.Cos(a) * 0.08f, cy + MathF.Sin(a) * 0.06f, 0.025f,
                cx + MathF.Cos(a) * 0.22f, cy + MathF.Sin(a) * 0.18f, 0.004f), Hex("#5e5670"), 0.8f);
        }
        // Face and snout.
        var face = Shape.Ellipse(0.7f, 0.25f, 0.19f, 0.15f).Blend(Shape.Ellipse(0.83f, 0.24f, 0.1f, 0.07f), 0.04f);
        Shaded(c, face, Hex("#f5cc9c"), 0.035f);
        Shaded(c, Shape.Circle(0.92f, 0.26f, 0.04f), Ink, 0.012f, 0.012f);
        c.Fill(Shape.Circle(0.91f, 0.275f, 0.012f), White, 0.8f);
        Eye(c, 0.72f, 0.31f, 0.04f, 0.06f, 0.8f);
        c.Fill(Shape.Tapered(0.66f, 0.39f, 0.012f, 0.77f, 0.36f, 0.012f), Ink); // frown
        Blush(c, 0.66f, 0.22f, 0.035f);
        return c;
    }

    // A bat (1 x 1, flying in the upper half of the tile).
    public static ArtCanvas Bat()
    {
        var c = New(1f, 1f);
        ArtColor wing = Hex("#5a2a86"), fur = Hex("#7a3fb0");
        var left = Shape.Polygon(0.42f, 0.66f, 0.24f, 0.78f, 0.03f, 0.76f, 0.07f, 0.5f, 0.42f, 0.5f)
            - Shape.Circle(0.12f, 0.45f, 0.075f) - Shape.Circle(0.25f, 0.45f, 0.07f) - Shape.Circle(0.37f, 0.44f, 0.06f);
        var wings = left | left.MirrorX(0.5f);
        c.Fill(wings.Grow(Line), Ink);
        c.Fill(wings, Paints.Vertical(0.48f, wing.Darker(0.2f), 0.78f, wing.Lighter(0.15f)));
        // Wing bones.
        foreach (var side in new[] { 1f, -1f })
            foreach (var (x, y) in new[] { (0.03f, 0.76f), (0.17f, 0.52f), (0.31f, 0.51f) })
                c.Fill(Shape.Tapered(0.5f - side * 0.08f, 0.66f, 0.012f, 0.5f + side * (x - 0.5f), y, 0.005f), Hex("#9a68cc"), 0.8f);
        // Ears.
        foreach (var side in new[] { -1f, 1f })
            Shaded(c, Shape.Polygon(0.5f + side * 0.04f, 0.68f, 0.5f + side * 0.12f, 0.84f, 0.5f + side * 0.13f, 0.66f), fur, 0.02f);
        var body = Shape.Circle(0.5f, 0.6f, 0.15f);
        Shaded(c, body, fur, 0.04f);
        c.Fill(Shape.Ellipse(0.5f, 0.53f, 0.08f, 0.06f), fur.Lighter(0.3f), 0.6f);
        Eye(c, 0.45f, 0.63f, 0.04f, 0.05f, -0.6f);
        Eye(c, 0.56f, 0.63f, 0.04f, 0.05f, -0.6f);
        // Fangs.
        foreach (var x in new[] { 0.47f, 0.53f })
            c.Fill(Shape.Polygon(x - 0.018f, 0.55f, x + 0.018f, 0.55f, x, 0.5f), White);
        return c;
    }

    // A frog that hops toward the player (1 x 1). Faces left.
    public static ArtCanvas Frog(bool jumping)
    {
        var c = New(1f, 1f);
        ArtColor skin = Hex("#56c24a");
        float lift = jumping ? 0.14f : 0f;
        if (jumping)
        {
            // Legs dangling.
            foreach (var (hx, fx) in new[] { (0.72f, 0.86f), (0.3f, 0.2f) })
            {
                Shaded(c, Shape.Capsule(hx, 0.24f + lift * 0.5f, fx, 0.06f, 0.045f), skin.Darker(0.15f), 0.02f);
                Shaded(c, Shape.Ellipse(fx, 0.04f, 0.07f, 0.03f), skin.Darker(0.1f), 0.015f);
            }
        }
        else
        {
            // Folded back leg and front feet.
            Shaded(c, Shape.Ellipse(0.75f, 0.14f, 0.15f, 0.11f), skin.Darker(0.1f), 0.03f);
            foreach (var x in new[] { 0.24f, 0.42f, 0.84f })
                Shaded(c, Shape.Ellipse(x, 0.035f, 0.07f, 0.03f), skin.Darker(0.15f), 0.015f);
        }
        var body = Shape.Ellipse(0.5f, 0.24f + lift, 0.4f, 0.2f);
        Shaded(c, body, skin, 0.05f);
        c.Fill(Shape.Ellipse(0.38f, 0.17f + lift, 0.24f, 0.11f) & body, Hex("#f6e27a"));
        // Spots.
        foreach (var (x, y, r) in new[] { (0.66f, 0.34f, 0.04f), (0.78f, 0.26f, 0.03f), (0.58f, 0.4f, 0.025f) })
            c.Fill(Shape.Circle(x, y + lift, r) & body, Hex("#2f8a34"), 0.7f);
        // Eyes on top of the head.
        foreach (var x in new[] { 0.3f, 0.55f })
        {
            Shaded(c, Shape.Circle(x, 0.44f + lift, 0.1f), skin, 0.03f);
            Eye(c, x - 0.01f, 0.45f + lift, 0.065f, 0.07f, -0.8f, 0.2f);
        }
        // Wide mouth.
        c.Fill(Shape.Circle(0.38f, 0.33f + lift, 0.2f).Ring(0.016f) & Shape.Below(0.28f + lift) & Shape.LeftOf(0.55f), Ink);
        Blush(c, 0.22f, 0.27f + lift, 0.04f);
        return c;
    }

    // A potted cactus that spits seeds (1 x 1).
    public static ArtCanvas Cactus()
    {
        var c = New(1f, 1f);
        ArtColor green = Hex("#4fb84a");
        // Arms.
        var arms = Shape.Path(0.34f, 0.46f, 0.06f, 0.18f, 0.48f, 0.06f, 0.17f, 0.68f, 0.055f)
            | Shape.Path(0.66f, 0.52f, 0.055f, 0.8f, 0.54f, 0.055f, 0.81f, 0.7f, 0.05f);
        Shaded(c, arms, green.Darker(0.08f), 0.03f);
        var body = Shape.Capsule(0.5f, 0.3f, 0.5f, 0.68f, 0.18f);
        Shaded(c, body, green, 0.05f);
        // Ribs and spines.
        foreach (var x in new[] { 0.41f, 0.59f })
            c.Fill(Shape.Capsule(x, 0.35f, x, 0.76f, 0.01f) & body, Hex("#2f7d33"), 0.6f);
        foreach (var (x, y) in new[] { (0.36f, 0.62f), (0.64f, 0.66f), (0.5f, 0.82f), (0.18f, 0.62f), (0.8f, 0.64f), (0.64f, 0.4f), (0.35f, 0.38f) })
            c.Fill(Shape.Tapered(x, y, 0.008f, x + (x < 0.5f ? -0.035f : 0.035f), y + 0.02f, 0.002f), White, 0.9f);
        // A flower on top.
        for (int i = 0; i < 5; i++)
        {
            float a = i * 72f * MathF.PI / 180f;
            Shaded(c, Shape.Circle(0.5f + MathF.Cos(a) * 0.045f, 0.87f + MathF.Sin(a) * 0.045f, 0.035f), Hex("#ff7ab6"), 0.01f, 0.015f);
        }
        c.Fill(Shape.Circle(0.5f, 0.87f, 0.03f), Hex("#ffd23f"));
        // Angry face, looking left.
        Eye(c, 0.42f, 0.6f, 0.05f, 0.065f, -0.8f);
        Eye(c, 0.58f, 0.6f, 0.05f, 0.065f, -0.8f);
        c.Fill(Shape.Tapered(0.35f, 0.7f, 0.013f, 0.46f, 0.67f, 0.013f) | Shape.Tapered(0.54f, 0.67f, 0.013f, 0.65f, 0.7f, 0.013f), Ink);
        var mouth = Shape.Ellipse(0.5f, 0.47f, 0.055f, 0.045f);
        c.Fill(mouth.Grow(0.015f), Ink);
        c.Fill(mouth, Hex("#7a1f2a"));
        // Pot.
        var pot = Shape.Polygon(0.28f, 0.27f, 0.72f, 0.27f, 0.66f, 0.02f, 0.34f, 0.02f);
        Shaded(c, pot, Hex("#d8733f"), 0.04f);
        Shaded(c, Shape.Rect(0.22f, 0.22f, 0.78f, 0.32f, 0.03f), Hex("#e8854c"), 0.03f);
        c.Fill(Shape.Rect(0.36f, 0.1f, 0.64f, 0.13f) & pot, Hex("#ffd2a6"), 0.5f);
        return c;
    }

    // A ghost that floats through walls (1 x 1). Faces left. The game makes it see-through.
    public static ArtCanvas Ghost()
    {
        var c = New(1f, 1f);
        var sheet = Shape.Circle(0.5f, 0.55f, 0.3f) | Shape.Rect(0.2f, 0.22f, 0.8f, 0.55f);
        sheet = sheet - Shape.Circle(0.37f, 0.16f, 0.07f) - Shape.Circle(0.63f, 0.16f, 0.07f);
        sheet = (sheet & Shape.Above(0.17f)) | Shape.Circle(0.25f, 0.2f, 0.055f) | Shape.Circle(0.5f, 0.2f, 0.06f) | Shape.Circle(0.75f, 0.2f, 0.055f);
        // A little arm reaching forward.
        sheet = sheet.Blend(Shape.Tapered(0.24f, 0.45f, 0.07f, 0.1f, 0.4f, 0.04f), 0.04f);
        c.Glow(sheet, Hex("#d8e6ff").WithAlpha(0.5f), 0.06f);
        c.Fill(sheet.Grow(Line), Hex("#3b3566"));
        c.Fill(sheet, Paints.Vertical(0.12f, Hex("#c3cdf5"), 0.8f, White));
        c.Fill(sheet - sheet.Move(-0.04f, 0.04f), Hex("#a7b3e8"), 0.6f);
        Gloss(c, 0.62f, 0.72f, 0.06f, 0.03f, -30f, 0.9f);
        // Face looking left.
        foreach (var x in new[] { 0.35f, 0.52f })
        {
            c.Fill(Shape.Ellipse(x, 0.58f, 0.045f, 0.065f), Ink);
            c.Fill(Shape.Circle(x - 0.015f, 0.6f, 0.016f), White);
        }
        var mouth = Shape.Ellipse(0.42f, 0.43f, 0.05f, 0.06f);
        c.Fill(mouth, Ink);
        c.Fill(Shape.Ellipse(0.42f, 0.4f, 0.03f, 0.025f) & mouth, Hex("#ff6f91"));
        Blush(c, 0.27f, 0.48f, 0.04f);
        Blush(c, 0.6f, 0.48f, 0.04f);
        return c;
    }

    // A living spark that leaps out of the lava (1 x 1, flame pointing up).
    public static ArtCanvas Ember()
    {
        var c = New(1f, 1f);
        var flame = Shape.Circle(0.5f, 0.36f, 0.24f)
            .Blend(Shape.Tapered(0.5f, 0.45f, 0.19f, 0.52f, 0.9f, 0.015f), 0.08f)
            .Blend(Shape.Tapered(0.3f, 0.42f, 0.07f, 0.22f, 0.68f, 0.01f), 0.04f)
            .Blend(Shape.Tapered(0.7f, 0.42f, 0.07f, 0.79f, 0.64f, 0.01f), 0.04f);
        c.Glow(flame, Hex("#ff7a1a").WithAlpha(0.55f), 0.12f);
        c.Fill(flame.Grow(0.03f), Hex("#9e1a0e"));
        c.Fill(flame, Paints.Vertical(0.12f, Hex("#ffb02e"), 0.85f, Hex("#ff3d1a")));
        var core = Shape.Circle(0.5f, 0.35f, 0.16f).Blend(Shape.Tapered(0.5f, 0.4f, 0.12f, 0.51f, 0.7f, 0.01f), 0.05f);
        c.Fill(core, Paints.Vertical(0.18f, White, 0.65f, Hex("#ffe066")), 0.9f);
        // Angry little face.
        foreach (var x in new[] { 0.43f, 0.57f })
        {
            c.Fill(Shape.Ellipse(x, 0.36f, 0.035f, 0.055f), Ink);
            c.Fill(Shape.Circle(x - 0.01f, 0.38f, 0.013f), White);
        }
        c.Fill(Shape.Tapered(0.37f, 0.45f, 0.012f, 0.46f, 0.42f, 0.012f) | Shape.Tapered(0.54f, 0.42f, 0.012f, 0.63f, 0.45f, 0.012f), Ink);
        c.Fill(Shape.Ellipse(0.5f, 0.26f, 0.035f, 0.025f), Ink);
        return c;
    }

    // The final boss: a crowned stone golem with a molten core (2 x 2, pivot at its feet).
    // It always faces the player, so it's symmetric.
    public static ArtCanvas Boss()
    {
        var c = New(2f, 2f);
        ArtColor stone = Hex("#8f92aa"), gold = Hex("#ffc93a");

        // Legs and feet.
        foreach (var side in new[] { -1f, 1f })
        {
            Shaded(c, Shape.Box(1f + side * 0.3f, 0.24f, 0.16f, 0.2f, 0.06f), stone.Darker(0.15f), 0.05f);
            Shaded(c, Shape.Box(1f + side * 0.34f, 0.075f, 0.22f, 0.075f, 0.05f), stone.Darker(0.25f), 0.04f);
        }
        // Arms behind the shoulders, with big fists.
        foreach (var side in new[] { -1f, 1f })
        {
            float x = 1f + side * 0.7f;
            Shaded(c, Shape.Box(x, 0.86f, 0.15f, 0.3f, 0.12f), stone.Darker(0.1f), 0.05f);
            Shaded(c, Shape.Circle(x, 0.5f, 0.17f), stone, 0.05f);
            c.Fill(Shape.Capsule(x - 0.07f, 0.46f, x + 0.07f, 0.46f, 0.01f), Ink, 0.5f);
        }
        // Body, textured and lit from the top left.
        var body = Shape.Box(1f, 0.88f, 0.58f, 0.48f, 0.18f);
        c.Fill(body.Grow(Line), Ink);
        c.Fill(body, Paints.Linear(0.4f, 1.36f, stone.Lighter(0.2f), 1.6f, 0.4f, stone.Darker(0.15f)).Grain(0.2f, 5, 61));
        c.Fill(body - body.Move(-0.07f, 0.07f), stone.Darker(0.4f), 0.55f);
        c.Fill(body - body.Move(0.05f, -0.05f), stone.Lighter(0.45f), 0.5f);
        // Shoulder boulders.
        foreach (var side in new[] { -1f, 1f })
            Shaded(c, Shape.Circle(1f + side * 0.56f, 1.2f, 0.2f), stone.Lighter(0.05f), 0.05f);
        // Glowing cracks.
        var cracks = Shape.Path(1.17f, 1.02f, 0.018f, 1.3f, 1.1f, 0.012f, 1.42f, 1.05f, 0.006f)
            | Shape.Path(0.83f, 0.8f, 0.018f, 0.7f, 0.7f, 0.012f, 0.6f, 0.73f, 0.006f)
            | Shape.Path(1.05f, 0.72f, 0.016f, 1.12f, 0.56f, 0.006f)
            | Shape.Path(0.88f, 1.08f, 0.014f, 0.76f, 1.2f, 0.006f);
        c.Glow(cracks, Hex("#ff7a1a").WithAlpha(0.5f), 0.05f);
        c.Fill(cracks.Grow(0.01f), Hex("#5a1a10"));
        c.Fill(cracks, Hex("#ffb02e"));
        // Molten core.
        var core = Shape.Circle(1f, 0.92f, 0.19f);
        c.Glow(core, Hex("#ff8a1f").WithAlpha(0.7f), 0.14f);
        c.Fill(core.Grow(0.045f), Ink);
        c.Fill(core, Paints.Radial(0.97f, 0.95f, 0.19f, White, Hex("#ffe066"), Hex("#ff8a1f"), Hex("#d8341a")));
        c.Fill(Shape.Circle(0.93f, 0.99f, 0.04f), White, 0.9f);

        // Head.
        var head = Shape.Box(1f, 1.47f, 0.34f, 0.24f, 0.12f);
        c.Fill(head.Grow(Line), Ink);
        c.Fill(head, Paints.Linear(0.66f, 1.71f, stone.Lighter(0.25f), 1.34f, 1.23f, stone.Darker(0.1f)).Grain(0.2f, 6, 62));
        c.Fill(head - head.Move(-0.05f, 0.05f), stone.Darker(0.4f), 0.55f);
        c.Fill(head - head.Move(0.04f, -0.04f), stone.Lighter(0.45f), 0.5f);
        // Glowing angry eyes under a heavy brow.
        foreach (var side in new[] { -1f, 1f })
        {
            float x = 1f + side * 0.15f;
            var eye = Shape.Ellipse(x, 1.49f, 0.085f, 0.045f).Rotate(side * -14f, x, 1.49f);
            c.Fill(eye.Grow(0.02f), Ink);
            c.Glow(eye, Hex("#ffb02e").WithAlpha(0.8f), 0.07f);
            c.Fill(eye, Paints.Radial(x, 1.49f, 0.09f, White, Hex("#ffe066"), Hex("#ff8a1f")));
            c.Fill(Shape.Tapered(1f + side * 0.27f, 1.6f, 0.035f, 1f + side * 0.04f, 1.54f, 0.035f), stone.Darker(0.45f));
        }
        // Mouth full of embers.
        var mouth = Shape.Box(1f, 1.32f, 0.17f, 0.05f, 0.035f);
        c.Fill(mouth.Grow(0.018f), Ink);
        c.Fill(mouth, Paints.Vertical(1.27f, Hex("#ffb02e"), 1.37f, Hex("#c0281a")));
        for (int i = 0; i < 4; i++)
        {
            float x = 0.88f + i * 0.08f;
            c.Fill(Shape.Polygon(x - 0.03f, 1.38f, x + 0.03f, 1.38f, x, 1.32f) & mouth.Grow(0.005f), stone.Lighter(0.3f));
        }

        // Crown.
        var crown = Shape.Polygon(0.68f, 1.64f, 1.32f, 1.64f, 1.32f, 1.93f, 1.19f, 1.8f, 1f, 1.96f, 0.81f, 1.8f, 0.68f, 1.93f);
        c.Fill(crown.Grow(Line), Hex("#5a2d06"));
        c.Fill(crown, Paints.Linear(0.68f, 1.96f, gold.Lighter(0.4f), 1.32f, 1.64f, gold.Darker(0.25f)));
        c.Fill(crown - crown.Move(-0.03f, 0.03f), gold.Darker(0.35f), 0.6f);
        c.Fill(Shape.Rect(0.68f, 1.64f, 1.32f, 1.7f) & crown, gold.Darker(0.2f), 0.7f);
        foreach (var (x, y) in new[] { (0.68f, 1.93f), (1f, 1.96f), (1.32f, 1.93f) })
            Shaded(c, Shape.Circle(x, y, 0.035f), gold.Lighter(0.2f), 0.012f, 0.02f, Hex("#5a2d06"));
        Shaded(c, Shape.Circle(1f, 1.76f, 0.05f), Hex("#e8283c"), 0.018f, 0.02f);
        foreach (var x in new[] { 0.8f, 1.2f })
            Shaded(c, Shape.Circle(x, 1.73f, 0.032f), Hex("#3fa2ff"), 0.012f, 0.018f);
        return c;
    }
}
