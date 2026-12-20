using System.Collections.Generic;
using UnityEngine;

namespace SonKandil.Combat
{
    /// <summary>
    /// Instant-hit ray logic shared by every hitscan weapon user. Sorts all hits along the ray,
    /// damages up to 1 + penetration distinct targets, and stops at the first solid surface.
    /// Allocation-free per shot (static buffers; this path only runs on the main thread).
    /// </summary>
    public static class HitscanResolver
    {
        private static readonly RaycastHit[] HitBuffer = new RaycastHit[32];
        private static readonly HashSet<int> DamagedOwners = new();

        public static ShotResult Fire(Vector3 origin, Vector3 direction, WeaponData data, GameObject source,
            float damageMultiplier = 1f, int extraPenetration = 0)
        {
            var result = new ShotResult { EndPoint = origin + direction * data.range, Normal = -direction };

            int count = Physics.RaycastNonAlloc(origin, direction, HitBuffer, data.range, data.hitMask, QueryTriggerInteraction.Ignore);
            SortByDistance(count);
            DamagedOwners.Clear();

            Transform sourceRoot = source != null ? source.transform.root : null;
            int targetsHit = 0;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = HitBuffer[i];
                if (sourceRoot != null && hit.collider.transform.root == sourceRoot) continue;

                if (TryGetDamageable(hit.collider, out IDamageable target))
                {
                    if (!target.CanTakeDamage || !DamagedOwners.Add(target.OwnerId)) continue;

                    float falloff = data.damageFalloff.Evaluate(hit.distance / data.range);
                    target.TakeDamage(new DamageInfo(data.damage * damageMultiplier * falloff, data.damageType, hit.point, direction, source));
                    PushRigidbody(hit, direction, data.impactForce);

                    result.HitDamageable = true;
                    result.LastDamagePoint = hit.point;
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
