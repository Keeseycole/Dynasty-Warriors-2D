using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class MusouProjectile : MonoBehaviour
{
    [Header("📊 Projectile Stats")]
    public float damage = 15f;
    public float knockbackForce = 1.2f;
    public float lifetime = 3.0f;

    [Header("🎨 FX Links")]
    public GameObject impactParticlePrefab;

    private void Start()
    {
        // Safety net: Automatically delete the arrow if it travels off-screen and misses all targets
        Destroy(gameObject, lifetime);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        // Safety: Ignore structural world obstacles or player colliders
        if (collision.CompareTag("Player") || collision.gameObject.layer == LayerMask.NameToLayer("Ignore Raycast")) return;

        // Check if the hit object lives on your designated Enemy layer matrix
        if (collision.gameObject.layer == LayerMask.NameToLayer("Enemy"))
        {
            Health enemyHealth = collision.GetComponent<Health>() ?? collision.GetComponentInChildren<Health>();

            if (enemyHealth != null && enemyHealth.currentHealth > 0)
            {
                // Calculate push force direction based on the projectile's movement vector trajectory
                Vector2 projectileHeading = GetComponent<Rigidbody2D>() != null ? GetComponent<Rigidbody2D>().linearVelocity.normalized : Vector2.right;
                Vector2 resultingForce = projectileHeading * knockbackForce;

                
                enemyHealth.TakeDamage(damage, transform.position, resultingForce, (Animator)null, (Rigidbody2D)null);

                // Increment your combo tracker canvas canvas dashboard directly on contact
                if (ComboCounter.Instance != null) ComboCounter.Instance.AddHit(1);
            }
        }

        // Spawn tiny hit explosion sparks on impact
        if (impactParticlePrefab != null)
        {
            Instantiate(impactParticlePrefab, transform.position, Quaternion.identity);
        }

        // Destroy the arrow instance immediately upon hitting a solid obstacle or opponent target
        Destroy(gameObject);
    }
}