using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Tilemaps;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace ThiccTapeman.LevelSystem
{
    public partial class LevelSection
    {
        private List<LevelSectionSO.TilemapScriptData> CaptureTilemapScripts(Tilemap tilemap, Tilemap[] tilemaps)
        {
            var scripts = new List<LevelSectionSO.TilemapScriptData>();
            foreach (var script in tilemap.GetComponents<MonoBehaviour>())
            {
                if (script == null) continue;
                var data = new LevelSectionSO.TilemapScriptData
                {
                    typeName = script.GetType().AssemblyQualifiedName,
                    componentIndex = ExactComponentIndex(script),
                    enabled = script.enabled,
                    json = JsonUtility.ToJson(script)
                };
#if UNITY_EDITOR
                var serialized = new SerializedObject(script);
                var property = serialized.GetIterator();
                var capturedIds = new HashSet<int>();
                while (property.Next(true))
                {
                    if (property.propertyType != SerializedPropertyType.ObjectReference) continue;
                    var value = property.objectReferenceValue;
                    if (value == null || !capturedIds.Add(value.GetInstanceID())) continue;
                    var reference = CaptureScriptReference(value, tilemaps);
                    data.references.Add(reference);
                    if (reference.asset == null && reference.tilemapIndex < 0 && !reference.withinSection
                        && string.IsNullOrEmpty(reference.objectId) && !property.propertyPath.StartsWith("m_"))
                        Debug.LogWarning($"Tilemap script '{script.GetType().Name}.{property.propertyPath}' references an object outside this section. That reference will load as null; use runtime lookup for persistent managers.", script);
                }
#endif
                scripts.Add(data);
            }
            return scripts;
        }

#if UNITY_EDITOR
        private LevelSectionSO.TilemapScriptReference CaptureScriptReference(UnityEngine.Object value, Tilemap[] tilemaps)
        {
            var reference = new LevelSectionSO.TilemapScriptReference { instanceId = value.GetInstanceID() };
            if (EditorUtility.IsPersistent(value))
            {
                reference.asset = value;
                return reference;
            }
            Transform target = value is GameObject gameObject ? gameObject.transform
                : value is Component component ? component.transform : null;
            if (target == null) return reference;
            if (value is Component targetComponent)
            {
                reference.componentTypeName = targetComponent.GetType().AssemblyQualifiedName;
                reference.componentIndex = ExactComponentIndex(targetComponent);
            }
            for (int i = 0; i < tilemaps.Length; i++)
            {
                if (tilemaps[i] != null && tilemaps[i].transform == target)
                {
                    reference.tilemapIndex = i;
                    return reference;
                }
            }
            reference.objectId = GetObjectId(target);
            if (TryGetTransformPathIfChild(transform, target, out string path))
            {
                reference.withinSection = true;
                reference.sectionPath = path;
            }
            return reference;
        }
#endif

        private void RestoreTilemapScripts(List<Tilemap> tilemaps)
        {
            var components = new Dictionary<LevelSectionSO.TilemapScriptData, MonoBehaviour>();
            // Create every component first so cross-script/tilemap references resolve,
            // including multiple scripts of the same type and RequireComponent pairs.
            for (int i = 0; i < tilemaps.Count; i++)
            {
                var scripts = sectionData.tilemapLayers[i].scripts;
                if (scripts == null) continue; // Sections baked before scripts were stored.
                foreach (var data in scripts)
                {
                    if (data == null || data.componentIndex < 0 || data.componentIndex >= scripts.Count) continue;
                    Type type = Type.GetType(data.typeName ?? "");
                    if (type == null || type.IsAbstract || !typeof(MonoBehaviour).IsAssignableFrom(type))
                    {
                        Debug.LogWarning($"Cannot restore tilemap script '{data.typeName}' on '{tilemaps[i].name}'. The script type is missing or invalid.", this);
                        continue;
                    }
                    var script = ExactComponent(tilemaps[i].gameObject, type, data.componentIndex) as MonoBehaviour;
                    if (script == null)
                    {
                        var added = tilemaps[i].gameObject.AddComponent(type) as MonoBehaviour;
                        if (added == null || ExactComponentIndex(added) != data.componentIndex)
                        {
                            Debug.LogWarning($"Cannot restore {type.Name} at index {data.componentIndex}.", tilemaps[i]);
                            continue;
                        }
                        script = added;
                    }
                    components.Add(data, script);
                }
            }
            foreach (var pair in components)
            {
                var resolved = new Dictionary<int, int>();
                if (pair.Key.references != null)
                    foreach (var reference in pair.Key.references)
                    {
                        var value = ResolveScriptReference(reference, tilemaps);
                        resolved[reference.instanceId] = value != null ? value.GetInstanceID() : 0;
                    }
                // JsonUtility supports nested serialized fields, lists and
                // UnityEvents. Replace editor instance IDs with the
                // newly loaded objects (or persistent asset references) before reading.
                string json = Regex.Replace(pair.Key.json ?? "{}", "\\{\\s*\"instanceID\"\\s*:\\s*(-?\\d+)\\s*\\}", match =>
                {
                    int oldId = int.Parse(match.Groups[1].Value);
                    return resolved.TryGetValue(oldId, out int replacement)
                        ? "{\"instanceID\":" + replacement + "}" : match.Value;
                });
                JsonUtility.FromJsonOverwrite(json, pair.Value);
                pair.Value.enabled = pair.Key.enabled;
            }
        }

        private UnityEngine.Object ResolveScriptReference(LevelSectionSO.TilemapScriptReference reference, List<Tilemap> tilemaps)
        {
            if (reference.asset != null) return reference.asset;
            Transform target = null;
            if (reference.tilemapIndex >= 0 && reference.tilemapIndex < tilemaps.Count)
                target = tilemaps[reference.tilemapIndex].transform;
            else if (!string.IsNullOrEmpty(reference.objectId))
                objectIdLookup.TryGetValue(reference.objectId, out target);
            if (target == null && reference.withinSection)
                target = string.IsNullOrEmpty(reference.sectionPath) ? transform : transform.Find(reference.sectionPath);
            if (target == null) return null;
            if (string.IsNullOrEmpty(reference.componentTypeName)) return target.gameObject;
            Type type = Type.GetType(reference.componentTypeName);
            return type != null ? ExactComponent(target.gameObject, type, reference.componentIndex) : null;
        }

        private static Component ExactComponent(GameObject target, Type type, int index)
        {
            int current = 0;
            foreach (var component in target.GetComponents(type))
                if (component != null && component.GetType() == type && current++ == index) return component;
            return null;
        }

        private static int ExactComponentIndex(Component target)
        {
            int index = 0;
            foreach (var component in target.GetComponents(target.GetType()))
            {
                if (component == target) return index;
                if (component != null && component.GetType() == target.GetType()) index++;
            }
            return 0;
        }
    }
}
