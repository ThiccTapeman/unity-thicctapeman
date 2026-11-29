using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;

public enum SoundAssetKind
{
    Folder,
    AudioAsset,
    ParameterBasedAudioAsset
}

public enum SoundParameterType
{
    Trigger,
    String,
    Vector2,
    Float,
    Int,
    Bool
}

[Serializable]
public class SoundParameter
{
    public string name;
    public SoundParameterType type;
    public string defaultValue;
    public string currentValue;
}

[Serializable]
public class SoundCurvePoint
{
    public float x;
    public float y;
}

[Serializable]
public class SoundLayer
{
    public string name;
    public bool parameterBased;
    public string blendParameter;
    public float blendAt;
    public float blendTransition;
    public List<int> assetRefs = new List<int>();
    public List<SoundCurvePoint> curve = new List<SoundCurvePoint>();
}

[Serializable]
public class SoundTransitionSettings
{
    public float time;
    public float duration;
    public float fixedTime;
}

[Serializable]
public class SoundAssetEntry
{
    public int id;
    public int parentId;
    public string name;
    public SoundAssetKind kind;
    public string sourcePath;
    public bool previewing;
    public List<SoundParameter> parameters = new List<SoundParameter>();
    public SoundTransitionSettings transition = new SoundTransitionSettings();
    public List<SoundLayer> layers = new List<SoundLayer>();
}

[Serializable]
public abstract class SoundLibraryEntry
{
    [SerializeField] private string id;
    public string name;

    public string Id
    {
        get
        {
            EnsureId();
            return id;
        }
        set => id = value;
    }

    public void EnsureId()
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            id = Guid.NewGuid().ToString("N");
        }
    }

    public void SetId(string value)
    {
        id = value;
    }
}

[Serializable]
public class SoundLibraryFolder : SoundLibraryEntry
{
    [SerializeReference] public List<SoundLibraryEntry> children = new List<SoundLibraryEntry>();
}

[Serializable]
public abstract class SoundDefinition : SoundLibraryEntry
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    public Vector2 pitchRange = Vector2.one;
    public bool loop;
    public AudioMixerGroup mixerGroup;
}

[Serializable]
public class SfxDefinition : SoundDefinition
{
    [Range(0f, 1f)] public float spatialBlend = 1f;
    [Min(0f)] public float minDistance = 1f;
    [Min(0f)] public float maxDistance = 25f;
}

[Serializable]
public class SfxVariant : SoundLibraryEntry
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    public Vector2 pitchRange = Vector2.one;
    [Min(0f)] public float probability = 1f;
}

[Serializable]
public class SfxVariantGroup : SoundLibraryEntry
{
    [SerializeReference] public List<SfxVariant> variants = new List<SfxVariant>();
    [Range(0f, 1f)] public float volume = 1f;
    public Vector2 pitchRange = Vector2.one;
    public bool loop;
    [Range(0f, 1f)] public float spatialBlend = 1f;
    [Min(0f)] public float minDistance = 1f;
    [Min(0f)] public float maxDistance = 25f;
    public AudioMixerGroup mixerGroup;
}

[Serializable]
public class MusicDefinition : SoundDefinition
{
    public AudioClip introClip;
    public AudioClip loopClip;
}

[Serializable]
public abstract class NarrationPlayable : SoundLibraryEntry
{
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
    [Min(0f)] public float waitBeforeStart = 0f;
}

[Serializable]
public class NarrationClip : NarrationPlayable
{
}

[Serializable]
public class NarrationVariant : NarrationPlayable
{
    [Min(0f)] public float probability = 1f;
}

[Serializable]
public class NarrationVariantGroup : SoundLibraryEntry
{
    [SerializeReference] public List<NarrationVariant> variants = new List<NarrationVariant>();
}

[Serializable]
public class NarrationGroup : SoundLibraryEntry
{
    [SerializeReference] public List<SoundLibraryEntry> entries = new List<SoundLibraryEntry>();
    [Range(0f, 1f)] public float volume = 1f;
    public Vector2 pitchRange = Vector2.one;
    [Range(0f, 1f)] public float spatialBlend = 0f;
    [Min(0f)] public float minDistance = 1f;
    [Min(0f)] public float maxDistance = 25f;
    public AudioMixerGroup mixerGroup;
}

[CreateAssetMenu(menuName = "Audio/Sound Library", fileName = "SoundLibrary")]
public class SoundLibrary : ScriptableObject
{
    [Header("Legacy/Runtime Entries")]
    [SerializeReference] public List<SoundLibraryEntry> entries = new List<SoundLibraryEntry>();

