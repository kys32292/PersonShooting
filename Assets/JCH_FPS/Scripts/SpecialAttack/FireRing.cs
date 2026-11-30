// 11/16 - 화염의 고리: 발동하면 duration 동안 플레이어 주변을 공전하는 화염 구체
// 다시 발동하면 남은 시간이 duration으로 초기화되고 피해량이 갱신됨
// 같은 적은 ringHitInterval마다 한 번씩만 피해
using System.Collections.Generic;
using UnityEngine;
// 2026-11-30: 화염 고리의 활성화와 실제 명중에만 효과음을 연결합니다.
using PesonShooting.SFX;

public class FireRing : MonoBehaviour
{
    private Transform player;
    private SpecialAttackSettings settings;
    private float damage;
    private float remaining = 0f;
    private float angle = 0f;
    private float visualElapsed;
    private PesonShooting.VFX.FireRingVfx visual;

    // 2026-11-30: 여러 구체와 적이 같은 순간 겹쳐도 이 고리의 명중음만 짧은 간격으로 묶습니다. 피해 주기는 바꾸지 않습니다.
    [Header("효과음 / 화염 고리 명중")]
    [SerializeField, Tooltip("이 고리가 여러 적을 연속 타격할 때 명중음 사이의 최소 간격(초)입니다. 실제 피해 간격에는 영향을 주지 않습니다."), Min(0.02f)]
    private float hitSoundInterval = 0.1f;
    private float nextHitSoundTime;

    private readonly List<Transform> orbs = new List<Transform>();
    private readonly Dictionary<IDamageable, float> lastHitTime = new Dictionary<IDamageable, float>();

    public static FireRing Create(Transform player, SpecialAttackSettings settings)
    {
        // 플레이어 회전의 영향을 받지 않도록 자식이 아닌 별도 오브젝트로 만들고 위치만 따라감
        var go = new GameObject("FireRing");
        FireRing ring = go.AddComponent<FireRing>();
        ring.player = player;
        ring.settings = settings;

        int count = Mathf.Max(1, settings.ringOrbCount);
        for (int i = 0; i < count; i++)
        {
            var orb = new GameObject("FireOrb").transform;
            orb.SetParent(go.transform, false);
            // 피해 판정용 공전 위치는 유지하고, 외형은 전용 화염 띠로 표시합니다.
            ring.orbs.Add(orb);
        }

        ring.visual = PesonShooting.VFX.VfxService.AttachFireRing(go.transform, settings.radius, count);
        go.SetActive(false);
        return ring;
    }

    public void Activate(float newDamage)
    {
        damage = newDamage;
        remaining = settings.duration;
        gameObject.SetActive(true);
        UpdateOrbPositions();
        if (visual != null) visual.Draw(angle, visualElapsed, 1f);
        // 2026-11-30: 최초 생성뿐 아니라 실제 재활성화와 지속시간 갱신 때도 발동음을 한 번 재생합니다.
        SfxService.Play(SfxId.FireRingActivate, transform.position);
    }

    private void Update()
    {
        if (player == null)
        {
            Destroy(gameObject);
            return;
        }

        if (SpecialAttackUtil.IsPaused) return;

        float dt = Time.deltaTime;
        remaining -= dt;
        if (remaining <= 0f)
        {
            lastHitTime.Clear();
            gameObject.SetActive(false);
            return;
        }

        angle += settings.ringOrbitSpeed * dt;
        visualElapsed += dt;
        UpdateOrbPositions();
        if (visual != null) visual.Draw(angle, visualElapsed, remaining / 0.25f);
        DamageEnemies();
    }

    private void UpdateOrbPositions()
    {
        Vector3 center = player.position + Vector3.up * 1f;
        transform.position = center;

        for (int i = 0; i < orbs.Count; i++)
        {
            float a = (angle + 360f * i / orbs.Count) * Mathf.Deg2Rad;
            orbs[i].position = center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * settings.radius;
        }
    }

    private void DamageEnemies()
    {
        float now = Time.time;

        foreach (Transform orb in orbs)
        {
            Collider[] colliders = Physics.OverlapSphere(orb.position, settings.projectileRadius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

            foreach (Collider col in colliders)
            {
                IDamageable target = SpecialAttackUtil.GetAliveEnemy(col);
                if (target == null) continue;

                if (lastHitTime.TryGetValue(target, out float last) && now - last < settings.ringHitInterval) continue;

                lastHitTime[target] = now;
                // 2026-11-30: 살아 있는 대상에 양수 피해가 들어갈 때만 명중음을 요청하며, 전체 SFX의 동시 재생 정책은 유지합니다.
                if (damage > 0f && now >= nextHitSoundTime)
                {
                    SfxService.Play(SfxId.FireRingHit, orb.position);
                    nextHitSoundTime = now + Mathf.Max(0.02f, hitSoundInterval);
                }
                PesonShooting.VFX.VfxService.PlayEnemyHit(col, orb.position, col.transform.position - orb.position);
                target.TakeDamage(damage);
            }
        }
    }
}
