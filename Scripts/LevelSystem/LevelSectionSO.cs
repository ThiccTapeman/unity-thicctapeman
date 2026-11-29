using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace ThiccTapeman.LevelSystem
{
    /// <summary>
    /// Stores baked tilemaps and prefab placements for a level section.
    /// </summary>
    [CreateAssetMenu(menuName = "ThiccTapeman/Level/Level Section", fileName = "LevelSection")]
    public class LevelSectionSO : ScriptableObject
    {
        // ------------------------------------ //
        // Section Data                         //
        // ------------------------------------ //
        #region Section Data

        public string sectionId;
        public Bounds localBounds;

        public List<TilemapLayerData> tilemapLayers = new List<TilemapLayerData>();
        public List<PrefabPlacement> prefabPlacements = new List<PrefabPlacement>();

        #endregion

        // ------------------------------------ //
        // Tilemap Data                         //
        // ------------------------------------ //
        #region Tilemap Data

        [Serializable]
        public class TilemapLayerData
        {
            public string name;
            public Vector3Int origin;
            public Vector3Int size;
            public TileBase[] tiles;
            public Vector3 localPosition;
            public Vector3 localEulerAngles;
            public Vector3 localScale = Vector3.one;
            public Color color = Color.white;
            public Vector3 tileAnchor;
            public int unityLayer;
            public int sortingLayerId;
            public int sortingOrder;
            public bool hasTilemapCollider;
        }

        #endregion

        // ------------------------------------ //
        // Prefab Placements And Object IDs     //
        // ------------------------------------ //
        #region Prefab Placements And Object IDs

        [Serializable]
        public class PrefabPlacement
        {
            public GameObject prefab;
            public Vector3 position;
            public Quaternion rotation = Quaternion.identity;
            public Vector3 scale = Vector3.one;
            public int unityLayer;
            public int sortingLayerId;
            public int sortingOrder;
            public List<PrefabProperty> properties = new List<PrefabProperty>();
            public List<ObjectIdEntry> objectIds = new List<ObjectIdEntry>();
        }

        [Serializable]
        public class ObjectIdEntry
        {
            public string path;
            public string indexPath;
            public string id;
        }

        #endregion

        // ------------------------------------ //
        // Property Value Types                 //
        // ------------------------------------ //
        #region Property Value Types

        public enum PrefabPropertyType
        {
            Int,
            Float,
            Bool,
            String,
            Object,
            Vector2,
            Vector3,
            Vector4,
            Color,
            Quaternion,
            Vector2Int,
            Vector3Int,
            Rect,
            RectInt,
            Bounds,
            BoundsInt,
            AnimationCurve,
            Gradient,
            Enum,
            UnityEvent
        }

        #endregion

        // ------------------------------------ //
        // Serialized Property Data             //
        // ------------------------------------ //
        #region Serialized Property Data

        [Serializable]
        public class PrefabProperty
        {
            public string name;
            public string componentTypeName;
            public string componentPath;
            public string propertyPath;
            public PrefabPropertyType type = PrefabPropertyType.Int;
            public int intValue;
            public float floatValue;
            public bool boolValue;
            public string stringValue;
            public UnityEngine.Object objectValue;
            public string objectPath;
            public string objectComponentTypeName;
            public bool objectPathIsSectionRoot;
            public string objectId;
            public int objectComponentIndex = -1;
            public Vector2 vector2Value;
            public Vector3 vector3Value;
            public Vector4 vector4Value;
            public Color colorValue = Color.white;
            public Quaternion quaternionValue = Quaternion.identity;
            public Vector2Int vector2IntValue;
            public Vector3Int vector3IntValue;
            public Rect rectValue;
            public RectInt rectIntValue;
            public Bounds boundsValue;
            public BoundsInt boundsIntValue;
            public AnimationCurve animationCurveValue;
            public Gradient gradientValue;
            public string enumTypeName;
            public int enumIntValue;
            public List<UnityEventCall> unityEventCalls = new List<UnityEventCall>();
        }

        #endregion

        // ------------------------------------ //
        // Unity Event Data                     //
        // ------------------------------------ //
        #region Unity Event Data

        [Serializable]
        public class UnityEventCall
        {
            public string targetPath;
            public string targetComponentTypeName;
            public bool targetPathIsSectionRoot;
            public UnityEngine.Object targetObject;
            public string targetObjectId;
            public int targetComponentIndex = -1;
            public string methodName;
            public int mode;
            public int callState;
            public string objectArgTypeName;
            public UnityEngine.Object objectArg;
            public string objectArgPath;
            public string objectArgComponentTypeName;
            public bool objectArgPathIsSectionRoot;
            public string objectArgObjectId;
            public int objectArgComponentIndex = -1;
            public int intArg;
            public float floatArg;
            public string stringArg;
            public bool boolArg;
        }

        #endregion

    }
}
