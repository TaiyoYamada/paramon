using UnityEngine;

namespace Paramon
{
public sealed partial class Stage
{
    public static void EndMovePreview()
    {
        var stage = instance;
        stage.frame = null;
        stage.nextFrame = null;
        stage.battleClock = null;
        stage.enemyRelease = -10;
        stage.cameraReady = false;
        for (int side = 0; side < 2; side++)
        {
            stage.lastImpact[side] = -10;
            stage.SetPose(side, "idle", restart: true);
        }
    }

    void AimMovePreview(Vector3 left, Vector3 right, float orbit)
    {
        const float fieldOfView = 36;
        Rect safe = Screen.safeArea;
        float scale = Mathf.Min(safe.width / 1200, safe.height / 850);
        var windowCenter = safe.center + new Vector2(-238, 157.5f) * scale;
        const float width = 641;
        const float height = 365;

        float proximity = 1 - Mathf.Clamp01((Vector3.Distance(left, right) - .9f) / 2);
        var angle = Quaternion.Euler(12 + proximity * 14, orbit, 0);
        Vector3 side = angle * Vector3.right;
        Vector3 up = angle * Vector3.up;
        Vector3 forward = angle * Vector3.forward;
        Vector3 gap = right - left;
        float jump = actors[enemySide].transform.position.y;
        float top = 2.65f + jump - Mathf.SmoothStep(0, .56f, jump / 1.8f);
        float widthOnPlane = Mathf.Abs(Vector3.Dot(gap, side)) + 2.9f;
        float heightOnPlane = Mathf.Abs(Vector3.Dot(gap, up)) + top + .35f;
        float angleScale = 2 * Mathf.Tan(fieldOfView * .5f * Mathf.Deg2Rad);
        float distance = Screen.height / (scale * angleScale) *
                         Mathf.Max(widthOnPlane / width, heightOnPlane / height);
        distance += Mathf.Abs(Vector3.Dot(gap, forward)) * .5f + .65f;

        // 3D背景は画面いっぱいに残し、敵選択の窓に二体の中心を合わせる。
        Vector2 offset = windowCenter - new Vector2(Screen.width, Screen.height) * .5f;
        Vector3 focus = (left + right) * .5f + Vector3.up * ((top - .35f) * .5f);
        focus -= (side * offset.x + up * offset.y) * (distance * angleScale / Screen.height);
        Aim(focus - forward * distance, focus, fieldOfView);
    }
}
}
