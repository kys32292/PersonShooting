using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float bulletDamage = 10f;
    public float bulletSpeed = 10f;

    // 2026-10-06: 발사자 참조. 자기 자신에게 맞아 터지는 것을 막기 위해 PlayerMove/Spitter에서 설정해줌
    [HideInInspector] public GameObject owner;

    Rigidbody rb;

    private bool isMove = true;
    // 2026-11-30: 같은 프레임의 다중 콜라이더 접촉에도 탄 하나의 충돌음은 한 번만 요청합니다.
    private bool impactSoundPlayed;

    // Start is called before the first frame update
    void Start()
    {
        rb = GetComponent<Rigidbody>();
        rb.velocity = transform.forward * bulletSpeed;
        PesonShooting.VFX.VfxService.AttachBulletTrail(transform);
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.isPaused)
        {
            rb.velocity = Vector3.zero;
            isMove = false;

            return;
        }
        else if (!isMove) // 11/15 - 위 조건에서 이미 일시정지가 아님이 확인되므로 GameManager.Instance null 참조 제거
        {
            isMove = true;
            rb.velocity = transform.forward * bulletSpeed;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        // 2026-10-06: 발사한 본인과는 충돌하지 않음
        if (owner != null && other.transform.IsChildOf(owner.transform))
        {
            return;
        }

        // 2026-10-06: bulletCount>1(샷건형)일 때 같은 지점에서 동시 생성되는 총알끼리
        // 서로 트리거를 감지해 즉시 파괴되는 버그가 있었음 -> 총알끼리는 서로 무시
        if (other.TryGetComponent<Bullet>(out _))
        {
            return;
        }

        if(other.TryGetComponent<IDamageable>(out var target))
        {
            // 2026-11-09: 살아 있는 적의 유효한 피격만 VFX 서비스로 전달합니다.
            // 치명타도 연출이 나오도록 피해 적용 전에 호출하며 기존 피해 계산은 유지합니다.
            // 11/15 - 보스(BossEnemy)도 같은 히트 이펙트가 나오도록 조건 확장
            bool aliveEnemy = (target is EnemyBase enemy && !enemy.IsDead) || (target is BossEnemy boss && !boss.IsDead);
            if (aliveEnemy && bulletDamage > 0f)
            {
                PesonShooting.VFX.VfxService.PlayEnemyHit(other, transform.position, transform.forward);
            }

            target.TakeDamage(bulletDamage);
        }

        // 2026-11-30: 일반탄은 플레이어와 적이 공유하므로 플레이어가 발사한 탄에만 일반탄 충돌음을 적용합니다.
        if (!impactSoundPlayed && owner != null && owner.GetComponent<PlayerMove>() != null)
        {
            impactSoundPlayed = true;
            PesonShooting.SFX.SfxService.Play(PesonShooting.SFX.SfxId.NormalBulletImpact, transform.position);
        }
        Destroy(gameObject);
    }
}
