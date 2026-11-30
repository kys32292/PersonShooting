using System.Collections;
using System.Collections.Generic;
using UnityEngine;
// 2026-11-30: 실제 근접 공격 애니메이션 이벤트에서 종류별 효과음을 요청합니다.
using PesonShooting.SFX;

public class Walker : MonoBehaviour
{
    private Animator animator;
    [SerializeField]
    private EnemyBase enemyBase;

    void Start()
    {
        animator = GetComponent<Animator>();
    }

    public void Walker_Attack()
    {
        // 2026-11-30: 공격 트리거가 아니라 실제 타격 이벤트에 맞추고 정지·사망 중 효과음 요청은 건너뜁니다.
        if (enemyBase != null && !enemyBase.IsDead && Time.timeScale > 0f
            && (GameManager.Instance == null || !GameManager.Instance.isPaused))
            SfxService.Play(SfxId.WalkerAttack, enemyBase.transform.position);
        int randomIndex = Random.Range(0, 3);

        animator.SetInteger("AttackIndex", randomIndex);

        if (enemyBase.playerPrefab.TryGetComponent<IDamageable>(out var target))
        {
            target.TakeDamage(enemyBase.damage);
        }
    }

    public void Walker_Die()
    {
        Destroy(transform.root.gameObject);
    }
}
