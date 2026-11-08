using TextEntryModes.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace TextEntryModes.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class GestureDotsGraphic : MaskableGraphic
    {
        private RingPosition _selected;
        public void Select(RingPosition position) { if (_selected != position) { _selected = position; SetVerticesDirty(); } }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            const int steps = 24;
            for (var i = 0; i < 4; ++i)
            {
                var center = i == 1 ? new Vector2(-30, 0) : i == 2 ? new Vector2(30, 0)
                    : i == 3 ? new Vector2(0, 30) : Vector2.zero;
                var tint = i == (int)_selected ? new Color(0.94f, 0.86f, 1f) : new Color(0.29f, 0.23f, 0.38f);
                var first = mesh.currentVertCount;
                mesh.AddVert(center, tint, Vector2.zero);
                for (var j = 0; j <= steps; ++j)
                {
                    var angle = j * 2f * Mathf.PI / steps;
                    var direction = new Vector2(Mathf.Cos(angle), -Mathf.Sin(angle));
                    mesh.AddVert(center + direction * 6f, tint, Vector2.zero);
                    var transparent = tint;
                    transparent.a = 0;
                    mesh.AddVert(center + direction * 7.5f, transparent, Vector2.zero);
                }
                for (var j = 0; j < steps; ++j)
                {
                    var a = first + 1 + j * 2;
                    mesh.AddTriangle(first, a, a + 2);
                    mesh.AddTriangle(a, a + 1, a + 3);
                    mesh.AddTriangle(a + 3, a + 2, a);
                }
            }
        }
    }
}
