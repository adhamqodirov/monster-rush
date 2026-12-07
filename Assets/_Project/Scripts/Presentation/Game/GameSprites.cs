using System.Collections.Generic;
using UnityEngine;

namespace MonsterRush.Presentation.Game
{
    /// <summary>
    /// All gameplay art, drawn in code as pixel-art grids (the CC0 Kenney packs could not be downloaded automatically)
    /// and packed into ONE atlas texture, so every sprite shares a material and the SRP batcher can draw hundreds of them together.
    /// </summary>
    public static class GameSprites
    {
        public const float Ppu = 16f;

        private static readonly Dictionary<char, Color> Palette = new Dictionary<char, Color>
        {
            ['k'] = Hex(0x1A0F2B), ['w'] = Hex(0xF4EBDD),
            ['g'] = Hex(0x66E08A), ['G'] = Hex(0x1FA05A), ['l'] = Hex(0xB9FFC9),
            ['p'] = Hex(0x9B5DE5), ['P'] = Hex(0x5A2D9C), ['q'] = Hex(0xD6B3FF),
            ['r'] = Hex(0xE63946), ['R'] = Hex(0x8F1D2C), ['o'] = Hex(0xFF8C42), ['y'] = Hex(0xFFD23F),
            ['b'] = Hex(0x4DA3FF), ['B'] = Hex(0x2457A6), ['c'] = Hex(0x9BEFFF),
            ['s'] = Hex(0xF2C9A0), ['S'] = Hex(0xC99468),
            ['n'] = Hex(0x8A5A33), ['N'] = Hex(0x5A3820),
            ['a'] = Hex(0x9AA3B5), ['A'] = Hex(0x5C6479), ['d'] = Hex(0xCDD5E4),
            ['e'] = Hex(0xE8E0C8), ['E'] = Hex(0xB9AE8F)
        };

        private static bool _built;
        private static Texture2D _atlas;
        private static Material _material;
        private static Texture2D _groundTexture;

        public static Sprite Hero, Slime, Bat, Golem, Archer, Charger, Necromancer;
        public static Sprite Gem, Coin, Potion, Magnet, Bolt, Arrow, Orb, Axe, Beam, Ring, Shadow, Puff, Square;
        public static Sprite Tombstone, DeadTree, Rock, Bones, Tuft;
        public static Sprite Ground;

        public static Material Material
        {
            get
            {
                Build();
                return _material;
            }
        }

        public static Texture2D AtlasTexture
        {
            get
            {
                Build();
                return _atlas;
            }
        }

