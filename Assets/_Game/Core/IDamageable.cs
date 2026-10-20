/// <summary>
/// 所有「會受傷的東西」都要實作這個介面（玩家、Boss、木樁…）。
///
/// 攻擊方的用法：
///   var target = other.GetComponentInParent&lt;IDamageable&gt;();
///   if (target != null) target.TakeDamage(new DamageInfo(10f, gameObject, true));
/// </summary>
public interface IDamageable
{
    void TakeDamage(DamageInfo info);
}
