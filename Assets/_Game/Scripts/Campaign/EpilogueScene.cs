using System;
using System.Collections;
using BullyingGame.Core;
using BullyingGame.UI;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BullyingGame.Campaign
{
    // The epilogue is one cutscene: a school day from morning to sunset, then the farewell page.
    [DefaultExecutionOrder(200)]
    internal sealed class EpilogueScene : MonoBehaviour
    {
        internal const string SceneName = "Epilog";
        private const string Farewell = "Satu suara yang berani bisa mengubah satu kelas.";

        [Serializable]
        private sealed class Daylight
        {
            public string name;
            [Tooltip("Detik Timeline saat suasana ini mulai.")] public float from;
            public Vector3 sunAngle;
            public Color sun = Color.white, skyLight = Color.white, sideLight = Color.gray, groundLight = Color.gray, haze = Color.white;
            public float intensity = 1.35f, hazeStart = 95f, hazeEnd = 320f;
            public Material sky;
        }

        [SerializeField] private PlayableDirector director;
        [SerializeField] private Light sun;
        [Header("Fokus lensa")]
        [SerializeField] private Volume lens;
        [SerializeField] private Transform focus, view;
        [SerializeField] private Daylight[] day = Array.Empty<Daylight>();
        private Daylight current;

        private IEnumerator Start()
        {
            BootstrapLauncher.EnsurePersistentSystems();
            GameStateManager.Instance?.SetState(GameState.Cinematic);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            Cinematics.TimelineCast.PrepareStandalone(director);
            director.timeUpdateMode = DirectorUpdateMode.GameTime;
            director.extrapolationMode = DirectorWrapMode.Hold;
            director.time = 0d;
            director.Evaluate();
            while (ChapterClosingTransition.IsOpening ||
                (LoadingScreenController.Instance && LoadingScreenController.Instance.IsLoading)) yield return null;
            director.Play();
            // The last frame is held: the farewell page takes its class photo from it.
            while (director.playableGraph.IsValid() && director.time < director.duration - .001) yield return null;
            Save();
            ChapterClosingTransition.Play("UNSEEN SIDE — TAMAT", () => Save() && ChapterSceneFlow.Load("01_MainMenu"),
                description: Farewell, last: true);
        }

        private static bool Save() => CampaignCheckpoint.CompleteStory(Farewell);

        private void LateUpdate()
        {
            Light((float)director.time);
            if (lens && lens.profile.TryGet<DepthOfField>(out var depth))
                depth.focusDistance.value = Mathf.Max(.3f, Vector3.Dot(focus.position - view.position, view.forward));
        }

        // The school scenery sets its own noon light, so the hour of the day is applied after it.
        internal void Light(float time)
        {
            Daylight now = null;
            foreach (var hour in day) if (hour.from <= time + .001f) now = hour;
            if (now == null) return;
            sun.transform.rotation = Quaternion.Euler(now.sunAngle);
            sun.color = now.sun;
            sun.intensity = now.intensity;
            if (now == current) return;
            current = now;
            if (now.sky) RenderSettings.skybox = now.sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = now.skyLight;
            RenderSettings.ambientEquatorColor = now.sideLight;
            RenderSettings.ambientGroundColor = now.groundLight;
            RenderSettings.fogColor = now.haze;
            RenderSettings.fogStartDistance = now.hazeStart;
            RenderSettings.fogEndDistance = now.hazeEnd;
        }
    }
}
