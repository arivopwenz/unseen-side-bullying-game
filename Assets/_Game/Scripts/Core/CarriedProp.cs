using UnityEngine;

namespace BullyingGame.Core
{
    /// <summary>Marks a prop that characters carry around. Distance culling only knows where props start, so it must skip these.</summary>
    [DisallowMultipleComponent]
    public sealed class CarriedProp : MonoBehaviour { }
}
