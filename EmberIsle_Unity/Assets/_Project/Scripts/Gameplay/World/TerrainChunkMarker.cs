using UnityEngine;

namespace EmberIsle.Gameplay
{
    /// <summary>
    /// Marks a streamed 3D Marching Cubes terrain sub-chunk GameObject so excavation raycasts identify it directly.
    /// </summary>
    public sealed class TerrainChunkMarker : MonoBehaviour
    {
        public Vector3Int SubChunkCoord;
    }
}
