using System;
using System.Collections.Generic;
using UnityEngine;
using BullyingGame.Core;
using BullyingGame.Interaction;
using BullyingGame.LevelOne;
using BullyingGame.Player;
using BullyingGame.UI;

namespace BullyingGame.Dialogue
{
    /// <summary>
    /// Reusable optional NPC dialogue adapter.
    /// Bridges proximity interaction + InteractionPrompt to the scene's active dialogue system
    /// (LevelOneDirector/PrologueDialogueCanvas in Level01, with DialogueManager fallback)
    /// without duplicating input polling, Canvas UI, or quest state.
    /// </summary>
    public class NPCDialogueInteraction : MonoBehaviour, IInteractable
    {
        public static readonly HashSet<NPCDialogueInteraction> ActiveNPCs = new HashSet<NPCDialogueInteraction>();

        [Header("NPC & Isi Dialog (Edit Langsung di Inspector)")]
        [SerializeField] private string npcName = "";
        [SerializeField] private List<DialogueLine> dialogueLines = new List<DialogueLine>();
        [Tooltip("Opsional: fallback jika Dialogue Lines di atas kosong.")]
        [SerializeField] private DialogueData dialogueData;

        [Header("Interaksi")]
        [SerializeField] private Transform interactionAnchor;
        [SerializeField, Min(0.5f)] private float interactionDistance = 2.2f;
        [SerializeField] private bool interactionEnabled = true;
        [SerializeField] private bool repeatable = true;

        [Header("Referensi Existing")]
        [SerializeField] private Transform playerTransform;
        [SerializeField] private LevelOneDirector levelOneDirector;
        [SerializeField] private HoverInteraction interactionPrompt;
        [SerializeField] private Animator animator;

        [Header("Rotasi & Animasi Bicara")]
        [SerializeField] private bool facePlayerOnInteract = true;
        [SerializeField, Min(30f)] private float turnSpeed = 360f;
        [SerializeField] private string talkingParameter = "IsTalking";
        [SerializeField] private string talkingStateName = "Base Layer.Talking";
        [SerializeField] private string idleStateName = "Base Layer.Idle";
        [SerializeField, Range(0.05f, 0.5f)] private float stateBlendDuration = 0.25f;

        private bool hasInteractedOnce;
        private bool isInConversation;
        private bool isCurrentlyTalking;
        private bool animatorParamsChecked;
        private bool hasTalkingBoolParam;
        private bool hasTalkingState;
        private bool hasIdleState;
        private int talkingParamHash;
        private int talkingStateHash;
        private int idleStateHash;
        private DialogueManager subscribedFallbackManager;

        public string NpcName => string.IsNullOrWhiteSpace(npcName) ? gameObject.name : npcName;
        public DialogueData DialogueData => dialogueData;
        public List<DialogueLine> DialogueLines => dialogueLines;
        public float InteractionDistance => interactionDistance;
        public Vector3 AnchorPosition => interactionAnchor != null ? interactionAnchor.position : transform.position;
        public bool IsInConversation => isInConversation;

        private DialogueLine[] ResolveActiveLines()
        {
            if (levelOneDirector && levelOneDirector.DayTwoFlow &&
                levelOneDirector.DayTwoFlow.IsWaitingWithBima(transform))
                return new[]
                {
                    new DialogueLine { speakerName = "Aji", text = "Sik, makasih udah nemenin Bima." },
                    new DialogueLine { speakerName = NpcName, text = "Iya, Ji. Aku di sini sama Bima. Kamu mau ke mana?" },
                    new DialogueLine { speakerName = "Aji", text = "Aku mau cari bekalnya. Kalau ada apa-apa, panggil Bu Ratna, ya." },
                    new DialogueLine { speakerName = NpcName, text = "Siap. Kamu juga hati-hati, ya." }
                };
            if (dialogueLines != null && dialogueLines.Count > 0) return dialogueLines.ToArray();
            if (dialogueData != null && dialogueData.lines != null && dialogueData.lines.Length > 0) return dialogueData.lines;
            return null;
        }

        private bool HasDialogueLines()
        {
            return (dialogueLines != null && dialogueLines.Count > 0) ||
                   (dialogueData != null && dialogueData.lines != null && dialogueData.lines.Length > 0);
        }

        private void Awake()
        {
            if (animator == null) animator = GetComponent<Animator>() ?? GetComponentInChildren<Animator>();
            if (interactionPrompt == null) interactionPrompt = GetComponent<HoverInteraction>();
            CacheAnimatorCapabilities();
        }

