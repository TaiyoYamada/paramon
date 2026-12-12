using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace Paramon
{
public sealed class Capture : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod]
    static void EnableOnRequest()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-paramonCapture") >= 0 ||
            Environment.GetEnvironmentVariable("PARAMON_CAPTURE_READY") == "1")
            new GameObject("Capture").AddComponent<Capture>();
    }

    IEnumerator Start()
    {
        Application.runInBackground = true;
        var args = Environment.GetCommandLineArgs();
        yield return new WaitForSecondsRealtime(2);
        if (Environment.GetEnvironmentVariable("PARAMON_CAPTURE_READY") == "1")
        {
            // 起動直後のシェーダー準備が長くても、描画前の画面を撮らない。
            yield return new WaitForEndOfFrame();
            yield return new WaitForEndOfFrame();
            File.WriteAllText(Path.Combine(Application.persistentDataPath, "ParamonCapture.ready"),
                              Environment.GetEnvironmentVariable("PARAMON_CAPTURE_PAGE"));
            yield break;
        }
        var path = args[Array.IndexOf(args, "-paramonCapture") + 1];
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
}
}
