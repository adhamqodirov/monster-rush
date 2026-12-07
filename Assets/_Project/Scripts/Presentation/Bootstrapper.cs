using MonsterRush.Application;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace MonsterRush.Presentation
{
    /// <summary>
    /// Composition root (ARCHITECTURE.md §6): the only object placed in the Boot scene. Configures the player,
    /// creates the services and the UI, then hands over to <see cref="App"/>.
    /// </summary>
    public sealed class Bootstrapper : MonoBehaviour
    {
        private void Awake()
        {
            UnityEngine.Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            Screen.orientation = ScreenOrientation.Portrait;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            EnsureCamera();
            EnsureEventSystem();

            var services = new AppServices(gameObject);
            InitLanguage(services);
            InitPlayerName(services);
            gameObject.AddComponent<App>().Init(services);
        }

        private static void InitPlayerName(AppServices services)
        {
            GameSettings settings = services.Settings.Current;
            if (PlayerNames.Clean(settings.PlayerName) != null)
            {
                return;
            }

            settings.PlayerName = PlayerNames.Generate(Random.Range(0, 9000));
            services.Settings.Save();
        }

        private static void InitLanguage(AppServices services)
        {
            GameSettings settings = services.Settings.Current;
            if (settings.LanguageChosen)
            {
                Loc.SetSilently(settings.Language);
                return;
            }

            // First run: Russian/CIS devices get Russian, everything else English.
            string iso = UnityEngine.Application.systemLanguage switch
            {
                SystemLanguage.Russian => "ru",
                SystemLanguage.Ukrainian => "uk",
                SystemLanguage.Belarusian => "be",
                _ => System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName
            };
            Loc.SetSilently(Loc.DetectDefault(iso));
        }

        private static void EnsureCamera()
        {
            Camera camera = Camera.main;
            if (camera == null)
            {
                var go = new GameObject("Main Camera") { tag = "MainCamera" };
                camera = go.AddComponent<Camera>();
            }

            if (camera.GetComponent<AudioListener>() == null)
            {
                camera.gameObject.AddComponent<AudioListener>();
            }

            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = UI.Palette.BackgroundBottom;
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null)
            {
                return;
            }

            var go = new GameObject("EventSystem", typeof(EventSystem));
            var module = go.AddComponent<InputSystemUIInputModule>();
            module.AssignDefaultActions();
        }
    }
}
