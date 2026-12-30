using UnityEngine;
using UnityEngine.Tilemaps;

namespace ThiccTapeman.LevelSystem
{
    public partial class LevelSection
    {
        private static LevelSectionSO.TilemapPhysicsData CaptureTilemapPhysics(Tilemap tilemap)
        {
            var collider = tilemap.GetComponent<TilemapCollider2D>();
            if (collider == null) return null;
            var data = new LevelSectionSO.TilemapPhysicsData
            {
                enabled = collider.enabled, isTrigger = collider.isTrigger,
                offset = collider.offset, material = collider.sharedMaterial,
                extrusionFactor = collider.extrusionFactor, compositeOperation = collider.compositeOperation
            };
            var composite = tilemap.GetComponent<CompositeCollider2D>();
            data.hasComposite = composite != null;
            if (composite != null) data.composite = new LevelSectionSO.CompositePhysicsData
            {
                enabled = composite.enabled, isTrigger = composite.isTrigger,
                offset = composite.offset, material = composite.sharedMaterial,
                geometryType = composite.geometryType, generationType = composite.generationType,
                vertexDistance = composite.vertexDistance, offsetDistance = composite.offsetDistance,
                edgeRadius = composite.edgeRadius
            };
            var body = tilemap.GetComponent<Rigidbody2D>();
            data.hasBody = body != null;
            if (body != null) data.body = new LevelSectionSO.RigidbodyPhysicsData
            {
                bodyType = body.bodyType, simulated = body.simulated, gravityScale = body.gravityScale,
                mass = body.mass, linearDamping = body.linearDamping, angularDamping = body.angularDamping,
                constraints = body.constraints, collisionDetectionMode = body.collisionDetectionMode,
                interpolation = body.interpolation, useFullKinematicContacts = body.useFullKinematicContacts
            };
            return data;
        }

        private void RestoreTilemapPhysics(Tilemap tilemap, LevelSectionSO.TilemapPhysicsData data)
        {
            if (data == null) { EnsureCompositeTilemapCollider(tilemap); return; }
            if (data.hasBody && data.body != null)
            {
                var body = tilemap.GetComponent<Rigidbody2D>();
                if (body == null) body = tilemap.gameObject.AddComponent<Rigidbody2D>();
                body.bodyType = data.body.bodyType;
                body.simulated = data.body.simulated;
                body.gravityScale = data.body.gravityScale;
                body.mass = data.body.mass;
                body.linearDamping = data.body.linearDamping;
                body.angularDamping = data.body.angularDamping;
                body.constraints = data.body.constraints;
                body.collisionDetectionMode = data.body.collisionDetectionMode;
                body.interpolation = data.body.interpolation;
                body.useFullKinematicContacts = data.body.useFullKinematicContacts;
            }
            if (data.hasComposite && data.composite != null)
            {
                var composite = tilemap.GetComponent<CompositeCollider2D>();
                if (composite == null) composite = tilemap.gameObject.AddComponent<CompositeCollider2D>();
                composite.geometryType = data.composite.geometryType;
                composite.generationType = data.composite.generationType;
                composite.vertexDistance = data.composite.vertexDistance;
                composite.offsetDistance = data.composite.offsetDistance;
                composite.edgeRadius = data.composite.edgeRadius;
                composite.offset = data.composite.offset;
                composite.sharedMaterial = data.composite.material;
                composite.isTrigger = data.composite.isTrigger;
                composite.enabled = data.composite.enabled;
            }
            var collider = tilemap.GetComponent<TilemapCollider2D>();
            if (collider == null) collider = tilemap.gameObject.AddComponent<TilemapCollider2D>();
            collider.offset = data.offset;
            collider.sharedMaterial = data.material;
            collider.extrusionFactor = data.extrusionFactor;
            collider.isTrigger = data.isTrigger;
            collider.compositeOperation = data.compositeOperation;
            collider.enabled = data.enabled;
        }

        private static void RefreshTilemapPhysics(Tilemap tilemap)
        {
            if (!tilemap.gameObject.activeInHierarchy) return;
            var collider = tilemap.GetComponent<TilemapCollider2D>();
            if (collider == null || !collider.enabled) return;
            collider.ProcessTilemapChanges();
            var composite = tilemap.GetComponent<CompositeCollider2D>();
            if (composite != null && composite.enabled) composite.GenerateGeometry();
        }
    }
}
