using UnityEngine;

public static class InteractionViewUtility
{
    public static bool IsTargetInView(
        Transform viewer,
        Transform target,
        float maxDistance,
        float maxAngle,
        LayerMask obstructionLayers,
        float heightOffset = 0.35f)
    {
        if (viewer == null || target == null)
        {
            return false;
        }

        Vector3 focusPoint = GetFocusPoint(target, viewer.position, viewer.forward, heightOffset);
        float viewerDistance = GetViewerDistance(target, viewer.position);
        if (viewerDistance > maxDistance)
        {
            return false;
        }

        Vector3 toTarget = focusPoint - viewer.position;
        float sqrDistance = toTarget.sqrMagnitude;
        if (sqrDistance <= 0.0001f)
        {
            return false;
        }

        float effectiveAngle = maxAngle > 0.01f ? maxAngle : 35f;
        float viewAngle = Vector3.Angle(viewer.forward, toTarget.normalized);
        if (viewAngle > effectiveAngle)
        {
            return false;
        }

        float distance = Mathf.Sqrt(sqrDistance);
        if (distance > 0.0001f && obstructionLayers.value != 0)
        {
            Ray ray = new Ray(viewer.position, toTarget.normalized);
            RaycastHit[] hits = Physics.RaycastAll(ray, distance, obstructionLayers, QueryTriggerInteraction.Ignore);
            if (hits != null && hits.Length > 0)
            {
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                for (int i = 0; i < hits.Length; i++)
                {
                    Collider hitCollider = hits[i].collider;
                    if (hitCollider == null)
                    {
                        continue;
                    }

                    Transform hitTransform = hitCollider.transform;
                    if (hitTransform == viewer || hitTransform.IsChildOf(viewer) || viewer.IsChildOf(hitTransform))
                    {
                        continue;
                    }

                    if (hitTransform == target || hitTransform.IsChildOf(target))
                    {
                        return true;
                    }

                    return false;
                }
            }
        }

        return true;
    }

    public static float GetViewerDistance(Transform target, Vector3 viewerPosition)
    {
        if (target == null)
        {
            return float.PositiveInfinity;
        }

        if (TryGetCombinedBounds(target, out Bounds bounds))
        {
            return Vector3.Distance(viewerPosition, bounds.ClosestPoint(viewerPosition));
        }

        return Vector3.Distance(viewerPosition, target.position);
    }

    private static Vector3 GetFocusPoint(Transform target, Vector3 viewerPosition, Vector3 viewerForward, float heightOffset)
    {
        Vector3 fallbackPoint = target.position + (Vector3.up * heightOffset);
        if (TryGetCombinedBounds(target, out Bounds bounds))
        {
            Vector3 probePoint = viewerPosition + (viewerForward.normalized * 0.2f);
            Vector3 point = bounds.ClosestPoint(probePoint);
            float desiredY = Mathf.Clamp(bounds.min.y + heightOffset, bounds.min.y, bounds.max.y);
            point.y = Mathf.Clamp(Mathf.Max(point.y, desiredY), bounds.min.y, bounds.max.y);

            if ((point - viewerPosition).sqrMagnitude <= 0.0001f)
            {
                point = bounds.center;
                point.y = desiredY;
            }

            return point;
        }

        return fallbackPoint;
    }

    private static bool TryGetCombinedBounds(Transform target, out Bounds bounds)
    {
        Collider[] colliders = target.GetComponentsInChildren<Collider>(true);
        bool hasBounds = false;
        bounds = default;

        for (int i = 0; i < colliders.Length; i++)
        {
            Collider colliderComponent = colliders[i];
            if (colliderComponent == null || !colliderComponent.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                bounds = colliderComponent.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(colliderComponent.bounds);
            }
        }

        Renderer[] renderers = target.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer rendererComponent = renderers[i];
            if (rendererComponent == null || !rendererComponent.enabled)
            {
                continue;
            }

            if (!hasBounds)
            {
                bounds = rendererComponent.bounds;
                hasBounds = true;
            }
            else
            {
                bounds.Encapsulate(rendererComponent.bounds);
            }
        }

        return hasBounds;
    }
}
