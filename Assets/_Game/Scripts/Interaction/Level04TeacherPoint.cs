using BullyingGame.Events;
using UnityEngine;

namespace BullyingGame.Interaction
{
    [RequireComponent(typeof(SphereCollider))]
    public sealed class Level04TeacherPoint : MonoBehaviour, IInteractable
    {
        [SerializeField] private Level04SchoolDirector director;

        internal Transform Teacher => director.Teacher;
        public string GetPromptText() => "Bicara dengan Bu Ratna";
        public bool CanInteract() => director != null && director.CanReport;
        public void Interact(GameObject interactor) => director.Report(interactor);
    }
}
