using System;
using System.Collections.Generic;
using BullyingGame.Interaction;
using UnityEngine;

namespace BullyingGame.Core
{
    /// <summary>
    /// Hides the contents of rooms the player cannot see, and turns the sun off while the camera is indoors.
    /// A room comes back when its door moves or the camera enters its zone, so every door can still be used.
    /// </summary>
    public sealed class RoomVisibility : MonoBehaviour
    {
        [Serializable]
        private sealed class Room
        {
            public string name;
            public SwingDoor door;
            [Tooltip("The contents are shown while the camera is in here. Include the area in front of windows without curtains.")]
            public Bounds zone;
            public GameObject[] contents;

            [NonSerialized] public readonly List<Renderer> renderers = new List<Renderer>();
            [NonSerialized] public readonly List<Light> lights = new List<Light>();
            [NonSerialized] public bool hidden;
            [NonSerialized] public float hideAt;
        }

        // Longer than a door takes to swing shut, so the room never vanishes through the gap.
        private const float HideDelay = 1f;

        [SerializeField] private Room[] rooms = Array.Empty<Room>();
        [SerializeField] private Light sun;
        [SerializeField] private Bounds[] indoors = Array.Empty<Bounds>();
        [SerializeField, Min(.01f)] private float sunFadeSeconds = .35f;

        private float sunIntensity;
        private float sunLevel = 1f;

        private void Start()
        {
            foreach (var room in rooms)
                foreach (var content in room.contents)
                {
                    if (content == null) continue;
                    foreach (var part in content.GetComponentsInChildren<Renderer>(true)) if (part.enabled) room.renderers.Add(part);
                    foreach (var lamp in content.GetComponentsInChildren<Light>(true)) if (lamp.enabled) room.lights.Add(lamp);
                }
        }

        private void LateUpdate()
        {
            var view = UnityEngine.Camera.main;
            if (view == null) return;
            Vector3 position = view.transform.position;
            foreach (var room in rooms)
            {
                if (room.zone.Contains(position) || (room.door != null && room.door.IsOpeningOrOpen))
                    room.hideAt = Time.time + HideDelay;
                SetHidden(room, Time.time >= room.hideAt);
            }
            FadeSun(IsIndoors(position) ? 0f : 1f);
        }

        private void OnDisable()
        {
            foreach (var room in rooms) SetHidden(room, false);
            if (sun == null || sunLevel >= 1f) return;
            sun.intensity = sunIntensity;
            sun.enabled = true;
            sunLevel = 1f;
        }

        private bool IsIndoors(Vector3 position)
        {
            foreach (var area in indoors) if (area.Contains(position)) return true;
            return false;
        }

        private static void SetHidden(Room room, bool hidden)
        {
            if (room.hidden == hidden) return;
            room.hidden = hidden;
            foreach (var part in room.renderers) if (part != null) part.enabled = !hidden;
            foreach (var lamp in room.lights) if (lamp != null) lamp.enabled = !hidden;
        }

        private void FadeSun(float target)
        {
            if (sun == null) return;
            // AreaSekolahGraphicsController owns the full intensity; read it only while the sun is untouched.
            if (sunLevel >= 1f) sunIntensity = sun.intensity;
            if (sunLevel == target) return;
            sunLevel = Mathf.MoveTowards(sunLevel, target, Time.unscaledDeltaTime / sunFadeSeconds);
            sun.intensity = sunIntensity * sunLevel;
            sun.enabled = sunLevel > 0f;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            foreach (var room in rooms) Gizmos.DrawWireCube(room.zone.center, room.zone.size);
            Gizmos.color = Color.yellow;
            foreach (var area in indoors) Gizmos.DrawWireCube(area.center, area.size);
        }
#endif
    }
}