        public static void Build()
        {
            if (_built)
            {
                return;
            }

            _built = true;
            var names = new List<string>();
            var textures = new List<Texture2D>();
            var pivots = new List<Vector2>();

            void Add(string name, string[] rows, float pivotY = 0.5f)
            {
                names.Add(name);
                textures.Add(Parse(rows));
                pivots.Add(new Vector2(0.5f, pivotY));
            }

            void AddTexture(string name, Texture2D texture, float pivotY = 0.5f)
            {
                names.Add(name);
                textures.Add(texture);
                pivots.Add(new Vector2(0.5f, pivotY));
            }

            Add("hero", HeroRows, 0.1f);
            Add("slime", SlimeRows, 0.1f);
            Add("bat", BatRows, 0.3f);
            Add("golem", GolemRows, 0.1f);
            Add("archer", ArcherRows, 0.1f);
            Add("charger", ChargerRows, 0.1f);
            Add("necro", NecroRows, 0.1f);
            Add("gem", GemRows);
            Add("coin", CoinRows);
            Add("potion", PotionRows);
            Add("magnet", MagnetRows);
            Add("bolt", BoltRows);
            Add("arrow", ArrowRows);
            Add("orb", OrbRows);
            Add("axe", AxeRows);
            Add("tomb", TombRows, 0.1f);
            Add("tree", TreeRows, 0.05f);
            Add("rock", RockRows, 0.1f);
            Add("bones", BonesRows, 0.3f);
            Add("tuft", TuftRows, 0.1f);
            AddTexture("beam", Solid(4, 4, Color.white));
            AddTexture("square", Solid(4, 4, Color.white));
            AddTexture("ring", Ring64());
            AddTexture("shadow", Disc(32, 12, new Color(0f, 0f, 0f, 0.4f)), 0.5f);
            AddTexture("puff", SoftDisc(16));

            _atlas = new Texture2D(8, 8, TextureFormat.RGBA32, false) { name = "GameAtlas" };
            Rect[] uvs = _atlas.PackTextures(textures.ToArray(), 2, 1024, false);
            _atlas.filterMode = FilterMode.Point;
            _atlas.wrapMode = TextureWrapMode.Clamp;

            var map = new Dictionary<string, Sprite>();
            for (int i = 0; i < names.Count; i++)
            {
                Rect px = new Rect(uvs[i].x * _atlas.width, uvs[i].y * _atlas.height, uvs[i].width * _atlas.width, uvs[i].height * _atlas.height);
                Sprite sprite = Sprite.Create(_atlas, px, pivots[i], Ppu, 0, SpriteMeshType.FullRect);
                sprite.name = names[i];
                map[names[i]] = sprite;
            }

            Hero = map["hero"]; Slime = map["slime"]; Bat = map["bat"]; Golem = map["golem"]; Archer = map["archer"];
            Charger = map["charger"]; Necromancer = map["necro"]; Gem = map["gem"]; Coin = map["coin"]; Potion = map["potion"];
            Magnet = map["magnet"]; Bolt = map["bolt"]; Arrow = map["arrow"]; Orb = map["orb"]; Axe = map["axe"];
            Beam = map["beam"]; Square = map["square"]; Ring = map["ring"]; Shadow = map["shadow"]; Puff = map["puff"];
            Tombstone = map["tomb"]; DeadTree = map["tree"]; Rock = map["rock"]; Bones = map["bones"]; Tuft = map["tuft"];

            _material = Resources.Load<Material>("Materials/SpriteUnlit");
            if (_material == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                _material = new Material(shader) { name = "SpriteUnlit (runtime)" };
            }

            _groundTexture = BuildGround();
            Ground = Sprite.Create(_groundTexture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
            Ground.name = "ground";
        }

        // ----- drawing helpers -----

        private static Color Hex(int rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f);

        private static Texture2D Parse(string[] rows)
        {
            int h = rows.Length;
            int w = 0;
            foreach (string row in rows)
            {
                w = Mathf.Max(w, row.Length);
            }

            var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                string row = rows[h - 1 - y];
                for (int x = 0; x < w; x++)
                {
                    char c = x < row.Length ? row[x] : '.';
                    pixels[y * w + x] = Palette.TryGetValue(c, out Color color) ? color : Color.clear;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }

        private static Texture2D Solid(int w, int h, Color color)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var p = new Color[w * h];
            for (int i = 0; i < p.Length; i++) p[i] = color;
            t.SetPixels(p);
            t.Apply(false, false);
            return t;
        }

        private static Texture2D Disc(int w, int h, Color color)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var p = new Color[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = (x + 0.5f - w * 0.5f) / (w * 0.5f), dy = (y + 0.5f - h * 0.5f) / (h * 0.5f);
                    p[y * w + x] = dx * dx + dy * dy <= 1f ? color : Color.clear;
                }
            }

            t.SetPixels(p);
            t.Apply(false, false);
            return t;
        }

