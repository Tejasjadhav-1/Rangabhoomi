
using UnityEngine;

public class ArrowProjectile : BaseProjectile
{
    [Header("Arrow Settings")]
    [SerializeField] private float lifeTime = 10f;
    [SerializeField] private float penetrationDepth = 0.1f;

    private Vector3 launchDirection;
    private float damage;
    private bool hasHit;

    public float Damage => damage;

    public void SetDamage(float amount)
    {
        damage = amount;
    }

    public override void Launch(Vector3 direction, float speed)
    {
        hasHit = false;

        launchDirection = direction;
        base.Launch(direction, speed);

        Destroy(gameObject, lifeTime);
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (hasHit) return;

        hasHit = true;

        DealDamage(collision);

        Vector3 travelDirection = launchDirection;

        rb.linearVelocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;
        rb.isKinematic = true;

        // Apply penetration along travel direction in world space
        if (travelDirection.sqrMagnitude > 0.001f)
        {
            transform.position += travelDirection.normalized * penetrationDepth;
        }

        // Only parent to dynamic moving entities (such as enemies) so the arrow moves with them.
        // Static environment (ground, walls, floors) does not move, so staying in world space
        // completely prevents any deformation caused by non-uniform (uneven) ground scaling.
        IDamageable damageable = collision.gameObject.GetComponentInParent<IDamageable>();
        bool isMovingTarget = !collision.gameObject.isStatic && 
                              (damageable != null || collision.rigidbody != null);

        if (isMovingTarget)
        {
            Vector3 worldScale = transform.lossyScale;
            transform.SetParent(collision.transform, true);

            // Counteract any non-uniform scale on the parent so the arrow never distorts
            Vector3 parentScale = collision.transform.lossyScale;
            if (parentScale.x != 0 && parentScale.y != 0 && parentScale.z != 0)
            {
                transform.localScale = new Vector3(
                    worldScale.x / parentScale.x,
                    worldScale.y / parentScale.y,
                    worldScale.z / parentScale.z
                );
            }
        }

        GetComponent<Collider>().enabled = false;
    }

    private void DealDamage(Collision collision)
    {
        IDamageable damageable = collision.gameObject.GetComponentInParent<IDamageable>();
        if (damageable == null) return;
            damageable.TakeDamage(damage);
    }
}
