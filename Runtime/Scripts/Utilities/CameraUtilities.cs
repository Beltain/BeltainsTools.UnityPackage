using System.Collections.Generic;
using UnityEngine;

namespace BeltainsTools.Utilities
{
    public static class CameraUtilities
    {
        public static void SetAspectRatio(Camera camera, float targetAspect)
        {
            float windowAspect = (float)Screen.width / (float)Screen.height;
            float scaleHeight = windowAspect / targetAspect;
            float scaleWidth = 1.0f / scaleHeight;

            Rect rect = camera.rect;

            if (scaleHeight < 1.0f)
            {
                rect.width = 1.0f;
                rect.height = scaleHeight;
                rect.x = 0f;
                rect.y = (1.0f - scaleHeight) / 2.0f;
            }
            else
            {
                rect.height = 1.0f;
                rect.width = scaleWidth;
                rect.x = (1.0f - scaleWidth) / 2.0f;
                rect.y = 0f;
            }

            camera.rect = rect;
        }

        public static void SetResolution(Camera camera, float width, float height)
        {
            Rect rect = camera.rect;

            rect.height = height / Screen.height;
            rect.width = width / Screen.width;
            rect.x = (1.0f - rect.width) / 2f;
            rect.y = (1.0f - rect.height) / 2f;

            camera.rect = rect;
        }

        public static void CaptureScreenshot(Camera cam, System.Action<Sprite> onCapturedCallback)
        {
            ScreenshotCapturer.CaptureScreenshotWithCamera(cam, onCapturedCallback);
        }

        public static void CaptureScreenshot(Camera cam, System.Action<Texture2D> onCapturedCallback)
        {
            ScreenshotCapturer.CaptureScreenshotWithCamera(cam, onCapturedCallback);
        }

        public static float GetDistanceFromCameraPlane(Camera cam, Transform transform) => GetDistanceFromCameraPlane(cam, transform.position);
        public static float GetDistanceFromCameraPlane(Camera cam, Vector3 worldPos)
        {
            Plane cameraPlane = new Plane();
            cameraPlane.SetNormalAndPosition(cam.transform.forward, cam.transform.position);
            return cameraPlane.GetDistanceToPoint(worldPos);
        }

        /// <summary>Get the screen bounds for a given target and all its children using each renderer object's bounds. This is a cheaper but less accurate version of <see cref="GetScreenBoundsForTargetMeshes"/></summary>
        public static UnityEngine.Bounds GetScreenBoundsForTargetWorldBounds<T>(Camera cam, T target) where T : Component
        {
            UnityEngine.Bounds target3DBounds = target.GetRendererBoundsAcrossChildren();

            if (target3DBounds == default)
                return default;

            UnityEngine.Bounds resultBounds = new UnityEngine.Bounds();
            GetScreenBoundsForWorldBounds(cam, target3DBounds, ref resultBounds);

            return resultBounds;
        }

        public static UnityEngine.Bounds GetScreenBoundsForWorldBounds(Camera cam, UnityEngine.Bounds worldObjectBounds)
        {
            UnityEngine.Bounds outBounds = new UnityEngine.Bounds();
            GetScreenBoundsForWorldBounds(cam, worldObjectBounds, ref outBounds);
            return outBounds;
        }

        public static void GetScreenBoundsForWorldBounds(Camera cam, UnityEngine.Bounds worldObjectBounds, ref UnityEngine.Bounds outBounds)
        {
            Vector3 c = worldObjectBounds.center;
            Vector3 e = worldObjectBounds.extents;

            // NB: a plain loop over the 8 corners rather than LINQ, so it doesn't allocate and only projects each corner once
            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? c.x + e.x : c.x - e.x,
                    (i & 2) == 0 ? c.y + e.y : c.y - e.y,
                    (i & 4) == 0 ? c.z + e.z : c.z - e.z);
                Vector2 screenCorner = cam.WorldToScreenPoint(corner);
                min = Vector2.Min(min, screenCorner);
                max = Vector2.Max(max, screenCorner);
            }

