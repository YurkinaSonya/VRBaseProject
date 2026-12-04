using UnityEngine;
using UnityEngine.UI;

namespace VRWorkspace.Unity
{
    /// <summary>Resolution-independent rounded backplate/handle, without sprite assets.</summary>
    public sealed class WorkspaceSurfaceGraphic : MaskableGraphic
    {
        public float Radius { get; set; } = 16;
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            var radius = Mathf.Min(Radius, Mathf.Min(r.width, r.height) * 0.5f);
            mesh.AddVert(r.center, color, Vector2.zero);
            const int segments = 10;
            for (var corner = 0; corner < 4; ++corner)
            {
                var centre = new Vector2(corner < 2 ? r.xMax - radius : r.xMin + radius,
                    corner == 0 || corner == 3 ? r.yMin + radius : r.yMax - radius);
                for (var i = 0; i <= segments; ++i)
                {
                    var angle = (-90 + corner * 90 + i * 90f / segments) * Mathf.Deg2Rad;
                    mesh.AddVert(centre + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector2.zero);
                }
            }
            var count = 4 * (segments + 1);
            for (var i = 0; i < count; ++i) mesh.AddTriangle(0, 1 + i, 1 + (i + 1) % count);
        }
    }
}
