using System.IO;
using UnityEngine;

namespace HelldiversStratagemForSeeker
{
    // Sprites from PNGs embedded in the DLL by the csproj, so they work however the mod was installed.
    internal static class EmbeddedSprites
    {
        private const string MeditateTileResource = "HelldiversStratagemForSeeker.textures.MeditateStratagem.png";

        // The cooling tile's grey: lightness kept and lifted toward white, as Helldivers 2 greys a tile out, with the
        // warm cast of its greys.
        private const float GreyFloor = 0.45f;
        private static readonly Color GreyTint = new Color(1f, 0.988f, 0.933f, 1f);

        private static bool meditateTileLoaded;
        private static Sprite meditateTile;
        private static Sprite meditateTileGrey;

        // The Meditate stratagem tile (frame and lotus), drawn by tools/make_stratagem_icons.py. Mipmapped, as the
        // panel draws its 256 px at around 45.
        public static Sprite MeditateTile
        {
            get
            {
                if (!meditateTileLoaded)
                {
                    meditateTileLoaded = true;
                    meditateTile = Load(MeditateTileResource, true);
                    meditateTileGrey = meditateTile ? Greyed(meditateTile) : null;
                    if (!meditateTile)
                    {
                        HelldiversStratagemForSeekerPlugin.Log.LogError(
                            $"Couldn't load {MeditateTileResource}, so the panel shows the game's Meditate icon");
                    }
                }
                return meditateTile;
            }
        }

        // The tile greyed out, drawn under it while Meditate recharges.
        public static Sprite MeditateTileGrey
        {
            get
            {
                _ = MeditateTile;
                return meditateTileGrey;
            }
        }

        private static Sprite Greyed(Sprite source)
        {
            Texture2D from = source.texture;
            Color32[] pixels = from.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                Color32 p = pixels[i];
                float lightness = (0.299f * p.r + 0.587f * p.g + 0.114f * p.b) / 255f;
                float v = GreyFloor + (1f - GreyFloor) * lightness;
                pixels[i] = new Color(v * GreyTint.r, v * GreyTint.g, v * GreyTint.b, p.a / 255f);
            }
            Texture2D texture = new Texture2D(from.width, from.height, TextureFormat.RGBA32, true)
            {
                name = from.name + " (grey)",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
            sprite.name = texture.name;
            return sprite;
        }

        public static Sprite Load(string resource, bool mipmaps)
        {
            using (Stream stream = typeof(EmbeddedSprites).Assembly.GetManifestResourceStream(resource))
            {
                if (stream == null) return null;
                using (MemoryStream bytes = new MemoryStream())
                {
                    stream.CopyTo(bytes);
                    Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps)
                    {
                        name = resource,
                        wrapMode = TextureWrapMode.Clamp,
                        filterMode = mipmaps ? FilterMode.Trilinear : FilterMode.Bilinear,
                    };
                    if (!texture.LoadImage(bytes.ToArray())) return null;
                    Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                    sprite.name = resource;
                    return sprite;
                }
            }
        }
    }
}
