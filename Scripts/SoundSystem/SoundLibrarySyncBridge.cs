using System;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

public class SoundLibrarySyncBridge : MonoBehaviour
{
    [Header("Data")]
    [SerializeField] private SoundLibrary soundLibrary;
    [SerializeField] private string syncFilePath = @"E:\ThiccTapeman\Programmering\C++\SoundEditorWindow\SoundLibrarySO.sync.json";
    [SerializeField] private bool autoRebuildLookup = true;

    [Header("WebSocket")]
    [SerializeField] private bool connectOnStart = true;
    [SerializeField] private string wsUrl = "ws://127.0.0.1:8765";

    private ClientWebSocket _ws;
    private CancellationTokenSource _cts;

    private async void Start()
    {
        LoadFromDisk();

        if (connectOnStart)
        {
            await ConnectWebSocket();
        }
    }

    private async void OnDestroy()
    {
        await DisconnectWebSocket();
    }

    public void LoadFromDisk()
    {
        if (soundLibrary == null) return;

        var resolved = ResolveSyncPath();
        if (!File.Exists(resolved)) return;

        var json = File.ReadAllText(resolved);
        var dto = JsonUtility.FromJson<SoundLibrarySyncDto>(json);
        if (dto == null || dto.assets == null) return;

        soundLibrary.ApplySync(dto);
        if (autoRebuildLookup)
        {
            soundLibrary.BuildLookup();
        }

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(soundLibrary);
#endif
    }

    public void SaveToDisk()
    {
        if (soundLibrary == null) return;
        var resolved = ResolveSyncPath();
        var dto = BuildDtoFromLibrary(soundLibrary);
        var json = JsonUtility.ToJson(dto, true);

        var dir = Path.GetDirectoryName(resolved);
        if (!string.IsNullOrWhiteSpace(dir) && !Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }

        File.WriteAllText(resolved, json);
    }

    public async Task ConnectWebSocket()
    {
        if (_ws != null && _ws.State == WebSocketState.Open) return;

        _cts = new CancellationTokenSource();
        _ws = new ClientWebSocket();
        await _ws.ConnectAsync(new Uri(wsUrl), _cts.Token);
        _ = ReceiveLoop(_cts.Token);
    }

    public async Task DisconnectWebSocket()
    {
        if (_ws == null) return;

        try
        {
            if (_ws.State == WebSocketState.Open)
            {
                await _ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None);
            }
        }
        catch
        {
            // ignored
        }

        _cts?.Cancel();
        _ws.Dispose();
        _ws = null;
    }

    public async void SendSelectAsset(int id) => await SendText($"select:{id}");
    public async void SendPreviewStart(int id) => await SendText($"preview:start:{id}");
    public async void SendPreviewStop(int id) => await SendText($"preview:stop:{id}");
    public async void SendSetParameter(int id, string paramName, string value) => await SendText($"setparam:{id}:{paramName}:{value}");

    private async Task SendText(string text)
    {
        if (_ws == null || _ws.State != WebSocketState.Open) return;
        var bytes = Encoding.UTF8.GetBytes(text);
        await _ws.SendAsync(new ArraySegment<byte>(bytes), WebSocketMessageType.Text, true, CancellationToken.None);
    }

    private async Task ReceiveLoop(CancellationToken token)
    {
        var buffer = new byte[8192];

        while (!token.IsCancellationRequested && _ws != null && _ws.State == WebSocketState.Open)
        {
            WebSocketReceiveResult result;
            var ms = new MemoryStream();

            do
            {
                result = await _ws.ReceiveAsync(new ArraySegment<byte>(buffer), token);
                if (result.MessageType == WebSocketMessageType.Close) return;
                ms.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            var msg = Encoding.UTF8.GetString(ms.ToArray());
            ms.Dispose();
            if (msg.Contains("\"event\":\"hierarchy\"") ||
                msg.Contains("\"event\":\"selection\"") ||
                msg.Contains("\"event\":\"parameter\"") ||
                msg.Contains("\"event\":\"preview\""))
            {
                LoadFromDisk();
            }
        }
    }

    private string ResolveSyncPath()
    {
        if (string.IsNullOrWhiteSpace(syncFilePath))
        {
            return Path.Combine(Application.dataPath, "..", "SoundLibrarySO.sync.json");
        }

        if (Path.IsPathRooted(syncFilePath))
        {
            return syncFilePath;
        }

        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", syncFilePath));
    }

    private static SoundLibrarySyncDto BuildDtoFromLibrary(SoundLibrary library)
    {
        var dto = new SoundLibrarySyncDto
        {
            schema = "SoundLibrarySO.sync.v1",
            rootId = library.rootId,
            selectedId = library.selectedId,
            assets = new SoundAssetDto[library.assets.Count]
        };

        for (int i = 0; i < library.assets.Count; i++)
        {
            var src = library.assets[i];
            var dst = new SoundAssetDto
            {
                id = src.id,
                parentId = src.parentId,
                name = src.name,
                kind = src.kind.ToString(),
                sourcePath = src.sourcePath,
                previewing = src.previewing,
                transition = new SoundTransitionDto
                {
                    time = src.transition.time,
                    duration = src.transition.duration,
                    fixedTime = src.transition.fixedTime
                }
            };

            dst.parameters = new SoundParameterDto[src.parameters.Count];
            for (int p = 0; p < src.parameters.Count; p++)
            {
                var sp = src.parameters[p];
                dst.parameters[p] = new SoundParameterDto
                {
                    name = sp.name,
                    type = sp.type.ToString(),
                    @default = sp.defaultValue,
                    current = sp.currentValue
                };
            }

            dst.layers = new SoundLayerDto[src.layers.Count];
            for (int l = 0; l < src.layers.Count; l++)
            {
                var sl = src.layers[l];
                var ldst = new SoundLayerDto
                {
                    name = sl.name,
                    parameterBased = sl.parameterBased,
                    blendParameter = sl.blendParameter,
                    blendAt = sl.blendAt,
                    blendTransition = sl.blendTransition,
                    assetRefs = sl.assetRefs.ToArray(),
                    curve = new SoundCurvePointDto[sl.curve.Count]
                };

                for (int c = 0; c < sl.curve.Count; c++)
                {
                    ldst.curve[c] = new SoundCurvePointDto { x = sl.curve[c].x, y = sl.curve[c].y };
                }

                dst.layers[l] = ldst;
            }

            dto.assets[i] = dst;
        }

        return dto;
    }
}

