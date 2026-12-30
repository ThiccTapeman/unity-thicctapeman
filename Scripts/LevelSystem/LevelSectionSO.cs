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
        [Tooltip("Entry height in section-local coordinates. Shown in green on LevelSection.")]
        public float startLocalY;
        [Tooltip("Exit height in section-local coordinates. Shown in red on LevelSection.")]
        public float endLocalY;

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
            [Tooltip("Per-cell transforms, in the same order as tiles. Missing data keeps the tile asset's default transform.")]
            public Matrix4x4[] tileTransforms;
            [Tooltip("Per-cell flags, including transform locks. Missing data keeps the tile asset's default flags.")]
            public TileFlags[] tileFlags;
            public Vector3 localPosition;
            public Vector3 localEulerAngles;
            public Vector3 localScale = Vector3.one;
            public Color color = Color.white;
            public Vector3 tileAnchor;
            public int unityLayer;
            public int sortingLayerId;
            public int sortingOrder;
            public bool hasTilemapCollider;
            [HideInInspector] public bool hasPhysicsSettings;
            [Tooltip("Baked collider/rigidbody settings, including trigger state on both the tilemap and its composite. Re-bake older assets to capture these settings.")]
            public TilemapPhysicsData physics;
            [Tooltip("Baked MonoBehaviours and their serialized settings. Null keeps legacy section behavior.")]
            public List<TilemapScriptData> scripts;
        }

        [Serializable]
        public class TilemapPhysicsData
        {
            public bool enabled = true;
            public bool isTrigger;
            public Vector2 offset;
            public PhysicsMaterial2D material;
            public float extrusionFactor;
            public Collider2D.CompositeOperation compositeOperation;
            public bool hasComposite;
            public bool hasBody;
            public CompositePhysicsData composite;
            public RigidbodyPhysicsData body;
        }

        [Serializable]
        public class CompositePhysicsData
        {
            public bool enabled = true;
            public bool isTrigger;
            public Vector2 offset;
            public PhysicsMaterial2D material;
            public CompositeCollider2D.GeometryType geometryType;
            public CompositeCollider2D.GenerationType generationType;
            public float vertexDistance;
            public float offsetDistance;
            public float edgeRadius;
        }

        [Serializable]
        public class RigidbodyPhysicsData
        {
            public RigidbodyType2D bodyType;
            public bool simulated = true;
            public float gravityScale = 1f;
            public float mass = 1f;
            public float linearDamping;
            public float angularDamping;
            public RigidbodyConstraints2D constraints;
            public CollisionDetectionMode2D collisionDetectionMode;
            public RigidbodyInterpolation2D interpolation;
            public bool useFullKinematicContacts;
        }

        [Serializable]
        public class TilemapScriptData
        {
            public string typeName;
            public int componentIndex;
            public bool enabled = true;
            public string json;
            public List<TilemapScriptReference> references = new List<TilemapScriptReference>();
        }

        [Serializable]
        public class TilemapScriptReference
        {
            public int instanceId;
            public UnityEngine.Object asset;
            public int tilemapIndex = -1;
            public bool withinSection;
            public string sectionPath;
            public string objectId;
            public string componentTypeName;
            public int componentIndex;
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
