using UnityEngine;

namespace ProjectHell
{
    internal readonly struct ObjectiveMarker
    {
        public Vector2 Position { get; }
        public string Label { get; }
        public Color Color { get; }

        public ObjectiveMarker(Vector2 position, string label, Color color)
        {
            Position = position;
            Label = label;
            Color = color;
        }
    }
}
