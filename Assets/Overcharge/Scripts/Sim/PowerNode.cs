using UnityEngine;

namespace Overcharge
{
    public enum NodeKind { Transformer, Panel, Core }
    /// <summary>Anything Murdoc can drain: roof transformers, wall panels and the plant core.</summary>
    public class PowerNode
    {
        public Vector3 pos; public float yaw; public NodeKind kind; public int district, id; public float charge = 1f; public bool tapped, broken; public float regen;
        public float Capacity { get { return kind == NodeKind.Core ? 260 : kind == NodeKind.Transformer ? 110 : 34; } }
        public Vector3 Mouth { get { return pos + Vector3.up * (kind == NodeKind.Panel ? 0f : kind == NodeKind.Core ? 3f : 1.35f); } }
    }
}
