using System;
using System.Collections.Generic;
using UnityEngine;

// The game's sprites. SpriteBook draws them in code (smooth cartoon style, so no image assets
// are needed) and this class turns each drawing into a Unity sprite the first time it's used.
// Sprites keep the same size in the world as the old 16-pixel art, so colliders don't change.
public static class PixelArt
{
    // Texture pixels per world unit: sharp up to about 1440p, and mipmaps keep it smooth when smaller.
    const float Resolution = 128f;

    static readonly Dictionary<string, Sprite> cache = new();
    static Material material;

    enum Pivot { Center, Feet, BottomTile }

    static Sprite Get(string key, Func<ArtCanvas> draw, Pivot pivot = Pivot.Center)
    {
        if (cache.TryGetValue(key, out var sprite) && sprite) return sprite;
        SpriteBook.Res = Resolution;
        var canvas = draw();
        var tex = new Texture2D(canvas.Width, canvas.Height, TextureFormat.RGBA32, true)
        {
            name = key,
            filterMode = FilterMode.Trilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        tex.SetPixelData(canvas.ToRgba32(), 0);
        tex.Apply(true, true);
        var pivotPoint = pivot switch
        {
            Pivot.Feet => new Vector2(0.5f, 0f),
            // The picture is taller than the tile (grass sticking up); its pivot is the tile's center.
            Pivot.BottomTile => new Vector2(0.5f, 0.5f / canvas.HeightUnits),
            _ => new Vector2(0.5f, 0.5f),
        };
        sprite = Sprite.Create(tex, new Rect(0, 0, canvas.Width, canvas.Height), pivotPoint, Resolution, 0, SpriteMeshType.FullRect);
        sprite.name = key;
        return cache[key] = sprite;
    }

    // Hero sprites have their pivot at the feet, so growing or shrinking keeps them on the ground.
    public static Sprite Hero => Get("Hero", () => SpriteBook.Hero(SpriteBook.Normal, false, false), Pivot.Feet);
    public static Sprite HeroWalk => Get("HeroWalk", () => SpriteBook.Hero(SpriteBook.Normal, false, true), Pivot.Feet);
    public static Sprite HeroBig => Get("HeroBig", () => SpriteBook.Hero(SpriteBook.Normal, true, false), Pivot.Feet);
    public static Sprite HeroBigWalk => Get("HeroBigWalk", () => SpriteBook.Hero(SpriteBook.Normal, true, true), Pivot.Feet);
    public static Sprite HeroFire => Get("HeroFire", () => SpriteBook.Hero(SpriteBook.Fire, true, false), Pivot.Feet);
    public static Sprite HeroFireWalk => Get("HeroFireWalk", () => SpriteBook.Hero(SpriteBook.Fire, true, true), Pivot.Feet);

    public static Sprite Slime => Get("Slime", () => SpriteBook.Slime(false));
    public static Sprite SlimeFlat => Get("SlimeFlat", () => SpriteBook.Slime(true));
    public static Sprite Spiky => Get("Spiky", SpriteBook.Spiky);
    public static Sprite Bat => Get("Bat", SpriteBook.Bat);
    public static Sprite Frog => Get("Frog", () => SpriteBook.Frog(false));
    public static Sprite FrogJump => Get("FrogJump", () => SpriteBook.Frog(true));
    public static Sprite Cactus => Get("Cactus", SpriteBook.Cactus);
    public static Sprite Ghost => Get("Ghost", SpriteBook.Ghost);
    public static Sprite Ember => Get("Ember", SpriteBook.Ember);
    public static Sprite Boss => Get("Boss", SpriteBook.Boss, Pivot.Feet);

    public static Sprite Coin => Get("Coin", SpriteBook.Coin);
    public static Sprite Berry => Get("Berry", SpriteBook.Berry);
    public static Sprite Pepper => Get("Pepper", SpriteBook.Pepper);
    public static Sprite Star => Get("Star", SpriteBook.Star);
    public static Sprite Gem => Get("Gem", SpriteBook.Gem);
    public static Sprite Fireball => Get("Fireball", SpriteBook.Fireball);
    public static Sprite Seed => Get("Seed", SpriteBook.Seed);
    public static Sprite Shockwave => Get("Shockwave", SpriteBook.Shockwave);
    public static Sprite BrickBit => Get("BrickBit", SpriteBook.BrickBit);

    public static Sprite Stone => Get("Stone", SpriteBook.Stone);
    public static Sprite Bonus => Get("Bonus", () => SpriteBook.Bonus(false));
    public static Sprite UsedBonus => Get("UsedBonus", () => SpriteBook.Bonus(true));
    public static Sprite Plank => Get("Plank", SpriteBook.Plank);
    public static Sprite Lava => Get("Lava", () => SpriteBook.Lava(true));
    public static Sprite LavaDeep => Get("LavaDeep", () => SpriteBook.Lava(false));
    public static Sprite Cloud => Get("Cloud", SpriteBook.Cloud);

    // Draws the sprites that can first appear in the middle of a level (power-ups, the big hero...)
    // up front, so the game doesn't stutter the first time they show up. Ground tiles are drawn
    // as each world is built.
    public static void Prewarm()
    {
        var all = new[]
        {
            Hero, HeroWalk, HeroBig, HeroBigWalk, HeroFire, HeroFireWalk, Slime, SlimeFlat, Spiky, Bat, Frog, FrogJump,
            Cactus, Ghost, Ember, Boss, Coin, Berry, Pepper, Star, Gem, Fireball, Seed, Shockwave, BrickBit,
            Stone, Bonus, UsedBonus, Plank, Lava, LavaDeep, Cloud,
        };
    }

    // A ground tile in the style of the given world: the top one (grass, sand...) or the fill below it.
    public static Sprite Ground(Theme theme, bool top) =>
        Get($"Ground{theme}{(top ? "Top" : "")}", () => SpriteBook.Ground((int)theme, top), top ? Pivot.BottomTile : Pivot.Center);

    public static SpriteRenderer AddRenderer(GameObject go, Sprite sprite, int order = 0)
    {
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        // Unlit so sprites look the same whether or not the scene has 2D lights.
        if (material == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (shader != null) material = new Material(shader);
        }
        if (material != null) sr.sharedMaterial = material;
        return sr;
    }
}
