using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Explosive : MonoBehaviour, IShootable
{
    [Header("Blast Box")]
    [SerializeField] private Vector3 boxSize = new Vector3(8f, 4f, 8f);
    [SerializeField] private bool killsPlayer = true;
    [SerializeField] private float fuseTime = 0.15f; // gives chains a ripple

    [Header("Effects")]
    [SerializeField] private GameObject explosionEffect;

    private bool triggered;

    public void OnShot(RaycastHit hit)
    {
        if (triggered) return;
        triggered = true;
        StartCoroutine(Explode());
    }

    private IEnumerator Explode()
    {
        // Scaled time, so explosions slow down during focus
        yield return new WaitForSeconds(fuseTime);

        if (explosionEffect != null)
            Destroy(Instantiate(explosionEffect, transform.position, Quaternion.identity), 4f);

        // Objects can have several colliders, so only affect each one once
        var targets = new HashSet<IShootable>();

        foreach (Collider col in Physics.OverlapBox(transform.position, boxSize * 0.5f,
                     transform.rotation, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            IShootable target = col.GetComponentInParent<IShootable>();
            if (target != null && !ReferenceEquals(target, this)) targets.Add(target);
        }

        int kills = 0;
        foreach (IShootable target in targets)
        {
            if (target is EnemyAI enemy)
            {
                bool wasAlive = !enemy.IsDead;
                enemy.Kill();
                if (wasAlive && enemy.IsDead) kills++;
            }
            else if (target is PlayerHealth player) { if (killsPlayer) player.Kill(); }
            else target.OnShot(default); // other barrels chain
        }

        if (DirectorScore.Instance != null) DirectorScore.Instance.RegisterExplosion(kills);

        Destroy(gameObject);
    }

    // Shows the blast box in the Scene view
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.matrix = Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one);
        Gizmos.DrawWireCube(Vector3.zero, boxSize);
    }
}