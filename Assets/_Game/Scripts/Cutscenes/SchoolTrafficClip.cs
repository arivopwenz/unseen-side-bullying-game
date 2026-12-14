using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Rendering;
using UnityEngine.Timeline;

namespace BullyingGame.Cutscenes
{
    public sealed class SchoolTrafficClip : PlayableAsset, ITimelineClipAsset
    {
        [SerializeField] private GameObject van;
        [SerializeField] private GameObject[] additionalVehicles = new GameObject[0];
        [SerializeField, Min(1)] private float speed = 8f;
        [SerializeField, Min(10)] private float visibility = 68f;
        [SerializeField, Min(1)] private float gapSeconds = 5f;
        [SerializeField] private Vector3 roadCentre = new Vector3(0, 0, -61.1f);
        [SerializeField] private float laneOffset = 3.8f;

        public ClipCaps clipCaps => ClipCaps.None;

        public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
        {
            var playable = ScriptPlayable<Traffic>.Create(graph);
            playable.GetBehaviour().Setup(this);
            return playable;
        }

        public sealed class Traffic : PlayableBehaviour
        {
            private SchoolTrafficClip settings;
            private readonly GameObject[] sources = new GameObject[2];
            private readonly float[] wheelRadii = new float[2];
            private readonly GameObject[] vehicles = new GameObject[2];
            private readonly Transform[][] wheels = new Transform[2][];
            private readonly Quaternion[][] rest = new Quaternion[2][];
            private float time;
            private bool visible;

            public void Setup(SchoolTrafficClip clip) => settings = clip;

            public override void ProcessFrame(Playable playable, FrameData info, object playerData)
            {
                if (!settings.van || info.effectiveWeight <= 0)
                {
                    Hide();
                    return;
                }

                time = (float)playable.GetTime();
                if (!visible)
                {
                    visible = true;
                    RenderPipelineManager.beginCameraRendering += BeforeRender;
                }
                if (UnityEngine.Camera.main) Place(UnityEngine.Camera.main.transform.position);
            }

            // Cinemachine may finish a cut after the Timeline graph is evaluated.
            private void BeforeRender(ScriptableRenderContext context, UnityEngine.Camera camera)
            {
                if (camera && camera == UnityEngine.Camera.main) Place(camera.transform.position);
            }

            private static void Release(GameObject vehicle)
            {
                if (!vehicle) return;
                vehicle.SetActive(false);
                if (Application.isPlaying) Object.Destroy(vehicle);
                else Object.DestroyImmediate(vehicle);
            }

            private void SelectVehicle(int lane, int pass)
            {
                // Alternate lanes at the school gate, including when seeking backwards.
                int count = 1 + settings.additionalVehicles.Length;
                int index = ((pass * 2 + lane) % count + count) % count;
                var source = index == 0 ? settings.van : settings.additionalVehicles[index - 1];
                if (!source) source = settings.van;
                if (vehicles[lane] && sources[lane] == source) return;

                Release(vehicles[lane]);
                sources[lane] = source;
                CreateVehicle(lane, source);
            }

            private void CreateVehicle(int lane, GameObject source)
            {
                var root = Object.Instantiate(source);
                root.name = "School traffic " + (lane + 1) + " / " + source.name;
                foreach (var part in root.GetComponentsInChildren<Transform>(true))
                    part.gameObject.hideFlags = HideFlags.HideAndDontSave;
                vehicles[lane] = root;
                // All fleet prefabs have their origin on the road surface.
                wheelRadii[lane] = root.transform.InverseTransformPoint(
                    root.transform.GetChild(0).GetChild(0).position).y;
                wheels[lane] = new Transform[4];
                rest[lane] = new Quaternion[4];
                for (int i = 0; i < 4; i++)
                {
                    var wheel = root.transform.GetChild(0).GetChild(i);
                    wheels[lane][i] = wheel;
                    rest[lane][i] = wheel.localRotation;
                }
            }

            private void Place(Vector3 camera)
            {
                var centre = settings.roadCentre;
                float radius = settings.visibility;
                float spacing = 2 * radius + settings.speed * settings.gapSeconds;
                for (int lane = 0; lane < 2; lane++)
                {
                    int direction = lane == 0 ? 1 : -1;
                    float distance = settings.speed * time - 40 - lane * spacing * .5f;
                    float x = centre.x + direction * distance;
                    // Only the nearest occurrence on each lane needs a model.
                    int pass = Mathf.RoundToInt(direction * (x - camera.x) / spacing);
                    x -= direction * pass * spacing;
                    var position = new Vector3(x, centre.y, centre.z + direction * settings.laneOffset);
                    if ((position - camera).sqrMagnitude > radius * radius ||
                        x < -170 || x > 1180 || Mathf.Abs(camera.z - centre.z) > 36)
                    {
                        if (vehicles[lane]) vehicles[lane].SetActive(false);
                        continue;
                    }

                    SelectVehicle(lane, pass);
                    var vehicle = vehicles[lane];
                    vehicle.transform.SetPositionAndRotation(position, Quaternion.Euler(0, direction * 90, 0));
                    var spin = Quaternion.AngleAxis(distance / wheelRadii[lane] * Mathf.Rad2Deg, Vector3.right);
                    for (int i = 0; i < 4; i++)
                        wheels[lane][i].localRotation = spin * rest[lane][i];
                    vehicle.SetActive(true);
                }
            }

            private void Hide()
            {
                if (!visible) return;
                visible = false;
                RenderPipelineManager.beginCameraRendering -= BeforeRender;
                foreach (var vehicle in vehicles)
                    if (vehicle) vehicle.SetActive(false);
            }

            public override void OnBehaviourPause(Playable playable, FrameData info) => Hide();

            public override void OnPlayableDestroy(Playable playable)
            {
                Hide();
                foreach (var vehicle in vehicles) Release(vehicle);
            }
        }
    }
}
