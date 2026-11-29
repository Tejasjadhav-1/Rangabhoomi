using UnityEngine;
using Rangabhoomi.Enemy;

public class EnemyHealth : MonoBehaviour, IDamageable
{
    [SerializeField] private float maxHealth = 50f;
    private float currentHealth;
    private EnemyAI enemyAI;

    private void Start()
    {
        currentHealth = maxHealth;
        enemyAI = GetComponent<EnemyAI>();
    }

    public void TakeDamage(float damageAmount)
    {
        currentHealth -= damageAmount;
        Debug.Log($"Ouch! took {damageAmount} damage! Health is {currentHealth}");
        if ( currentHealth <= 0 )
        {
            DestroyTarget();
            return;
        }

        if (enemyAI != null)
        {
            enemyAI.AlertFromDamage();
        }
    }

    private void DestroyTarget()
    {
        Destroy(gameObject);
    }
}
