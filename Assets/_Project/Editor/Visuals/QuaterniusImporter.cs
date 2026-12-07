using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>
    /// Copies ONLY the models and textures the game uses out of the Quaternius zips (CC0) in AssetsSource/ into
    /// Assets/_Project/ThirdParty/Quaternius/. Import settings are applied by <see cref="QuaterniusPostprocessor"/>.
    /// </summary>
    public static class QuaterniusImporter
    {
        public const string Root = "Assets/_Project/ThirdParty/Quaternius";
        public const string Heroes = Root + "/RpgCharacters";
        public const string Monsters = Root + "/UltimateMonsters";
        public const string Nature = Root + "/StylizedNature";
        public const string Props = Root + "/FantasyProps";

        public static readonly string[] HeroModels = { "Wizard", "Warrior", "Ranger" };

        public static readonly string[] NatureModels =
        {
            "CommonTree_1", "CommonTree_3", "CommonTree_5", "Pine_1", "Pine_2", "Bush_Common", "Bush_Common_Flowers",
            "Flower_3_Group", "Flower_4_Group", "Grass_Common_Short", "Grass_Wispy_Short", "Clover_1", "Plant_1",
            "Mushroom_Common", "Rock_Medium_1", "Rock_Medium_2", "Pebble_Round_1", "Pebble_Round_3"
        };

        public static readonly string[] NatureTextures =
        {
            "Bark_NormalTree", "Leaves_NormalTree_C", "Leaves_TwistedTree_C", "Leaf_Pine_C", "Leaves", "Grass", "Flowers",
            "Mushrooms", "Rocks_Diffuse", "PathRocks_Diffuse"
        };

        public static readonly string[] PropModels = { "Chest_Wood", "Coin", "Potion_1", "Axe_Bronze" };
        public static readonly string[] PropTextures = { "T_Trim_Metal_BaseColor", "T_Trim_Props_BaseColor", "T_Trim_Furniture_BaseColor" };

        private static readonly Dictionary<string, string> MonsterModels = new Dictionary<string, string>
        {
            { "PinkBlob", "Blob" }, { "Dragon", "Flying" }, { "Yeti", "Big" }, { "Wizard", "Blob" }, { "Demon", "Big" },
            { "GreenSpikyBlob", "Blob" }, { "Ghost_Skull", "Flying" }
        };

        [MenuItem("Tools/MonsterRush/Import Quaternius Assets")]
        public static void Import()
        {
            string source = Path.GetFullPath("AssetsSource");
            string rpg = FindZip(source, "RPG Characters");
            string monsters = FindZip(source, "Ultimate Monsters");
            string nature = FindZip(source, "Stylized Nature");
            string props = FindZip(source, "Fantasy Props");
            if (rpg == null || monsters == null || nature == null)
            {
                Debug.LogError("[Import] Missing zips in " + source + " (need RPG Characters, Ultimate Monsters, Stylized Nature).");
                return;
            }

            var heroFiles = new Dictionary<string, string>();
            foreach (string hero in HeroModels)
            {
                heroFiles["/FBX/" + hero + ".fbx"] = Heroes + "/" + hero + ".fbx";
                heroFiles["/Textures/" + hero + "_Texture.png"] = Heroes + "/" + hero + "_Texture.png";
            }

            heroFiles["/License.txt"] = Heroes + "/License.txt";
            Extract(rpg, heroFiles, exclude: "Humanoid");

            var monsterFiles = new Dictionary<string, string>
            {
                { "Ultimate Monsters/Atlas_Monsters.png", Monsters + "/Atlas_Monsters.png" },
                { "Ultimate Monsters/License.txt", Monsters + "/License.txt" }
            };
            foreach (KeyValuePair<string, string> m in MonsterModels)
            {
                monsterFiles["/" + m.Value + "/FBX/" + m.Key + ".fbx"] = Monsters + "/" + m.Value + "_" + m.Key + ".fbx";
            }

            Extract(monsters, monsterFiles);

            var natureFiles = new Dictionary<string, string>();
            foreach (string model in NatureModels)
            {
                natureFiles["FBX (Unity)/" + model + ".fbx"] = Nature + "/" + model + ".fbx";
            }

            foreach (string texture in NatureTextures)
            {
                natureFiles["Textures/" + texture + ".png"] = Nature + "/" + texture + ".png";
            }

            natureFiles["License_Standard.txt"] = Nature + "/License.txt";
            Extract(nature, natureFiles, exclude: "glTF/");

            if (props != null)
            {
                var propFiles = new Dictionary<string, string>();
                foreach (string model in PropModels)
                {
                    propFiles["Exports/FBX/" + model + ".fbx"] = Props + "/" + model + ".fbx";
                }

                foreach (string texture in PropTextures)
                {
                    propFiles["Textures/" + texture + ".png"] = Props + "/" + texture + ".png";
                }

                propFiles["License_Standard.txt"] = Props + "/License.txt";
                Extract(props, propFiles, exclude: "Exports/glTF", alsoExclude: "Exports/OBJ");
            }

            AssetDatabase.Refresh();
            Debug.Log("[Import] Quaternius subset imported into " + Root);
        }

        private static string FindZip(string folder, string prefix) =>
            Directory.Exists(folder) ? Directory.GetFiles(folder, "*.zip").FirstOrDefault(f => Path.GetFileName(f).StartsWith(prefix)) : null;

        /// <summary>Extracts the entries whose path ends with a key to the mapped destination (never uses paths from the zip).</summary>
        private static void Extract(string zip, Dictionary<string, string> wanted, string exclude = null, string alsoExclude = null)
        {
            var done = new HashSet<string>();
            using (var stream = File.OpenRead(zip))
            using (var archive = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                foreach (ZipArchiveEntry entry in archive.Entries)
                {
                    if ((exclude != null && entry.FullName.Contains(exclude)) || (alsoExclude != null && entry.FullName.Contains(alsoExclude)))
                    {
                        continue;
                    }

                    foreach (KeyValuePair<string, string> pair in wanted)
                    {
                        bool match = entry.FullName == pair.Key || entry.FullName.EndsWith(pair.Key.StartsWith("/") ? pair.Key : "/" + pair.Key);
                        if (!match || done.Contains(pair.Key))
                        {
                            continue;
                        }

                        Directory.CreateDirectory(Path.GetDirectoryName(pair.Value));
                        using (Stream input = entry.Open())
                        using (FileStream output = File.Create(pair.Value))
                        {
                            input.CopyTo(output);
                        }

                        done.Add(pair.Key);
                        break;
                    }
                }
            }

            foreach (string missing in wanted.Keys.Where(k => !done.Contains(k)))
            {
                Debug.LogWarning("[Import] Not found in " + Path.GetFileName(zip) + ": " + missing);
            }
        }
    }
}