    [Header("External Sync Model")]
    public int rootId;
    public int selectedId;
    public List<SoundAssetEntry> assets = new List<SoundAssetEntry>();

    private readonly Dictionary<string, SoundLibraryEntry> _entryByName = new Dictionary<string, SoundLibraryEntry>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SfxDefinition> _sfxByName = new Dictionary<string, SfxDefinition>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, SfxVariantGroup> _sfxGroupByName = new Dictionary<string, SfxVariantGroup>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, MusicDefinition> _musicByName = new Dictionary<string, MusicDefinition>(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, NarrationGroup> _narrationGroupByName = new Dictionary<string, NarrationGroup>(StringComparer.OrdinalIgnoreCase);

    public void BuildLookup() => RebuildLookup();

    public void RebuildLookup()
    {
        _entryByName.Clear();
        _sfxByName.Clear();
        _sfxGroupByName.Clear();
        _musicByName.Clear();
        _narrationGroupByName.Clear();

        if (entries == null) return;
        for (int i = 0; i < entries.Count; i++)
        {
            RegisterRecursive(entries[i], string.Empty);
        }
    }

    public SoundLibraryEntry GetEntry(string entryName)
    {
        if (string.IsNullOrWhiteSpace(entryName)) return null;
        if (_entryByName.Count == 0) RebuildLookup();
        return _entryByName.TryGetValue(entryName, out var entry) ? entry : null;
    }

    public SfxDefinition GetSfx(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        if (_sfxByName.Count == 0) RebuildLookup();
        return _sfxByName.TryGetValue(name, out var entry) ? entry : null;
    }

    public SfxVariantGroup GetSfxVariantGroup(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        if (_sfxGroupByName.Count == 0) RebuildLookup();
        return _sfxGroupByName.TryGetValue(name, out var entry) ? entry : null;
    }

    public MusicDefinition GetMusic(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        if (_musicByName.Count == 0) RebuildLookup();
        return _musicByName.TryGetValue(name, out var entry) ? entry : null;
    }

    public NarrationGroup GetNarrationGroup(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return null;
        if (_narrationGroupByName.Count == 0) RebuildLookup();
        return _narrationGroupByName.TryGetValue(name, out var entry) ? entry : null;
    }

    public bool TryGetSfxVariantByPath(string path, out SfxVariantGroup group, out SfxVariant variant)
    {
        group = null;
        variant = null;
        if (string.IsNullOrWhiteSpace(path)) return false;

        if (entries == null) return false;
        for (int i = 0; i < entries.Count; i++)
        {
            if (TryGetSfxVariantByPathRecursive(entries[i], string.Empty, path, out group, out variant))
            {
                return true;
            }
        }

        return false;
    }

    public bool TryGetNarrationEntryByPath(string path, out NarrationGroup group, out NarrationPlayable playable)
    {
        group = null;
        playable = null;
        if (string.IsNullOrWhiteSpace(path)) return false;

        if (entries == null) return false;
        for (int i = 0; i < entries.Count; i++)
        {
            if (TryGetNarrationByPathRecursive(entries[i], null, string.Empty, path, out group, out playable))
            {
                return true;
            }
        }

        return false;
    }

    public void ApplySync(SoundLibrarySyncDto sync)
    {
        if (sync == null) return;

        rootId = sync.rootId;
        selectedId = sync.selectedId;
        assets.Clear();

        if (sync.assets != null)
        {
            for (int i = 0; i < sync.assets.Length; i++)
            {
                var src = sync.assets[i];
                var dst = new SoundAssetEntry
                {
                    id = src.id,
                    parentId = src.parentId,
                    name = src.name,
                    kind = ParseKind(src.kind),
                    sourcePath = src.sourcePath,
                    previewing = src.previewing
                };

                if (src.transition != null)
                {
                    dst.transition.time = src.transition.time;
                    dst.transition.duration = src.transition.duration;
                    dst.transition.fixedTime = src.transition.fixedTime;
                }

                if (src.parameters != null)
                {
                    for (int p = 0; p < src.parameters.Length; p++)
                    {
                        var sp = src.parameters[p];
                        dst.parameters.Add(new SoundParameter
                        {
                            name = sp.name,
                            type = ParseParameterType(sp.type),
                            defaultValue = sp.@default,
                            currentValue = sp.current
                        });
                    }
                }

                if (src.layers != null)
                {
                    for (int l = 0; l < src.layers.Length; l++)
                    {
                        var sl = src.layers[l];
                        var layer = new SoundLayer
                        {
                            name = sl.name,
                            parameterBased = sl.parameterBased,
                            blendParameter = sl.blendParameter,
                            blendAt = sl.blendAt,
                            blendTransition = sl.blendTransition
                        };

                        if (sl.assetRefs != null)
                        {
                            layer.assetRefs.AddRange(sl.assetRefs);
                        }

                        if (sl.curve != null)
                        {
                            for (int c = 0; c < sl.curve.Length; c++)
                            {
                                layer.curve.Add(new SoundCurvePoint { x = sl.curve[c].x, y = sl.curve[c].y });
                            }
                        }

                        dst.layers.Add(layer);
                    }
                }

                assets.Add(dst);
            }
        }

        BuildCompatibilityEntriesFromAssets();
        RebuildLookup();
    }

    private void BuildCompatibilityEntriesFromAssets()
    {
        if (assets == null || assets.Count == 0) return;

        if (entries == null) entries = new List<SoundLibraryEntry>();
        var importedFolder = EnsureRootFolder("WS Imported");

        for (int i = 0; i < assets.Count; i++)
        {
            var a = assets[i];
            if (a == null || string.IsNullOrWhiteSpace(a.name)) continue;

            if (a.kind == SoundAssetKind.AudioAsset)
            {
                if (!ContainsName(importedFolder.children, a.name))
                {
                    importedFolder.children.Add(new SfxDefinition
                    {
                        name = a.name,
                        clip = null,
                        volume = 1f,
                        pitchRange = Vector2.one,
                        loop = false
                    });
                }
            }
            else if (a.kind == SoundAssetKind.ParameterBasedAudioAsset)
            {
                if (!ContainsName(importedFolder.children, a.name))
                {
                    importedFolder.children.Add(new MusicDefinition
                    {
                        name = a.name,
                        clip = null,
                        volume = 1f,
                        pitchRange = Vector2.one,
                        loop = true
                    });
                }
            }
        }
    }

    private SoundLibraryFolder EnsureRootFolder(string folderName)
    {
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i] is SoundLibraryFolder folder && string.Equals(folder.name, folderName, StringComparison.OrdinalIgnoreCase))
            {
                return folder;
            }
        }

        var created = new SoundLibraryFolder { name = folderName, children = new List<SoundLibraryEntry>() };
        entries.Add(created);
        return created;
    }

    private static bool ContainsName(List<SoundLibraryEntry> list, string name)
    {
        if (list == null) return false;
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] != null && string.Equals(list[i].name, name, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    private void RegisterRecursive(SoundLibraryEntry entry, string parentPath)
    {
        if (entry == null) return;

        string safeName = string.IsNullOrWhiteSpace(entry.name) ? "Unnamed" : entry.name.Trim();
        string path = string.IsNullOrEmpty(parentPath) ? safeName : $"{parentPath}/{safeName}";

        Register(entry, safeName);
        Register(entry, path);

        if (entry is SoundLibraryFolder folder && folder.children != null)
        {
            for (int i = 0; i < folder.children.Count; i++)
            {
                RegisterRecursive(folder.children[i], path);
            }
            return;
        }

        if (entry is SfxVariantGroup sfxGroup && sfxGroup.variants != null)
        {
            for (int i = 0; i < sfxGroup.variants.Count; i++)
            {
                RegisterRecursive(sfxGroup.variants[i], path);
            }
            return;
        }

        if (entry is NarrationGroup narrationGroup && narrationGroup.entries != null)
        {
            for (int i = 0; i < narrationGroup.entries.Count; i++)
            {
                RegisterRecursive(narrationGroup.entries[i], path);
            }
            return;
        }

        if (entry is NarrationVariantGroup narrationVariantGroup && narrationVariantGroup.variants != null)
        {
            for (int i = 0; i < narrationVariantGroup.variants.Count; i++)
            {
                RegisterRecursive(narrationVariantGroup.variants[i], path);
            }
        }
    }

    private void Register(SoundLibraryEntry entry, string key)
    {
        if (string.IsNullOrWhiteSpace(key) || entry == null) return;

        if (!_entryByName.ContainsKey(key)) _entryByName.Add(key, entry);

        if (entry is SfxDefinition sfx && !_sfxByName.ContainsKey(key)) _sfxByName.Add(key, sfx);
        if (entry is SfxVariantGroup sfxGroup && !_sfxGroupByName.ContainsKey(key)) _sfxGroupByName.Add(key, sfxGroup);
        if (entry is MusicDefinition music && !_musicByName.ContainsKey(key)) _musicByName.Add(key, music);
        if (entry is NarrationGroup narrationGroup && !_narrationGroupByName.ContainsKey(key)) _narrationGroupByName.Add(key, narrationGroup);
    }

    private static bool TryGetSfxVariantByPathRecursive(SoundLibraryEntry entry, string parentPath, string wantedPath, out SfxVariantGroup group, out SfxVariant variant)
    {
        group = null;
        variant = null;
        if (entry == null) return false;

        string safeName = string.IsNullOrWhiteSpace(entry.name) ? "Unnamed" : entry.name.Trim();
        string path = string.IsNullOrEmpty(parentPath) ? safeName : $"{parentPath}/{safeName}";

        if (entry is SfxVariantGroup variantGroup)
        {
            if (variantGroup.variants != null)
            {
                for (int i = 0; i < variantGroup.variants.Count; i++)
                {
                    var v = variantGroup.variants[i];
                    if (v == null) continue;
                    string vName = string.IsNullOrWhiteSpace(v.name) ? $"Variant{i}" : v.name.Trim();
                    string vPath = $"{path}/{vName}";
                    if (string.Equals(vPath, wantedPath, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(vName, wantedPath, StringComparison.OrdinalIgnoreCase))
                    {
                        group = variantGroup;
                        variant = v;
                        return true;
                    }
                }
            }
        }

        if (entry is SoundLibraryFolder folder && folder.children != null)
        {
            for (int i = 0; i < folder.children.Count; i++)
            {
                if (TryGetSfxVariantByPathRecursive(folder.children[i], path, wantedPath, out group, out variant)) return true;
            }
        }

        return false;
    }

    private static bool TryGetNarrationByPathRecursive(SoundLibraryEntry entry, NarrationGroup currentGroup, string parentPath, string wantedPath, out NarrationGroup group, out NarrationPlayable playable)
    {
        group = null;
        playable = null;
        if (entry == null) return false;

        string safeName = string.IsNullOrWhiteSpace(entry.name) ? "Unnamed" : entry.name.Trim();
        string path = string.IsNullOrEmpty(parentPath) ? safeName : $"{parentPath}/{safeName}";

        if (entry is NarrationGroup narrationGroup)
        {
            currentGroup = narrationGroup;
            if (narrationGroup.entries != null)
            {
                for (int i = 0; i < narrationGroup.entries.Count; i++)
                {
                    if (TryGetNarrationByPathRecursive(narrationGroup.entries[i], currentGroup, path, wantedPath, out group, out playable)) return true;
                }
            }
            return false;
        }

        if (entry is NarrationPlayable p)
        {
            if (string.Equals(path, wantedPath, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(p.name, wantedPath, StringComparison.OrdinalIgnoreCase))
            {
                group = currentGroup;
                playable = p;
                return true;
            }
        }

        if (entry is NarrationVariantGroup variantGroup && variantGroup.variants != null)
        {
            for (int i = 0; i < variantGroup.variants.Count; i++)
            {
                if (TryGetNarrationByPathRecursive(variantGroup.variants[i], currentGroup, path, wantedPath, out group, out playable)) return true;
            }
        }

        if (entry is SoundLibraryFolder folder && folder.children != null)
        {
            for (int i = 0; i < folder.children.Count; i++)
            {
                if (TryGetNarrationByPathRecursive(folder.children[i], currentGroup, path, wantedPath, out group, out playable)) return true;
            }
        }

        return false;
    }

    private static SoundAssetKind ParseKind(string kind)
    {
        if (string.Equals(kind, "Folder", StringComparison.OrdinalIgnoreCase)) return SoundAssetKind.Folder;
        if (string.Equals(kind, "AudioAsset", StringComparison.OrdinalIgnoreCase)) return SoundAssetKind.AudioAsset;
        return SoundAssetKind.ParameterBasedAudioAsset;
    }

    private static SoundParameterType ParseParameterType(string type)
    {
        if (string.Equals(type, "Trigger", StringComparison.OrdinalIgnoreCase)) return SoundParameterType.Trigger;
        if (string.Equals(type, "String", StringComparison.OrdinalIgnoreCase)) return SoundParameterType.String;
        if (string.Equals(type, "Vector2", StringComparison.OrdinalIgnoreCase)) return SoundParameterType.Vector2;
        if (string.Equals(type, "Float", StringComparison.OrdinalIgnoreCase)) return SoundParameterType.Float;
        if (string.Equals(type, "Int", StringComparison.OrdinalIgnoreCase)) return SoundParameterType.Int;
        return SoundParameterType.Bool;
    }
}

