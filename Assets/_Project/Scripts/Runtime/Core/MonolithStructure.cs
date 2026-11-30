using System;
using System.Collections.Generic;
using UnityEngine;

namespace SoothingStack.Core
{
    /// <summary>One placed layer, in core-local space. Plain data so it can be saved and reused later
    /// (for example in a bonus climb round built from the player's own monolith).</summary>
    [Serializable]
    public struct MonolithLayer
    {
        public int faceIndex;
        public Vector2 center;   // x, z on the face
        public Vector2 size;     // x, z extents
        public float height;     // bottom of the layer, measured from the face surface
        public bool perfect;
    }

    [Serializable]
    public class MonolithStructure
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int faceCount = 1;
        public float layerHeight;
        public List<MonolithLayer> layers = new List<MonolithLayer>();

        public int Count => layers.Count;
        public MonolithLayer Top => layers[layers.Count - 1];

        public string ToJson(bool pretty = false) => JsonUtility.ToJson(this, pretty);

        public static MonolithStructure FromJson(string json) => JsonUtility.FromJson<MonolithStructure>(json);
    }
}
