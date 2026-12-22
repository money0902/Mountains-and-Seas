using UnityEngine;

namespace Shanhai
{
    /// <summary>
    /// 星露谷式跟随相机：镜头跟着目标走，但视野永远不超出地图边界（bounds）。
    /// 到达边界后，对应方向停止移动，另一个方向继续跟随目标。
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraFollow2D : MonoBehaviour
    {
        [Header("跟随目标（一般是 Player）")]
        public Transform target;

        [Header("相机能看到的范围（= 地图边界）")]
        public Vector2 boundsMin = new Vector2(-30f, -17f);
        public Vector2 boundsMax = new Vector2(30f, 17f);

        [Tooltip("跟随平滑程度，0 = 立即跟随（像素风推荐 0 或很小）")]
        public float smooth = 0f;

        [Tooltip("镜头相对目标的偏移，例如 (0, 0.5) 稍微往前看一点")]
        public Vector2 offset = Vector2.zero;

        Camera cam;
        float shakeAmp, shakeDur, shakeTime;

        /// <summary>镜头震动（只有画面晃动，不会推动小人）。amplitude 单位是世界格，duration 秒。</summary>
        public void Shake(float amplitude, float duration)
        {
            float remain = shakeDur > 0f ? shakeAmp * Mathf.Clamp01(1f - shakeTime / shakeDur) : 0f;
            if (amplitude < remain) return;
            shakeAmp = amplitude;
            shakeDur = Mathf.Max(0.01f, duration);
            shakeTime = 0f;
        }

        public float OrthoSize
        {
            get { if (cam == null) cam = GetComponent<Camera>(); return cam.orthographicSize; }
        }

        public Vector3 ClampPosition(Vector3 targetPos)
        {
            if (cam == null) cam = GetComponent<Camera>();
            float halfH = cam.orthographicSize;
            float halfW = halfH * cam.aspect;
            float minX = boundsMin.x, maxX = boundsMax.x, minY = boundsMin.y, maxY = boundsMax.y;
            float x, y;

            if (maxX - minX <= halfW * 2f) x = (minX + maxX) * 0.5f;
            else x = Mathf.Clamp(targetPos.x + offset.x, minX + halfW, maxX - halfW);

            if (maxY - minY <= halfH * 2f) y = (minY + maxY) * 0.5f;
            else y = Mathf.Clamp(targetPos.y + offset.y, minY + halfH, maxY - halfH);

            return new Vector3(x, y, -10f);
        }

        /// <summary>立刻把镜头对准目标（切场景后调用，避免镜头从旧位置飞过来）。</summary>
        public void Snap()
        {
            shakeTime = shakeDur;
            if (target == null) return;
            transform.position = ClampPosition(target.position);
        }

        public void SetBounds(Vector2 min, Vector2 max)
        {
            boundsMin = min;
            boundsMax = max;
        }

        /// <summary>切换室内 / 室外视野大小（室外 6，室内约 4）。</summary>
        public void SetOrthoSize(float size)
        {
            if (cam == null) cam = GetComponent<Camera>();
            cam.orthographicSize = Mathf.Max(1f, size);
        }

        void LateUpdate()
        {
            if (target == null) return;
            Vector3 desired = ClampPosition(target.position);
            Vector3 pos = desired;
            if (smooth > 0f)
            {
                float k = 1f - Mathf.Exp(-smooth * Time.deltaTime);
                Vector3 cur = transform.position;
                cur = Vector3.Lerp(new Vector3(cur.x, cur.y, -10f), desired, k);
                pos = new Vector3(cur.x, cur.y, -10f);
            }
            if (shakeTime < shakeDur)
            {
                shakeTime += Time.deltaTime;
                float k = 1f - Mathf.Clamp01(shakeTime / shakeDur);
                Vector2 off = Random.insideUnitCircle * (shakeAmp * k);
                pos.x += off.x;
                pos.y += off.y;
            }
            transform.position = pos;
        }
    }
}