            outBounds.SetMinMax(min, max);
        }

        /// <summary>Like <see cref="GetScreenBoundsForWorldBounds(Camera, UnityEngine.Bounds, ref UnityEngine.Bounds)"/>, but only the part that's on <paramref name="cam"/>'s screen</summary>
        /// <returns>False if none of it's on screen</returns>
        /// <remarks>NB: if any corner is behind a perspective camera, the whole screen is used. Those corners can't be projected, they land mirrored or far off screen</remarks>
        public static bool TryGetOnScreenBoundsForWorldBounds(Camera cam, UnityEngine.Bounds worldObjectBounds, ref UnityEngine.Bounds outBounds)
        {
            Rect screen = cam.pixelRect;
            Vector3 c = worldObjectBounds.center;
            Vector3 e = worldObjectBounds.extents;

            Vector2 min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            Vector2 max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = new Vector3(
                    (i & 1) == 0 ? c.x + e.x : c.x - e.x,
                    (i & 2) == 0 ? c.y + e.y : c.y - e.y,
                    (i & 4) == 0 ? c.z + e.z : c.z - e.z);
                Vector3 screenCorner = cam.WorldToScreenPoint(corner);
                if (!cam.orthographic && screenCorner.z < cam.nearClipPlane)
                {
                    outBounds.SetMinMax(screen.min, screen.max);
                    return true;
                }
                min = Vector2.Min(min, screenCorner);
                max = Vector2.Max(max, screenCorner);
            }

            min = Vector2.Max(min, screen.min);
            max = Vector2.Min(max, screen.max);
            if (min.x > max.x || min.y > max.y)
                return false;

            outBounds.SetMinMax(min, max);
            return true;
        }

        /// <summary>Get the screen bounds for a given target and all its children using each object's meshes. This is a costlier but more accurate version of <see cref="GetScreenBoundsForTargetWorldBounds"/></summary>
        public static UnityEngine.Bounds GetScreenBoundsForTargetMeshes<T>(Camera cam, T target) where T : Component
        {
            MeshFilter[] targetMeshfilters = target.GetComponentsInChildren<MeshFilter>();

            Bounds iBounds = default;
            Bounds resultScreenBounds = default;
            foreach (MeshFilter meshFilter in targetMeshfilters)
            {
                GetScreenBoundsForMeshFilter(cam, meshFilter, ref iBounds);
                if (resultScreenBounds == default)
                {
                    resultScreenBounds = iBounds;
                    continue;
                }
                resultScreenBounds.Encapsulate(iBounds);
            }
            return resultScreenBounds;
        }

        public static UnityEngine.Bounds GetScreenBoundsForMeshFilter(Camera cam, MeshFilter meshFilter)
        {
            UnityEngine.Bounds outBounds = new UnityEngine.Bounds();
            GetScreenBoundsForMeshFilter(cam, meshFilter, ref outBounds);
            return outBounds;
        }

        public static void GetScreenBoundsForMeshFilter(Camera cam, MeshFilter meshFilter, ref UnityEngine.Bounds outBounds)
        {
            outBounds = default;
            d.Assert(meshFilter != null && meshFilter.sharedMesh != null, "Trying to get screen bounds from an invalid mesh filter! Please cleanse your data before trying to use GetScreenBoundsForMeshFilter!");

            Mesh mesh = meshFilter.sharedMesh;
            Vector3[] vertices = mesh.vertices;
            Vector2 minScreenPoint = Vector2.positiveInfinity;
            Vector2 maxScreenPoint = Vector2.negativeInfinity;

            foreach (Vector3 vertex in vertices)
            {
                Vector3 worldPosVertex = meshFilter.transform.TransformPoint(vertex);
                Vector3 worldVertOnScreen = cam.WorldToScreenPoint(worldPosVertex);
                minScreenPoint = Vector2.Min(minScreenPoint, worldVertOnScreen.ToVector2XY());
                maxScreenPoint = Vector2.Max(maxScreenPoint, worldVertOnScreen.ToVector2XY());
            }

            outBounds.max = maxScreenPoint;
            outBounds.min = minScreenPoint;
        }
    }
}