        private void OnEnable()
        {
            ActiveNPCs.Add(this);
            CacheSceneReferences();
        }

        private void OnDisable()
        {
            ActiveNPCs.Remove(this);
            UnsubscribeFallbackManager();
            if (isInConversation)
            {
                isInConversation = false;
                SetTalkingAnimation(false);
            }
        }

        private void OnDestroy()
        {
            ActiveNPCs.Remove(this);
            UnsubscribeFallbackManager();
        }

        private void Update()
        {
            if (!isInConversation || !facePlayerOnInteract) return;
            Transform targetPlayer = ResolvePlayer();
            if (targetPlayer == null) return;

            Vector3 dir = Vector3.ProjectOnPlane(targetPlayer.position - transform.position, Vector3.up);
            if (dir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, targetRot, turnSpeed * Time.unscaledDeltaTime);
            }
        }

        public bool CanInteract()
        {
            Transform p = ResolvePlayer();
            if (!CanInteract(p)) return false;

            // Ensure only the single focused optional NPC shows a prompt / accepts input when multiple NPCs are close
            NPCDialogueInteraction focused = FindClosestEligible(p, levelOneDirector);
            return focused == this;
        }

        public bool CanInteract(Transform player)
        {
            if (!isActiveAndEnabled || !interactionEnabled || isInConversation) return false;
            if (!repeatable && hasInteractedOnce) return false;
            if (!HasDialogueLines()) return false;
            if (player == null || !player.gameObject.activeInHierarchy) return false;

            if (LoadingScreenController.Instance != null && LoadingScreenController.Instance.IsLoading) return false;
            if (GameStateManager.Instance != null && GameStateManager.Instance.CurrentState != GameState.Playing) return false;

            // Horizontal distance matches InteractionPrompt.IsPlayerInRange() 1:1
            Vector3 diff = player.position - AnchorPosition;
            diff.y = 0f;
            if (diff.sqrMagnitude > interactionDistance * interactionDistance) return false;

            CacheSceneReferences();
            if (levelOneDirector != null)
            {
                if (!levelOneDirector.CanStartOptionalDialogue()) return false;
                if (levelOneDirector.HasHigherPriorityTarget()) return false;
            }
            else if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
            {
                return false;
            }

            return true;
        }

        public string GetPromptText() => "Bicara dengan " + NpcName;

        public void Interact(GameObject interactor)
        {
            Transform target = interactor != null ? interactor.transform : ResolvePlayer();
            TryInteract(target);
        }

        public bool TryInteract(Transform player)
        {
            if (player == null) player = ResolvePlayer();
            if (!CanInteract(player)) return false;

            CacheSceneReferences();

            // Primary path in Level01: route through LevelOneDirector -> LevelOneView -> PrologueDialogueCanvas
            var activeLines = ResolveActiveLines();
            if (activeLines == null || activeLines.Length == 0) return false;

            if (levelOneDirector != null)
            {
                isInConversation = true;
                bool started = levelOneDirector.TryStartOptionalDialogue(
                    activeLines,
                    OnDialogueLineDisplayed,
                    OnDialogueFinishedOrCancelled);
                if (!started)
                {
                    isInConversation = false;
                    SetTalkingAnimation(false);
                    return false;
                }
                var flow = levelOneDirector.DayTwoFlow;
                if (flow && !flow.HasLibraryRoute) flow.BeginShot(transform);
                hasInteractedOnce = true;
                return true;
            }

            // Fallback path for other scenes using DialogueManager directly
            var mgr = DialogueManager.Instance;
            if (mgr == null || mgr.IsDialogueActive) return false;

            var dataToPlay = dialogueData;
            if (dataToPlay == null)
            {
                dataToPlay = ScriptableObject.CreateInstance<DialogueData>();
                dataToPlay.lines = activeLines;
            }

            SubscribeFallbackManager(mgr);
            isInConversation = true;
            if (!mgr.TryStartDialogue(dataToPlay))
            {
                isInConversation = false;
                UnsubscribeFallbackManager();
                return false;
            }

            hasInteractedOnce = true;
            return true;
        }

