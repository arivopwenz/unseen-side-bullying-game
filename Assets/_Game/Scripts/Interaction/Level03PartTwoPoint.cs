using BullyingGame.Events;
using UnityEngine;

namespace BullyingGame.Interaction
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class Level03PartTwoPoint : MonoBehaviour, IInteractable
    {
        public enum Role { Raka, Bima, Bottle, Radit, Tree, Glasses, Fatimah }

        [Header("Interaksi Chapter 3")]
        [SerializeField] private Level03PartTwoDirector director;
        [SerializeField] private Role role;
        [SerializeField] private string prompt;
        [SerializeField, Range(0, 2)] private int treeIndex;

        public Role Kind => role;
        public int TreeIndex => treeIndex;
        public string GetPromptText() => prompt;
        public bool CanInteract() => isActiveAndEnabled && director != null && director.CanUse(this);
        public void Interact(GameObject interactor)
        {
            if (CanInteract()) director.Use(this, interactor);
        }
    }
}
