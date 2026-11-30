using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// 2026-11-30: 원거리 적의 실제 투사체 생성 시점에 발사음을 요청합니다.
using PesonShooting.SFX;

public class Spitter : MonoBehaviour
{
    private Animator animator;
    [SerializeField]
    private EnemyBase enemyBase;

    private void Start()
    {
        animator = GetComponent<Animator>();
    }

    // 원거리 공격 ----------------------------------- (11/09 - 깨진 주석 복구)

    [Header("총알 프리펩")] // 11/09 - 깨진 헤더 글자 복구
    [SerializeField]
    private GameObject bulletPrefab;
    [SerializeField]
    private Transform firePos;

    protected void Spitter_Attack()
    {
        if(enemyBase.targetPlayer == null)
        {
            return;
        }

        Vector3 fireDir = (enemyBase.targetPlayer.position - firePos.position).normalized;

        Quaternion fireRot = Quaternion.LookRotation(fireDir);

        GameObject bullet = Instantiate(bulletPrefab, firePos.position, fireRot);

        // 2026-11-30: 예열 애니메이션과 구분해 탄이 생성된 순간에 한 번만 재생하며 정지·사망 중 소리는 건너뜁니다.
        if (!enemyBase.IsDead && Time.timeScale > 0f
            && (GameManager.Instance == null || !GameManager.Instance.isPaused))
            SfxService.Play(SfxId.SpitterAttack, firePos.position);

        // 2026-10-06: Bullet.owner 설정 (자기 자신과 충돌 방지, PlayerMove.FireGun과 동일한 패턴)
        Bullet bulletComp = bullet.GetComponent<Bullet>();
        if (bulletComp != null)
        {
            bulletComp.owner = gameObject;
            bulletComp.bulletDamage = enemyBase.damage; // 11/09 - 투사체 피해량을 적 공격력과 연결 (무한 웨이브 강화 반영)
        }
    }

    public void Spitter_Die()
    {
        Destroy(transform.root.gameObject);
    }
}
