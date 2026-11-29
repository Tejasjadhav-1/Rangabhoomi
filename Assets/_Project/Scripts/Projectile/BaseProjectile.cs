using UnityEngine;

public class BaseProjectile : MonoBehaviour
{
    protected Rigidbody rb;

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody>();
        rb.isKinematic = true;
    }
    protected virtual void FixedUpdate()
    {
        if (rb.linearVelocity.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(rb.linearVelocity);
        }
    }
    public virtual void Launch(Vector3 direction, float speed)
    {
        rb.isKinematic = false;
        rb.linearVelocity = direction.normalized * speed;
    }
}