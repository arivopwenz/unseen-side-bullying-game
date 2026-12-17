using UnityEngine;
namespace BullyingGame.LevelOne
{
    public class LevelOneItemVisuals : MonoBehaviour
    {
        [Header("Item state drives visibility")]
        [SerializeField] private LevelOneDirector director;
        [SerializeField] private GameObject bottle, lunch;
        MeshRenderer bottleMesh, lunchMesh;
        LevelOneBottleGrab grab;
        SpriteRenderer halo;
        Texture2D gradient;

        void Awake()
        {
            if (bottle) bottleMesh = bottle.GetComponentInChildren<MeshRenderer>(true);
            // The classroom uses the actual incident prop, not the legacy lunch marker.
            var props = GetComponent<LevelOneIncidentProps>();
            if (props && props.LunchBox) lunchMesh = props.LunchBox.GetComponentInChildren<MeshRenderer>(true);
            grab = GetComponent<LevelOneBottleGrab>();
        }

        void LateUpdate()
        {
            MeshRenderer target = null;
            if (director && director.Ready && director.IsDayTwo && director.Searching)
            {
                if (!director.Progress.bottleTaken)
                    target = grab && grab.PickingUp ? null : bottleMesh;
                else if (!director.Progress.lunchTaken)
                    target = lunchMesh;
            }
            if (!target || !target.gameObject.activeInHierarchy)
            {
                if (halo) halo.enabled = false;
                return;
            }

            if (!target.enabled) target.enabled = true;
            var camera = UnityEngine.Camera.main;
            if (!camera || target.forceRenderingOff)
            {
                if (halo) halo.enabled = false;
                return;
            }
            if (!halo) CreateHalo();
            halo.enabled = true;
            var bounds = target.bounds;
            var view = camera.transform;
            halo.transform.SetPositionAndRotation(bounds.center + view.forward * .10f, view.rotation);
            float pulse = .5f + .5f * Mathf.Sin(Time.time * 3f);
            halo.color = new Color(1f, .79f, .24f, .57f + .16f * pulse);
            float diameter = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
            halo.transform.localScale = Vector3.one * (diameter * (2.25f + .16f * pulse));
        }

        void CreateHalo()
        {
            const int size = 64;
            gradient = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                float x = (i % size + .5f) * 2f / size - 1f;
                float y = (i / size + .5f) * 2f / size - 1f;
                float alpha = Mathf.Clamp01(1f - x * x - y * y);
                pixels[i] = new Color(1f, 1f, 1f, alpha * alpha * alpha);
            }
            gradient.SetPixels32(pixels);
            gradient.Apply(false, true);
            halo = new GameObject("Cahaya barang Bima").AddComponent<SpriteRenderer>();
            halo.transform.SetParent(transform, false);
            halo.sprite = Sprite.Create(gradient, new Rect(0, 0, size, size), Vector2.one * .5f, size, 0, SpriteMeshType.FullRect);
        }

        void OnDisable()
        {
            if (halo) halo.enabled = false;
        }

        void OnDestroy()
        {
            if (halo) Destroy(halo.sprite);
            if (gradient) Destroy(gradient);
        }
        void Update()
        {
            if (director == null || !director.Ready) return;
            if (bottle != null)
            {
                bool visible = director.IsDayTwo
                    ? director.Searching || director.Step?.id == "greet" || director.Step?.id == "incident" ||
                        director.Step?.id == "clue" || director.Progress.bottleTaken
                    : director.Searching && director.Progress.bottleFound && !director.Progress.bottleTaken;
                if (bottle.activeSelf != visible) bottle.SetActive(visible);
            }
            if (lunch != null)
                lunch.SetActive(!director.IsDayTwo && director.Searching && director.Progress.lunchFound && !director.Progress.lunchTaken);
        }
    }
}
