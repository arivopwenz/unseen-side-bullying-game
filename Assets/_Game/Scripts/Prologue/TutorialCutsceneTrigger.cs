using UnityEngine;
using BullyingGame.Core;
using BullyingGame.UI;

namespace BullyingGame.Prologue
{
    /// <summary>
    /// Attached to Triger-Cutscene at the Kelas VIII A door in scene Tutorial.
    /// Remains disarmed until the player finishes talking to Bima, then triggers
    /// Cutscene perkenalan kelas (MasukKelas sequence) via PrologueCinematics when Aji touches the trigger.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TutorialCutsceneTrigger : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Collider triggerCollider;

        [Header("Trigger Settings")]
        [SerializeField] private bool startArmed = false;
        [SerializeField] private PrologueCinematics.Sequence cutsceneSequence = PrologueCinematics.Sequence.MasukKelas;

        public bool IsArmed => _isArmed;
        public bool HasTriggered => _hasTriggered;

        private bool _isArmed;
        private bool _hasTriggered;

        private void Awake()
        {
            if (triggerCollider == null)
            {
                triggerCollider = GetComponent<Collider>();
            }
            if (triggerCollider != null)
            {
                triggerCollider.isTrigger = true;
            }
            _isArmed = startArmed;
        }

        private void Start() => Campaign.CampaignCheckpoint.SetProloguePart("Tutorial");

        /// <summary>
        /// Arms the trigger after Aji finishes talking to Bima.
        /// </summary>
        public void ArmTrigger()
        {
            _isArmed = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            TryTrigger(other);
        }

        private void OnTriggerStay(Collider other)
        {
            TryTrigger(other);
        }

        private void TryTrigger(Collider other)
        {
            if (!_isArmed || _hasTriggered || other == null)
            {
                return;
            }

            if (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading)
            {
                return;
            }

            if (playerTransform != null)
            {
                if (other.transform != playerTransform && !other.transform.IsChildOf(playerTransform))
                {
                    return;
                }
            }
            else if (other.GetComponentInParent<BullyingGame.Player.PlayerMovement>() == null)
            {
                return;
            }

            _hasTriggered = true;
            if (!PrologueCinematics.Load(cutsceneSequence))
            {
                Debug.LogWarning("[TutorialCutsceneTrigger] Gagal memuat 'Cutscene perkenalan kelas'. Pastikan scene terdaftar di Build Settings.");
                _hasTriggered = false;
            }
        }
    }
}
