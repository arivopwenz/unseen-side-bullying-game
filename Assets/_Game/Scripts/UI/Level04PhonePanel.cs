using UnityEngine;
using UnityEngine.UI;

namespace BullyingGame.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class Level04PhonePanel : MaskableGraphic
    {
        internal float Radius = 22;

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            RoundMesh.Round(mesh, 0, 0, rect.width, rect.height,
                Mathf.Min(Radius, Mathf.Min(rect.width, rect.height) * .5f), color);
        }
    }
}
