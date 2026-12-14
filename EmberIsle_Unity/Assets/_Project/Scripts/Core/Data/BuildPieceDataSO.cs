using System;
using UnityEngine;

namespace EmberIsle.Core
{
    [CreateAssetMenu(menuName = "EmberIsle/Data/Build Piece Data", fileName = "BuildPiece_New")]
    public sealed class BuildPieceDataSO : ScriptableObject
    {
        public string pieceId;
        public string displayName;
        public BuildPieceType pieceType;
        public bool snapToGrid = true;
        public Vector3 gridSize = new Vector3(3f, 2.5f, 3f);
        public float placementYOffset;
        public bool providesShelter;
        public float maxHealth = 120f;
        public IngredientAmount[] cost = Array.Empty<IngredientAmount>();
        public GameObject placedPrefab;
        public Mesh previewMesh;
    }
}
