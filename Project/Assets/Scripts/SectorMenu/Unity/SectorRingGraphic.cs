using UnityEngine;
using UnityEngine.UI;

namespace SectorMenu.Unity
{
    /// <summary>One sprite-free mesh: annular wedges with feathered edges and per-sector colour.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class SectorRingGraphic : MaskableGraphic
    {
        private const int Rows = 6;
        private int _count;
        private int _selected = -1;
        private float _outer;
        private float _inner;
        private float _gap;
        private Color _normal;
        private Color _highlight;

        public void Configure(int count, float outerRadius, float innerRadius, float gap, Color normal, Color highlight)
        {
            _count = count;
            _outer = outerRadius;
            _inner = innerRadius;
            _gap = gap;
            _normal = normal;
            _highlight = highlight;
            raycastTarget = false;
            SetVerticesDirty();
        }

        public void Select(int index)
        {
            if (_selected == index) return;
            _selected = index;
            SetVerticesDirty();
        }

        public void SetHighlight(Color color)
        {
            if (_highlight == color) return;
            _highlight = color;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_count < 1 || _inner <= 0 || _outer <= _inner) return;
            var step = 2f * Mathf.PI / _count;
            var middle = (_inner + _outer) * 0.5f;
            var gapAngle = _count == 1 ? 0f : Mathf.Min(_gap / middle, step * 0.12f);
            var feather = Mathf.Min(1.5f, (_outer - _inner) * 0.08f);
            var outline = Mathf.Min(2f, (_outer - _inner) * 0.08f);
            for (var sector = 0; sector < _count; ++sector)
            {
                var start = sector * step - step * 0.5f + gapAngle * 0.5f;
                var arc = step - gapAngle;
                // Fixed maximum chord length, so curvature quality is independent of sector count.
                var segments = Mathf.Max(4, Mathf.CeilToInt(arc * _outer / 6f));
                var angularFeather = _count == 1 ? 0f : Mathf.Min(feather / middle, arc * 0.2f);
                var fill = sector == _selected ? _highlight : _normal;
                var edge = Color.Lerp(fill, Color.white, 0.22f);
                edge.a = fill.a;
                var first = mesh.currentVertCount;
                // Extra columns keep edge feathering thin even for very wide sectors.
                var columns = segments + 3;
                for (var column = 0; column < columns; ++column)
                {
                    var offset = column == 0 ? 0f : column == columns - 1 ? arc
                        : angularFeather + (arc - angularFeather * 2f) * (column - 1) / segments;
                    var angle = start + offset;
                    var direction = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                    var angularAlpha = _count > 1 && (column == 0 || column == columns - 1) ? 0f : 1f;
                    for (var row = 0; row < Rows; ++row)
                    {
                        float radius;
                        switch (row)
                        {
                            case 0: radius = _inner; break;
                            case 1: radius = _inner + feather; break;
                            case 2: radius = _inner + feather + outline; break;
                            case 3: radius = _outer - feather - outline; break;
                            case 4: radius = _outer - feather; break;
                            default: radius = _outer; break;
                        }
                        var tint = row == 1 || row == 4 ? edge : fill;
                        tint.a *= row == 0 || row == Rows - 1 ? 0f : angularAlpha;
                        mesh.AddVert(direction * radius, tint, Vector2.zero);
                    }
                }
                for (var column = 0; column < columns - 1; ++column)
                    for (var row = 0; row < Rows - 1; ++row)
                    {
                        var a = first + column * Rows + row;
                        var b = a + 1;
                        var c = b + Rows;
                        var d = a + Rows;
                        mesh.AddTriangle(a, b, c);
                        mesh.AddTriangle(c, d, a);
                    }
            }
        }
    }
}
