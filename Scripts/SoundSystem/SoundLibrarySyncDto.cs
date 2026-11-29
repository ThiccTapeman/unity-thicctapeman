using System;

[Serializable]
public class SoundLibrarySyncDto
{
    public string schema;
    public int rootId;
    public int selectedId;
    public SoundAssetDto[] assets;
}

[Serializable]
public class SoundAssetDto
{
    public int id;
    public int parentId;
    public string name;
    public string kind;
    public string sourcePath;
    public bool previewing;
    public SoundParameterDto[] parameters;
    public SoundTransitionDto transition;
    public SoundLayerDto[] layers;
}

[Serializable]
public class SoundParameterDto
{
    public string name;
    public string type;
    public string @default;
    public string current;
}

[Serializable]
public class SoundTransitionDto
{
    public float time;
    public float duration;
    public float fixedTime;
}

[Serializable]
public class SoundLayerDto
{
    public string name;
    public bool parameterBased;
    public string blendParameter;
    public float blendAt;
    public float blendTransition;
    public int[] assetRefs;
    public SoundCurvePointDto[] curve;
}

[Serializable]
public class SoundCurvePointDto
{
    public float x;
    public float y;
}
