using UnityEngine;

namespace HelldiversStratagemForSeeker
{
    // The panel's two shapes, drawn in code as white sprites to tint: the stratagem arrow (pointing up; turned for the
    // other directions) and the header tab's target mark. Each is drawn on a 24-unit grid, as on the design canvas.
    internal static class ShapeSprites
    {
        private const int TextureSize = 64;
        private const float Grid = 24f;
        // Samples per pixel along each axis, for smooth edges.
        private const int Supersample = 4;
        private const float PixelsPerUnit = 100f;

        // The arrow: a triangular head over a square-ended stem, in grid units from the top left.
        private static readonly Vector2 HeadTip = new Vector2(12f, 2.5f);
        private static readonly Vector2 HeadLeft = new Vector2(3f, 12f);
        private static readonly Vector2 HeadRight = new Vector2(21f, 12f);
        private static readonly Rect Stem = new Rect(8.5f, 12f, 7f, 9.5f);

        // The target mark: a ring with a dot in the middle.
        private static readonly Vector2 Centre = new Vector2(12f, 12f);
        private const float RingRadius = 8f;
        private const float RingHalfWidth = 1.2f;
        private const float DotRadius = 2.5f;

        private static Sprite arrow;
        private static Sprite target;

        public static Sprite Arrow
        {
            get
            {
                if (!arrow)
                {
                    arrow = Draw("HelldiversStratagemArrow", InArrow);
                }
                return arrow;
            }
        }

        public static Sprite Target
        {
            get
            {
                if (!target)
                {
                    target = Draw("HelldiversStratagemTarget", InTarget);
                }
                return target;
            }
        }

        private delegate bool Shape(Vector2 point);

        private static Sprite Draw(string name, Shape inside)
        {
            Texture2D texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true);
            texture.name = name;
            texture.filterMode = FilterMode.Trilinear;
            texture.wrapMode = TextureWrapMode.Clamp;
            float unitsPerSample = Grid / (TextureSize * Supersample);
            const int samples = Supersample * Supersample;
            for (int y = 0; y < TextureSize; y++)
            {
                for (int x = 0; x < TextureSize; x++)
                {
                    int covered = 0;
                    for (int sy = 0; sy < Supersample; sy++)
                    {
                        for (int sx = 0; sx < Supersample; sx++)
                        {
                            // Texture rows run bottom to top; the grid's run top to bottom.
                            Vector2 point = new Vector2((x * Supersample + sx + 0.5f) * unitsPerSample,
                                Grid - (y * Supersample + sy + 0.5f) * unitsPerSample);
                            if (inside(point))
                            {
                                covered++;
                            }
                        }
                    }
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, covered / (float)samples));
                }
            }
            texture.Apply(true, true);
            Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, TextureSize, TextureSize), new Vector2(0.5f, 0.5f),
                PixelsPerUnit);
            sprite.name = name;
            return sprite;
        }

        private static bool InArrow(Vector2 point)
        {
            return Stem.Contains(point) || InTriangle(point, HeadTip, HeadRight, HeadLeft);
        }

        private static bool InTarget(Vector2 point)
        {
            float distance = Vector2.Distance(point, Centre);
            return distance <= DotRadius || Mathf.Abs(distance - RingRadius) <= RingHalfWidth;
        }

        private static bool InTriangle(Vector2 point, Vector2 a, Vector2 b, Vector2 c)
        {
            float ab = Cross(b - a, point - a);
            float bc = Cross(c - b, point - b);
            float ca = Cross(a - c, point - c);
            return (ab >= 0f && bc >= 0f && ca >= 0f) || (ab <= 0f && bc <= 0f && ca <= 0f);
        }

        private static float Cross(Vector2 u, Vector2 v)
        {
            return u.x * v.y - u.y * v.x;
        }
    }
}
