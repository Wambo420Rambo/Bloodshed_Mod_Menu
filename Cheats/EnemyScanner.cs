using com8com1.SCFPS;
using UnityEngine;

namespace mod_menu
{
    /// <summary>What the plugin knows about one living enemy, gathered at scan time so drawing and aiming stay cheap.</summary>
    internal sealed class Foe
    {
        public GameObject Body;
        public Health Health;
        public Collider Collider;
        public string Name;
        public bool Elite;

        public bool Alive => Body != null && Body.activeInHierarchy && (Health == null || Health.currentHealth > 0f);

        /// <summary>Where the aimbot aims on this enemy: head near the top of its box, chest a third down, or the middle.</summary>
        public Vector3 AimPoint(AimSpot spot)
        {
            var b = Bounds;
            var fromTop = spot switch { AimSpot.Head => 0.12f, AimSpot.Chest => 0.33f, _ => 0.5f };
            return new Vector3(b.center.x, b.max.y - b.size.y * fromTop, b.center.z);
        }

        public float HealthShare =>
            Health == null || Health.maximumHealth <= 0f ? 1f : Mathf.Clamp01(Health.currentHealth / Health.maximumHealth);

        /// <summary>The enemy's box in the world: its collider, or a 2 m tall guess around its feet.</summary>
        public Bounds Bounds => Collider != null && Collider.enabled
            ? Collider.bounds
            : new Bounds(Body.transform.position + Vector3.up, new Vector3(1f, 2f, 1f));
    }

    public partial class ModMenuBehaviour
    {
        private readonly System.Collections.Generic.List<Foe> _foes = new();

        /// <summary>Every active enemy in the level, with its health, collider, name and rank.</summary>
        private void ScanEnemies()
        {
            _foes.Clear();
            var enemyLayer = LayerMask.NameToLayer("Enemy");

            foreach (var obj in GameObject.FindObjectsOfType<GameObject>())
            {
                if (obj.layer != enemyLayer || !obj.CompareTag("Enemy") || !obj.activeInHierarchy) continue;

                var unit = obj.GetComponent<CharacterUnit>();
                var health = unit != null && unit.health != null ? unit.health : obj.GetComponent<Health>();
                if (health != null && health.currentHealth <= 0f) continue;

                var card = unit != null ? unit.enemyIdentityCard : null;
                _foes.Add(new Foe
                {
                    Body = obj,
                    Health = health,
                    Collider = health != null && health.coll != null ? health.coll : obj.GetComponent<Collider>(),
                    Name = card != null && !string.IsNullOrEmpty(card.strName) ? card.strName : obj.name,
                    Elite = card != null && card.isElite,
                });
            }
        }

        private void KillAllEnemies()
        {
            ScanEnemies();
            var killed = 0;
            foreach (var foe in _foes)
            {
                if (foe.Health == null || !foe.Alive) continue;
                foe.Health.Kill();
                killed++;
            }
            _foes.Clear();
            Done($"{killed} enemies killed", $"{killed} Gegner getötet");
        }
    }
}