        private static Texture2D SoftDisc(int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var p = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    p[y * size + x] = new Color(1f, 1f, 1f, a * a);
                }
            }

            t.SetPixels(p);
            t.Apply(false, false);
            return t;
        }

        private static Texture2D Ring64()
        {
            const int size = 64;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear };
            var p = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.93f) / 0.07f);
                    p[y * size + x] = new Color(1f, 1f, 1f, a);
                }
            }

            t.SetPixels(p);
            t.Apply(false, false);
            return t;
        }

        private static Texture2D BuildGround()
        {
            const int size = 32;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
            var p = new Color[size * size];
            Color baseColor = Hex(0x2A1F3D), alt = Hex(0x2F2346), dark = Hex(0x231A33), grass = Hex(0x3A5A45);
            var rng = new System.Random(4242);
            for (int i = 0; i < p.Length; i++)
            {
                double r = rng.NextDouble();
                p[i] = r < 0.12 ? dark : r < 0.3 ? alt : baseColor;
            }

            for (int i = 0; i < 14; i++)
            {
                int x = rng.Next(size), y = rng.Next(size);
                p[y * size + x] = grass;
                if (rng.NextDouble() < 0.5)
                {
                    p[((y + 1) % size) * size + x] = grass;
                }
            }

            t.SetPixels(p);
            t.Apply(false, false);
            return t;
        }

        // ----- pixel art (y goes down in the strings; '.' = transparent) -----

        private static readonly string[] HeroRows =
        {
            "................",
            ".......kk.......",
            "......kqpk......",
            ".....kqpppk.....",
            "....kqppPppk....",
            "...kkkkkkkkkk...",
            "....kssssssk....",
            "....kskssksk....",
            "....kssssssk....",
            ".....kwwwwk.....",
            "....kpppppPk....",
            "...kpppyyppPk...",
            "...kppppppppPk..",
            "...kpppppppPPk..",
            "....kkkkkkkkk...",
            "................"
        };

        private static readonly string[] SlimeRows =
        {
            "................",
            "................",
            "................",
            "................",
            ".....kkkkkk.....",
            "...kkggggggkk...",
            "..kgglggggggGk..",
            ".kgglgggggggggk.",
            ".kgggggggggggGk.",
            ".kggkwkggkwkggk.",
            ".kggkkkggkkkggk.",
            ".kgggggggggggGk.",
            "..kgggggkkgggk..",
            "..kGGGGGGGGGGk..",
            "...kkkkkkkkkk...",
            "................"
        };

        private static readonly string[] BatRows =
        {
            "................",
            "................",
            "................",
            "..kk........kk..",
            ".kPPk......kPPk.",
            "kPPPPk.kk.kPPPPk",
            "kPPPPPkPPkPPPPPk",
            "kPPkPPPPPPPPkPPk",
            ".kk.kPrPPrPk.kk.",
            "....kPPPPPPk....",
            ".....kPkkPk.....",
            "......kkkk......",
            "................",
            "................",
            "................",
            "................"
        };

        private static readonly string[] GolemRows =
        {
            "................",
            "....kkkkkkkk....",
            "...kaaddddaak...",
            "...kadkddkdak...",
            "...kaarddraak...",
            "..kkaaaaaaaakk..",
            ".kaakAAAAAAkaak.",
            ".kaakAaaaaAkaak.",
            ".kaakAaaaaAkaak.",
            ".kaakAAAAAAkaak.",
            ".kkk.kaaaak.kkk.",
            "....kaaAAaak....",
            "....kaak.kaak...",
            "....kAAk.kAAk...",
            "....kkkk.kkkk...",
            "................"
        };

        private static readonly string[] ArcherRows =
        {
            "................",
            "................",
            ".....kkkkkk.....",
            "....keeeeeek....",
            "....kekeekek....",
            "....keeeeeek....",
            ".....kekekk.....",
            "....kkeeeekn....",
            "...kEeeEEeeknN..",
            "...kEeeEEeekNn..",
            "....kkeeeekNn...",
            ".....keEEekn....",
            ".....keekeek....",
            ".....kEEkEEk....",
            ".....kkk.kkk....",
            "................"
        };

        private static readonly string[] ChargerRows =
        {
            "................",
            "..ke........ek..",
            "..kek......kek..",
            "...kekkkkkkek...",
            "...kRrrrrrrRk...",
            "..kRrykrrkyrRk..",
            "..kRrrrrrrrrRk..",
            "..kRrrkwwkrrRk..",
            "..kRrrkkkkrrRk..",
            "...kRrrrrrrRk...",
            "..kkRRrrrrRRkk..",
            ".krrkRRRRRRkrrk.",
            ".kkk.kRkkRk.kkk.",
            "......kk.kk.....",
            "................",
            "................"
        };

        private static readonly string[] NecroRows =
        {
            "................",
            "....kkkkkkkk....",
            "...kPPPPPPPPk...",
            "..kPPPeeeePPPk..",
            "..kPPekeekePPk..",
            "..kPPeeeeeePPk..",
            "..kPPPekekPPPk..",
            ".kPPPPPPPPPPPPk.",
            ".kPpPPPyyPPPpPk.",
            ".kPpPPPPPPPPpPk.",
            "kPPpPPPPPPPPpPPk",
            "kPPPPPPPPPPPPPPk",
            "kPPPpPPPPPPpPPPk",
            ".kPPPPPPPPPPPPk.",
            "..kkkkkkkkkkkk..",
            "................"
        };

        private static readonly string[] GemRows =
        {
            "........",
            "...kk...",
            "..kwck..",
            ".kwccck.",
            ".kccbbk.",
            "..kbbk..",
            "...kk...",
            "........"
        };

        private static readonly string[] CoinRows =
        {
            "........",
            "..kkkk..",
            ".kyyyyk.",
            ".kywoyk.",
            ".kyyoyk.",
            ".kyyyyk.",
            "..kkkk..",
            "........"
        };

        private static readonly string[] PotionRows =
        {
            "........",
            "...kk...",
            "...kk...",
            "..krrk..",
            ".krrwrk.",
            ".krrrrk.",
            "..kkkk..",
            "........"
        };

        private static readonly string[] MagnetRows =
        {
            "........",
            ".rr..rr.",
            ".rr..rr.",
            ".kk..kk.",
            ".aaaaaa.",
            ".aaaaaa.",
            "..kkkk..",
            "........"
        };

        private static readonly string[] BoltRows =
        {
            "........",
            "...yy...",
            "..yyyy..",
            ".yywwyy.",
            ".yywwyy.",
            "..yyyy..",
            "...yy...",
            "........"
        };

        private static readonly string[] ArrowRows =
        {
            "........",
            "........",
            "..n.....",
            ".nn.....",
            "dddddddd",
            ".nn.....",
            "..n.....",
            "........"
        };

        private static readonly string[] OrbRows =
        {
            "........",
            "..pppp..",
            ".pqqppp.",
            ".pqpppp.",
            ".pppppP.",
            ".ppppPP.",
            "..PPPP..",
            "........"
        };

        private static readonly string[] AxeRows =
        {
            "................",
            "......kkkk......",
            ".....kdddak.....",
            "....kddaaak.....",
            "....kdaakkk.....",
            ".....kkknk......",
            "......knk.......",
            "......knk.......",
            "......knk.......",
            "......kNk.......",
            "......kNk.......",
            ".......k........",
            "................",
            "................",
            "................",
            "................"
        };

        private static readonly string[] TombRows =
        {
            "................",
            "....kkkkkkkk....",
            "...kaaddddaak...",
            "..kaddaaaadaak..",
            "..kadaaAAaadak..",
            "..kaaaaAAaaaak..",
            "..kadaaaaaaaak..",
            "..kaaaaakaaaak..",
            "..kaaaakkkaaak..",
            "..kaaaaakaaaak..",
            "..kAaaaaaaaaAk..",
            ".kkAAAAAAAAAAkk.",
            ".kGGkkkkkkkkGGk.",
            "................",
            "................",
            "................"
        };

        private static readonly string[] TreeRows =
        {
            "................",
            "......kk........",
            ".....knnk..kk...",
            "..kk.knnk.knk...",
            "..knkknnkknk....",
            "...knknnknk.....",
            "....kknnkk..kk..",
            "..kk.knnk..knk..",
            "..knkknNkknk....",
            "...kknNNkk......",
            ".....knNk.......",
            ".....knNk.......",
            "....knNNnk......",
            "...kNNNNNNk.....",
            "................",
            "................"
        };

        private static readonly string[] RockRows =
        {
            "................",
            "................",
            "................",
            "................",
            ".....kkkkk......",
            "...kkaadddakk...",
            "..kaadddaaaaak..",
            ".kaaddaaaAAaaak.",
            ".kaaaaaaaAAAaak.",
            ".kAaaaaaAAAAAAk.",
            "..kkAAAAAAAAkk..",
            "....kkkkkkkk....",
            "................",
            "................",
            "................",
            "................"
        };

        private static readonly string[] BonesRows =
        {
            "................",
            "................",
            "................",
            "................",
            "................",
            "..kk.....kk.....",
            ".kEEkkkkkEEk....",
            ".kEeeEEEEeeEk...",
            "..kkEeeeeEkk....",
            "...kkEEEEkk.kk..",
            "....kkkkkk.kEk..",
            ".............k..",
            "................",
            "................",
            "................",
            "................"
        };

        private static readonly string[] TuftRows =
        {
            "........",
            "........",
            "........",
            "..G..G..",
            "..GgGG..",
            ".GGgGgG.",
            ".GgGGgG.",
            "........"
        };
    }
}
