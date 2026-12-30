using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Splines;

/// <summary>
/// Shared helpers for finding the active BTD8 track spline, sampling it, and
/// intersecting horizontal tower rays with it.
/// </summary>
public static class BTD8SplineUtility
{
    private static SplineContainer cachedUsableSpline;

    public static bool IsUsable(SplineContainer container)
    {
        return container != null
            && container.gameObject.activeInHierarchy
            && container.Splines != null
            && container.Splines.Count > 0
            && container.Splines[0] != null
            && container.Splines[0].Count > 1;
    }

    /// <summary>
    /// Finds the SplineContainer that actually contains the track. The BTD8 scene
    /// has an empty SplineContainer object in addition to the real spline, so we
    /// pick the active container with the most knots.
    /// </summary>
    public static SplineContainer FindUsableSpline()
    {
        if (cachedUsableSpline != null && IsUsable(cachedUsableSpline))
        {
            return cachedUsableSpline;
        }

        cachedUsableSpline = null;
        int bestKnots = 0;
        SplineContainer[] containers = Object.FindObjectsByType<SplineContainer>(FindObjectsSortMode.None);
        for (int i = 0; i < containers.Length; i++)
        {
            SplineContainer container = containers[i];
            if (!IsUsable(container))
            {
                continue;
            }

            int knotCount = container.Splines[0].Count;
            if (knotCount > bestKnots)
            {
                bestKnots = knotCount;
                cachedUsableSpline = container;
            }
        }
        return cachedUsableSpline;
    }

    public static void SampleSpline(SplineContainer container, int sampleCount, List<Vector3> results)
    {
        if (results == null)
        {
            return;
        }
        results.Clear();
        if (!IsUsable(container) || sampleCount < 2)
        {
            return;
        }

        int count = Mathf.Max(2, sampleCount);
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / (count - 1);
            results.Add(container.EvaluatePosition(0, t));
        }
    }

    /// <summary>
    /// Intersects a horizontal ray with the sampled spline projected onto the XZ
    /// plane. Returns the nearest intersection point along the ray.
    /// </summary>
    public static bool RaycastSplineXZ(
        Ray ray,
        IReadOnlyList<Vector3> samples,
        float maxDistance,
        out Vector3 hitPoint,
        out float hitDistance)
    {
        hitPoint = default;
        hitDistance = 0f;
        if (samples == null || samples.Count < 2 || maxDistance <= 0f)
        {
            return false;
        }

        float dirX = ray.direction.x;
        float dirZ = ray.direction.z;
        float dirLength = Mathf.Sqrt(dirX * dirX + dirZ * dirZ);
        if (dirLength < 0.0001f)
        {
            return false;
        }
        dirX /= dirLength;
        dirZ /= dirLength;

        float originX = ray.origin.x;
        float originZ = ray.origin.z;
        float bestT = float.MaxValue;
        float bestY = ray.origin.y;
        bool found = false;

        for (int i = 0; i < samples.Count - 1; i++)
        {
            Vector3 p0 = samples[i];
            Vector3 p1 = samples[i + 1];
            float segX = p1.x - p0.x;
            float segZ = p1.z - p0.z;
            float denom = dirX * segZ - dirZ * segX;
            if (Mathf.Abs(denom) < 0.000001f)
            {
                continue;
            }

            float wx = p0.x - originX;
            float wz = p0.z - originZ;
            float t = (wx * segZ - wz * segX) / denom;
            float u = (wx * dirZ - wz * dirX) / denom;
            if (t < 0.05f || t > maxDistance || u < 0f || u > 1f)
            {
                continue;
            }
            if (t < bestT)
            {
                bestT = t;
                bestY = Mathf.Lerp(p0.y, p1.y, u);
                found = true;
            }
        }

        if (!found)
        {
            return false;
        }

        hitDistance = bestT;
        hitPoint = new Vector3(
            originX + dirX * bestT,
            bestY,
            originZ + dirZ * bestT);
        return true;
    }
}
