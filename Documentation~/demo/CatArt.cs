using System.Collections.Generic;
using UniCore.Sprites;
using UnityEngine;

/// <summary>데모용으로 직접 그린 도트 고양이입니다. o 몸, d 줄무늬, w 흰 털, e 눈, n 코.</summary>
public static class CatArt
{
    private const int Width = 20;
    private const int Height = 17;
    private const float UnitsPerPixel = 4f;

    private static readonly string[] Body =
    {
        "...........o.....o..",
        "...........oo...oo..",
        "...........ooooooo..",
        "..oo.......ooooooo..",
        ".oo........oeoooeo..",
        ".o.........oeownew..",
        ".o.........oowwwww..",
        ".oo..oodoodoowwww...",
        "..oooooodoodoooo....",
        "....oooooooooooo....",
        "....ooooooooooww....",
        "....oowwwwwwooo.....",
    };

    private static readonly string[][] Walk =
    {
        new[] { "....oo.oo...oo.oo...", "...oo..oo..oo..oo...", "...ww..ww..ww..ww..." },
        new[] { ".....oooo....oooo...", ".....oooo....oooo...", ".....wwww....wwww..." },
        new[] { "....oo.oo...oo.oo...", "....oo..oo..oo..oo..", "....ww..ww..ww..ww.." },
        new[] { ".....oooo....oooo...", "......oo......oo....", "......ww......ww...." },
    };

    private static readonly string[] Crouch = { "...oooo....oooo.....", "...wwww....wwww....." };
    private static readonly string[] Air = { "..oo.oo......oo.oo..", ".ww..ww.......ww.ww." };

    public static SpriteClipSet Clips()
    {
        var walk = new List<Sprite>();
        for (int i = 0; i < Walk.Length; i++)
        {
            walk.Add(Frame(Walk[i], i % 2 == 0 ? 0 : 1, 0));
        }

        // 웅크림, 뛰어오름, 꼭대기, 내려옴, 착지 순서입니다.
        Sprite[] jump =
        {
            Frame(Crouch, 0, 0), Frame(Air, 0, 6), Frame(Air, 0, 11), Frame(Air, 0, 14), Frame(Air, 0, 14),
            Frame(Air, 0, 11), Frame(Air, 0, 6), Frame(Crouch, 0, 0),
        };

        return SpriteClipSet.Create(new[]
        {
            new SpriteClip("walk", walk.ToArray(), 8f, true),
            new SpriteClip("jump", jump, 8f, false),
        });
    }

    // bob은 몸을 한 칸 띄우고, lift는 그림 전체를 위로 올립니다.
    private static Sprite Frame(string[] legs, int bob, int lift)
    {
        var rows = new List<string>(Body);
        rows.AddRange(legs);
        var filled = new char[Width + 2, Height + 2 + 16];
        int canvasHeight = Height + 2 + 16;
        int top = canvasHeight - 1 - rows.Count - lift - bob;
        for (int y = 0; y < rows.Count; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                if (rows[y][x] != '.')
                {
                    filled[x + 1, top + y] = rows[y][x];
                }
            }
        }

        // 몸이 뜬 프레임은 다리를 한 줄 늘려 땅에 닿게 합니다.
        if (bob > 0)
        {
            for (int x = 0; x < Width + 2; x++)
            {
                filled[x, top + rows.Count] = filled[x, top + rows.Count - 1];
            }
        }

        var texture = new Texture2D(Width + 2, canvasHeight, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        for (int y = 0; y < canvasHeight; y++)
        {
            for (int x = 0; x < Width + 2; x++)
            {
                texture.SetPixel(x, canvasHeight - 1 - y, Paint(filled, x, y));
            }
        }

        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, Width + 2, canvasHeight), new Vector2(0.5f, 1f / canvasHeight),
            1f / UnitsPerPixel, 0, SpriteMeshType.FullRect);
    }

    private static Color32 Paint(char[,] filled, int x, int y)
    {
        switch (filled[x, y])
        {
            case 'o': return new Color32(227, 161, 79, 255);
            case 'd': return new Color32(186, 118, 50, 255);
            case 'w': return new Color32(252, 240, 219, 255);
            case 'e': return new Color32(36, 48, 58, 255);
            case 'n': return new Color32(214, 108, 92, 255);
        }

        // 빈칸 가운데 그림에 닿은 곳은 테두리입니다.
        bool edge = (x > 0 && filled[x - 1, y] != 0) || (x < filled.GetLength(0) - 1 && filled[x + 1, y] != 0)
            || (y > 0 && filled[x, y - 1] != 0) || (y < filled.GetLength(1) - 1 && filled[x, y + 1] != 0);
        return edge ? new Color32(36, 48, 58, 255) : new Color32(0, 0, 0, 0);
    }
}
