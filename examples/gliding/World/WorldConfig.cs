using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Example.World
{
    /// <summary>References to package assets that must be included in the build.</summary>
    public sealed class WorldConfig : ScriptableObject { public PostProcessData postProcess; }
}