        public static NPCDialogueInteraction FindClosestEligible(Transform player, LevelOneDirector director = null)
        {
            if (player == null) return null;
            NPCDialogueInteraction best = null;
            float bestSqr = float.MaxValue;

            foreach (var npc in ActiveNPCs)
            {
                if (npc == null || !npc.isActiveAndEnabled || !npc.interactionEnabled || npc.isInConversation) continue;
                if (!npc.repeatable && npc.hasInteractedOnce) continue;
                if (!npc.HasDialogueLines()) continue;

                Vector3 diff = player.position - npc.AnchorPosition;
                diff.y = 0f;
                float sqr = diff.sqrMagnitude;
                if (sqr > npc.interactionDistance * npc.interactionDistance) continue;

                if (director != null && (!director.CanStartOptionalDialogue() || director.HasHigherPriorityTarget()))
                    return null;

                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = npc;
                }
            }

            return best;
        }

        private void OnDialogueLineDisplayed(DialogueLine line)
        {
            if (!isInConversation || (line != null && line.ContinuesPreviousLine)) return;
            bool myTurn = line != null && IsSpeakerThisNpc(line.speakerName);
            SetTalkingAnimation(myTurn);
        }

        private void OnDialogueFinishedOrCancelled()
        {
            if (!isInConversation) return;
            isInConversation = false;
            SetTalkingAnimation(false);
            UnsubscribeFallbackManager();
        }

        private bool IsSpeakerThisNpc(string speaker)
        {
            if (string.IsNullOrWhiteSpace(speaker)) return false;
            string clean = speaker.Split('(')[0].Trim();
            return string.Equals(clean, NpcName.Trim(), StringComparison.OrdinalIgnoreCase);
        }

        private void SetTalkingAnimation(bool talking)
        {
            if (isCurrentlyTalking == talking) return;
            isCurrentlyTalking = talking;
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return;

            CacheAnimatorCapabilities();
            if (hasTalkingBoolParam)
            {
                animator.SetBool(talkingParamHash, talking);
            }
            else if (talking && hasTalkingState)
            {
                animator.CrossFadeInFixedTime(talkingStateHash, stateBlendDuration);
            }
            else if (!talking && hasIdleState)
            {
                animator.CrossFadeInFixedTime(idleStateHash, stateBlendDuration);
            }
        }

        private void CacheAnimatorCapabilities()
        {
            if (animatorParamsChecked || animator == null || animator.runtimeAnimatorController == null) return;
            animatorParamsChecked = true;
            hasTalkingBoolParam = false;
            if (!string.IsNullOrEmpty(talkingParameter))
            {
                talkingParamHash = Animator.StringToHash(talkingParameter);
                foreach (var p in animator.parameters)
                {
                    if (p.type == AnimatorControllerParameterType.Bool && p.name == talkingParameter)
                    {
                        hasTalkingBoolParam = true;
                        break;
                    }
                }
            }

            talkingStateHash = Animator.StringToHash(talkingStateName);
            idleStateHash = Animator.StringToHash(idleStateName);
            hasTalkingState = !string.IsNullOrEmpty(talkingStateName) && animator.HasState(0, talkingStateHash);
            hasIdleState = !string.IsNullOrEmpty(idleStateName) && animator.HasState(0, idleStateHash);
        }

        private Transform ResolvePlayer()
        {
            if (playerTransform != null) return playerTransform;
            CacheSceneReferences();
            return playerTransform;
        }

        private void CacheSceneReferences()
        {
            if (levelOneDirector == null)
                levelOneDirector = FindFirstObjectByType<LevelOneDirector>();

            if (playerTransform == null)
            {
                if (levelOneDirector != null && levelOneDirector.Player != null)
                    playerTransform = levelOneDirector.Player.transform;
                else
                {
                    var pm = FindFirstObjectByType<PlayerMovement>();
                    if (pm != null) playerTransform = pm.transform;
                }
            }
        }

        private void SubscribeFallbackManager(DialogueManager mgr)
        {
            UnsubscribeFallbackManager();
            subscribedFallbackManager = mgr;
            subscribedFallbackManager.OnLineDisplayed += OnDialogueLineDisplayed;
            subscribedFallbackManager.OnDialogueEnded += OnDialogueFinishedOrCancelled;
        }

        private void UnsubscribeFallbackManager()
        {
            if (subscribedFallbackManager == null) return;
            subscribedFallbackManager.OnLineDisplayed -= OnDialogueLineDisplayed;
            subscribedFallbackManager.OnDialogueEnded -= OnDialogueFinishedOrCancelled;
            subscribedFallbackManager = null;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.35f, 0.85f, 1f, 0.7f);
            Gizmos.DrawWireSphere(AnchorPosition, interactionDistance);
        }
    }
}
