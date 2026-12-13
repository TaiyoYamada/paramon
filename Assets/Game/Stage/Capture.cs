using System;
using System.Collections;
using System.IO;
using Unity.Collections;
using Unity.Profiling;
using UnityEngine;

namespace Paramon
{
public sealed class Capture : MonoBehaviour
{
    public static float MotionTime { get; private set; } = -1;
    public static bool Active { get; private set; }
    public static bool Still { get; private set; }
    internal static int FrameLimit { private get; set; } = int.MaxValue;

    BinaryWriter audioOutput;
    bool recordingAudio;
    bool profile;

    void CloseAudio()
    {
        if (recordingAudio)
        {
            AudioRenderer.Stop();
            recordingAudio = false;
        }
        audioOutput?.Dispose();
        audioOutput = null;
    }

    void OnDestroy()
    {
        Application.logMessageReceived -= StopOnException;
        CloseAudio();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void EnableOnRequest()
    {
        var args = Environment.GetCommandLineArgs();
        if (Array.IndexOf(args, "-paramonCapture") >= 0 ||
            Environment.GetEnvironmentVariable("PARAMON_CAPTURE_READY") == "1")
        {
            Active = true;
            bool measure = Array.IndexOf(args, "-paramonProfile") >= 0 ||
                           Environment.GetEnvironmentVariable("PARAMON_CAPTURE_PROFILE") == "1";
            Still = !measure && Array.IndexOf(args, "-paramonFrames") < 0;
            Application.logMessageReceived += StopOnException;
            new GameObject("Capture").AddComponent<Capture>().profile = measure;
        }
    }

    static void StopOnException(string message, string trace, LogType type)
    {
        if (type != LogType.Exception)
            return;
        // Awakeで撮影対象を用意できないときに、背景だけの画像が残るのを防ぐ。
        Application.logMessageReceived -= StopOnException;
        Active = false;
        if (Environment.GetEnvironmentVariable("PARAMON_CAPTURE_READY") == "1")
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "ParamonCapture.ready"),
                              "!" + message);
        else
            Application.Quit(1);
    }

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var args = Environment.GetCommandLineArgs();
        yield return new WaitForSecondsRealtime(2);
        if (profile)
            yield return MeasureFrames();
        // ビルド先で実際に使われた画像の大きさと圧縮方式を、計測終了後に記録する。
        foreach (var texture in Resources.FindObjectsOfTypeAll<Texture2D>())
            if (texture.width >= 1024 || texture.height >= 1024)
                Debug.Log($"Texture {texture.name} {texture.width}x{texture.height} {texture.format} " +
                          $"{texture.wrapModeU}/{texture.wrapModeV}");
        if (Environment.GetEnvironmentVariable("PARAMON_CAPTURE_READY") == "1")
        {
            // 起動直後のシェーダー準備が長くても、描画前の画面を撮らない。
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            if (!Active)
                yield break;
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "ParamonCapture.ready"),
                              Environment.GetEnvironmentVariable("PARAMON_CAPTURE_PAGE"));
            yield break;
        }
        var path = args[Array.IndexOf(args, "-paramonCapture") + 1];
        int count = Array.IndexOf(args, "-paramonFrames");
        if (count >= 0)
        {
            int total = Math.Min(int.Parse(args[count + 1]), FrameLimit);
            Directory.CreateDirectory(path);
            var image = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
            var end = new WaitForEndOfFrame();
            Time.captureFramerate = 60;
            yield return end;
            int channels = 0;
            int exitCode = 1;
            try
            {
                if (Application.platform == RuntimePlatform.OSXPlayer)
                {
                    var config = AudioSettings.GetConfiguration();
                    channels = config.speakerMode.ChannelCount();
                    recordingAudio = AudioRenderer.Start();
                    if (!recordingAudio)
                        throw new InvalidOperationException("AudioRenderer.Start failed.");
                    audioOutput = new BinaryWriter(File.Create(Path.Combine(path, "audio.pcm")));
                    audioOutput.Write(config.sampleRate);
                    audioOutput.Write(channels);
                }
                for (int index = 0; index < total; index++)
                {
                    MotionTime = index / 60f;
                    yield return end;
                    if (recordingAudio)
                    {
                        // 0 サンプルのフレームも処理し、端数を次のフレームに持ち越す。
                        int length = AudioRenderer.GetSampleCountForCaptureFrame() * channels;
                        using var samples = new NativeArray<float>(length, Allocator.Temp);
                        if (!AudioRenderer.Render(samples))
                            throw new InvalidOperationException(
                                $"AudioRenderer.Render failed at frame {index}.");
                        foreach (float sample in samples)
                        {
                            float clamped = Mathf.Clamp(sample, -1f, 1f);
                            short pcm = (short)Mathf.RoundToInt(clamped * (clamped < 0f ? 32768f : 32767f));
                            audioOutput.Write(pcm);
                        }
                    }
                    image.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0, false);
                    File.WriteAllBytes(Path.Combine(path, $"{index:D5}.jpg"), image.EncodeToJPG(97));
                }
                exitCode = 0;
            }
            finally
            {
                CloseAudio();
                Destroy(image);
                Application.Quit(exitCode);
            }
            yield break;
        }
        if (Array.IndexOf(args, "-paramonIcon") >= 0)
        {
            var camera = Camera.main;
            foreach (var surface in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
                if (!surface.GetComponentInParent<ActorModel>())
                    surface.enabled = false;
            camera.transform.position = new Vector3(0, 1.78f, -2.27f);
            camera.transform.LookAt(new Vector3(0, 1.69f, 0));
            camera.fieldOfView = 27;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(255, 132, 31, 255);
            var target = RenderTexture.GetTemporary(1024, 1024, 24);
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            var icon = new Texture2D(1024, 1024, TextureFormat.RGB24, false);
            icon.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0);
            icon.Apply();
            File.WriteAllBytes(path, icon.EncodeToPNG());
            camera.targetTexture = null;
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(target);
            Destroy(icon);
            Application.Quit();
            yield break;
        }
        yield return new WaitForEndOfFrame();
        Texture2D frame = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false);
        frame.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0);
        frame.Apply();
        File.WriteAllBytes(path, frame.EncodeToPNG());
        Destroy(frame);
        Debug.Log(
            $"Frame {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName}, {Time.smoothDeltaTime*1000:F1} ms");
        Application.Quit();
    }

    // 結果を文字列にする処理やPNGの圧縮を計測区間に入れない。
    private static IEnumerator MeasureFrames()
    {
        const int samples = 1200;
        var times = new double[samples];
        var endOfFrame = new WaitForEndOfFrame();
        using var draws = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
        using var triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
        using var heap = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Used Memory");
        long peakDraws = 0, peakTriangles = 0, peakBytes = 0;
        yield return endOfFrame;
        var started = Time.realtimeSinceStartupAsDouble;
        double last = started;
        int collections = GC.CollectionCount(0);
        for (int i = 0; i < samples; i++)
        {
            yield return endOfFrame;
            double now = Time.realtimeSinceStartupAsDouble;
            times[i] = (now - last) * 1000;
            last = now;
            if (draws.Valid)
                peakDraws = Math.Max(draws.LastValue, peakDraws);
            if (triangles.Valid)
                peakTriangles = Math.Max(triangles.LastValue, peakTriangles);
            if (heap.Valid)
                peakBytes = Math.Max(heap.LastValue, peakBytes);
        }
        collections = GC.CollectionCount(0) - collections;
        Array.Sort(times);
        Debug.Log(
            $"Rendering {samples} frames at {Screen.width}x{Screen.height}, {SystemInfo.graphicsDeviceName} " +
            $"fps={samples/(last-started):F2} p50_ms={times[599]:F2} p95_ms={times[1139]:F2} p99_ms={times[1187]:F2} " +
            $"max_draws={(draws.Valid ? peakDraws : -1)} max_triangles={(triangles.Valid ? peakTriangles : -1)} " +
            $"max_gc_bytes={(heap.Valid ? peakBytes : -1)} gc_count={collections}");
    }
}
}
