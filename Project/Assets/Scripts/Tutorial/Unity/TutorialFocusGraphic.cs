using UnityEngine;
using UnityEngine.UI;

namespace VRTutorial.Unity
{
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TutorialFocusGraphic : MaskableGraphic
    {
        public bool Circle { get; set; }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var rect = rectTransform.rect;
            if (Circle)
            {
                var radius = Mathf.Min(rect.width, rect.height) * 0.5f;
                const int segments = 48;
                for (var i = 0; i < segments; ++i)
                {
                    var a = i * 2f * Mathf.PI / segments;
                    var b = (i + 1) * 2f * Mathf.PI / segments;
                    var da = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                    var db = new Vector2(Mathf.Sin(b), Mathf.Cos(b));
                    Quad(mesh, da * (radius - 2), da * radius, db * radius, db * (radius - 2));
                }
            }
            else
            {
                Rect(mesh, rect.xMin, rect.yMin, rect.width, 3);
                Rect(mesh, rect.xMin, rect.yMax - 3, rect.width, 3);
                Rect(mesh, rect.xMin, rect.yMin, 3, rect.height);
                Rect(mesh, rect.xMax - 3, rect.yMin, 3, rect.height);
            }
        }
        private void Rect(VertexHelper mesh, float x, float y, float width, float height)
            => Quad(mesh, new Vector2(x, y), new Vector2(x, y + height), new Vector2(x + width, y + height), new Vector2(x + width, y));
        private void Quad(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            var index = mesh.currentVertCount;
            mesh.AddVert(a, color, Vector2.zero); mesh.AddVert(b, color, Vector2.zero);
            mesh.AddVert(c, color, Vector2.zero); mesh.AddVert(d, color, Vector2.zero);
            mesh.AddTriangle(index, index + 1, index + 2); mesh.AddTriangle(index + 2, index + 3, index);
        }
    }
}
