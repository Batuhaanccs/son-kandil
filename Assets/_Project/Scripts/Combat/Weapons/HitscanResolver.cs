using System.Collections.Generic;
using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>A moving shot target that must not obstruct the player or navigation.</summary>
    public interface IShotInterceptor
    {
        bool TryGetSphere(Transform shooter, out Vector3 center, out float radius);
        void Intercept();
    }

    /// <summary>
    /// Instant-hit ray logic shared by every hitscan weapon user. Sorts all hits along the ray,
    /// damages up to 1 + penetration distinct targets, and stops at the first solid surface.
    /// The shared ray buffer grows only when saturated by a dense crowd.
    /// </summary>
    public static class HitscanResolver
    {
        private static RaycastHit[] HitBuffer = new RaycastHit[32];
        private static readonly HashSet<int> DamagedOwners = new();
        private static readonly HashSet<IShotInterceptor> Interceptors = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInterceptors() => Interceptors.Clear();

        public static void Register(IShotInterceptor target) => Interceptors.Add(target);
        public static void Unregister(IShotInterceptor target) => Interceptors.Remove(target);

        public static ShotResult Fire(Vector3 origin, Vector3 direction, WeaponData data, GameObject source,
            float damageMultiplier = 1f, int extraPenetration = 0, List<Vector3> damagePoints = null,
            ShotBlessings blessings = null)
        {
            var result = new ShotResult { EndPoint = origin + direction * data.range, Normal = -direction };
            damagePoints?.Clear();

            int count = Physics.RaycastNonAlloc(origin, direction, HitBuffer, data.range, data.hitMask, QueryTriggerInteraction.Ignore);
            while (count == HitBuffer.Length)
            {
                System.Array.Resize(ref HitBuffer, HitBuffer.Length * 2);
                count = Physics.RaycastNonAlloc(origin, direction, HitBuffer, data.range, data.hitMask, QueryTriggerInteraction.Ignore);
            }
            SortByDistance(count);
            DamagedOwners.Clear();

            Transform sourceRoot = source != null ? source.transform.root : null;
            float interceptDistance = data.range;
            IShotInterceptor first = null;
            Vector3 center = default;
            // Use the visible transform directly. Physics may still have last frame's position.
            foreach (var target in Interceptors)
            {
                if (!target.TryGetSphere(sourceRoot, out Vector3 p, out float radius)) continue;
                Vector3 offset = p - origin;
                float along = Vector3.Dot(direction, offset);
                if (along <= 0f) continue;
                float chordSq = radius * radius - (offset.sqrMagnitude - along * along);
                if (chordSq < 0f) continue;
                float distance = Mathf.Max(0f, along - Mathf.Sqrt(chordSq));
                if (distance >= interceptDistance) continue;
                first = target;
                center = p;
                interceptDistance = distance;
            }
            int targetsHit = 0;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = HitBuffer[i];
                if (first != null && hit.distance > interceptDistance) break;
                if (sourceRoot != null && hit.collider.transform.root == sourceRoot) continue;

                if (TryGetDamageable(hit.collider, out IDamageable target))
                {
                    if (!target.CanTakeDamage || !DamagedOwners.Add(target.OwnerId)) continue;

                    float falloff = data.damageFalloff.Evaluate(hit.distance / data.range);
                    float damage = data.damage * damageMultiplier * falloff;
                    target.TakeDamage(new DamageInfo(damage, data.damageType, hit.point, direction, source));
                    blessings?.RecordHit(hit.collider, hit.point, damage);
                    PushRigidbody(hit, direction, data.impactForce);

                    result.HitDamageable = true;
                    result.LastDamagePoint = hit.point;
                    damagePoints?.Add(hit.point);
                    targetsHit++;
                    if (targetsHit > data.penetration + extraPenetration)
                    {
                        result.EndPoint = hit.point;
                        result.Normal = hit.normal;
                        return result;
                    }
                    continue;
                }

                // Solid, non-damageable surface: the ray stops here.
                PushRigidbody(hit, direction, data.impactForce);
                result.EndPoint = hit.point;
                result.Normal = hit.normal;
                result.HitSurface = true;
                return result;
            }

            if (first != null)
            {
                first.Intercept();
                result.HitSurface = true;
                result.EndPoint = origin + direction * interceptDistance;
                result.Normal = (result.EndPoint - center).normalized;
            }
            return result;
        }

        private static bool TryGetDamageable(Collider collider, out IDamageable damageable)
        {
            if (collider.TryGetComponent(out damageable)) return true;
            damageable = collider.GetComponentInParent<IDamageable>();
            return damageable != null;
        }

        private static void PushRigidbody(in RaycastHit hit, Vector3 direction, float force)
        {
            if (force > 0f && hit.rigidbody != null && !hit.rigidbody.isKinematic)
                hit.rigidbody.AddForceAtPosition(direction * force, hit.point, ForceMode.Impulse);
        }

        private static void SortByDistance(int count)
        {
            // Insertion sort: the count is small and hits usually arrive almost sorted.
            for (int i = 1; i < count; i++)
            {
                RaycastHit key = HitBuffer[i];
                int j = i - 1;
                while (j >= 0 && HitBuffer[j].distance > key.distance)
                {
                    HitBuffer[j + 1] = HitBuffer[j];
                    j--;
                }
                HitBuffer[j + 1] = key;
            }
        }
    }
}
