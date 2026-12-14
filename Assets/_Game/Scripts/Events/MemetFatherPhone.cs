using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.Events
{
    internal sealed class MemetFatherPhone : MonoBehaviour
    {
        private Transform actor, hand, finger;
        private Material caseMaterial;

        internal static MemetFatherPhone Create(Animator father)
        {
            if (!father || !father.isHuman) return null;
            if (!father.hasTransformHierarchy)
                AnimatorUtility.DeoptimizeTransformHierarchy(father.gameObject);
            var wrist = father.GetBoneTransform(HumanBodyBones.LeftHand);
            if (!wrist) return null;

            var prop = new GameObject("HP Ayah - hasil taruhan");
            prop.transform.SetParent(father.transform, false);
            prop.transform.localScale = Vector3.one / Mathf.Max(.001f, father.transform.lossyScale.x);
            var phone = prop.AddComponent<MemetFatherPhone>();
            phone.actor = father.transform;
            phone.hand = wrist;
            phone.finger = father.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            phone.Build();
            phone.UpdatePose();
            return phone;
        }

        private void Build()
        {
            var shell = GameObject.CreatePrimitive(PrimitiveType.Cube);
            shell.name = "Bodi HP";
            shell.transform.SetParent(transform, false);
            shell.transform.localScale = new Vector3(.11f, .20f, .014f);
            shell.GetComponent<Collider>().enabled = false;
            var renderer = shell.GetComponent<Renderer>();
            var shader = renderer.sharedMaterial != null ? renderer.sharedMaterial.shader : null;
            if (shader)
            {
                caseMaterial = new Material(shader) { color = new Color(.055f, .064f, .078f) };
                renderer.sharedMaterial = caseMaterial;
            }

            var screen = new GameObject("Layar hasil taruhan", typeof(RectTransform), typeof(Canvas));
            screen.transform.SetParent(transform, false);
            // World-space UI faces along its local -Z axis.
            screen.transform.localPosition = Vector3.back * .0075f;
            screen.transform.localScale = Vector3.one * .0004f;
            var canvas = screen.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var area = screen.GetComponent<RectTransform>();
            area.sizeDelta = new Vector2(245, 460);
            Panel(area, "Latar", new Vector2(245, 460), 0, new Color32(16, 21, 32, 255));
            Panel(area, "Status", new Vector2(219, 112), 38, new Color32(100, 32, 46, 255));

            Label(area, "HASIL TARUHAN", 170, 22, new Color32(212, 221, 234, 255));
            Label(area, "RONDE SELESAI", 117, 17, new Color32(161, 178, 196, 255));
            Label(area, "KALAH", 38, 46, new Color32(255, 180, 177, 255));
            Label(area, "Saldo tersisa\nRp 0", -100, 29, Color.white);
            Panel(area, "Indikator", new Vector2(66, 5), -204, new Color32(124, 139, 154, 255));
        }

        private static void Panel(RectTransform parent, string name, Vector2 size, float y, Color color)
        {
            var item = new GameObject(name, typeof(RectTransform), typeof(Image));
            item.transform.SetParent(parent, false);
            var rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = size;
            rect.anchoredPosition = Vector2.up * y;
            var image = item.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
        }

        private static void Label(RectTransform parent, string value, float y, float size, Color color)
        {
            var item = new GameObject(value, typeof(RectTransform), typeof(TextMeshProUGUI));
            item.transform.SetParent(parent, false);
            var rect = item.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(224, 100);
            rect.anchoredPosition = Vector2.up * y;
            var text = item.GetComponent<TextMeshProUGUI>();
            text.text = value;
            text.fontSize = size;
            text.fontStyle = FontStyles.Bold;
            text.alignment = TextAlignmentOptions.Center;
            text.color = color;
            text.raycastTarget = false;
        }

        internal void UpdatePose()
        {
            Vector3 normal = (Vector3.up * 1.4f - actor.forward).normalized;
            Vector3 palm = finger ? Vector3.Lerp(hand.position, finger.position, .70f)
                : hand.position + Vector3.down * .045f;
            Vector3 longAxis = Vector3.ProjectOnPlane(Vector3.up, normal).normalized;
            transform.SetPositionAndRotation(palm + normal * .026f + longAxis * .043f,
                Quaternion.LookRotation(-normal, longAxis));
        }

        private void LateUpdate() => UpdatePose();

        private void OnDestroy()
        {
            if (caseMaterial) Destroy(caseMaterial);
        }
    }
}
