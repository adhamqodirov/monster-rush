using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace MonsterRush.Editor
{
    /// <summary>
    /// The launcher label is "Monster Rush" (the Product Name) everywhere, and «Монстр Раш» on Russian-language
    /// devices. Unity generates the launcher module's values/strings.xml with app_name; we add a values-ru override
    /// to the exported Gradle project before it is built.
    /// </summary>
    public sealed class AndroidLocalizedName : IPostGenerateGradleAndroidProject
    {
        public const string RussianName = "Монстр Раш";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // "path" is the unityLibrary module; the launcher module is its sibling.
            string launcher = Path.GetFullPath(Path.Combine(path, "..", "launcher"));
            if (!Directory.Exists(launcher))
            {
                Debug.LogWarning("[Android] launcher module not found at " + launcher + "; the Russian app name was not added.");
                return;
            }

            string folder = Path.Combine(launcher, "src", "main", "res", "values-ru");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "strings.xml"),
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<resources>\n    <string name=\"app_name\">" + RussianName + "</string>\n</resources>\n");
            Debug.Log("[Android] Added values-ru/strings.xml (app_name = " + RussianName + ").");
        }
    }
}
