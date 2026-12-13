using System.Collections.Generic;
using System.Text;
using com8com1.SCFPS;
using UnityEngine;

namespace mod_menu
{
    /// <summary>One thing the Arsenal chapter lists: a weapon, a passive, an active ability or a weapon trait.</summary>
    internal sealed class CatalogEntry
    {
        public char Kind;          // W weapon, P passive, A active, T trait
        public string Id;
        public string Name;
        public ItemData Item;      // W, P, A
        public WeaponTrait Trait;  // T
    }

    /// <summary>
    /// The Arsenal: every weapon, passive, active ability and weapon trait the game has loaded, published to the
    /// Codex with what the player owns; the Codex sends back "n:verb:kind:id" in CatalogAction to add, level up,
    /// remove or hold a weapon, or to give the held weapon a trait.
    /// </summary>
    public partial class ModMenuBehaviour
    {
        private readonly Dictionary<string, CatalogEntry> _catalog = new();
        private readonly List<CatalogEntry> _catalogOrder = new();
        private float _catalogTimer;
        private string _catalogSent;
        private int _catalogSeen = -1;
        private WeaponHandler _weaponHandler;

        private PlayerInventory Inventory => _stats != null ? _stats.playerInventory : null;

        private WeaponHandler Hands
        {
            get
            {
                if (_weaponHandler == null && _player != null) _weaponHandler = _player.GetComponentInChildren<WeaponHandler>(true);
                if (_weaponHandler == null) _weaponHandler = FindObjectOfType<WeaponHandler>();
                return _weaponHandler;
            }
        }

        private void ForgetCatalog()
        {
            _catalog.Clear();
            _catalogOrder.Clear();
            _weaponHandler = null;
            if (_catalogSent != "") { _catalogSent = ""; _link?.Publish("Catalog", ""); }
        }

        private void UpdateCatalog()
        {
            _catalogTimer -= Time.unscaledDeltaTime;
            if (_catalogTimer > 0f) return;
            _catalogTimer = _menuOpen ? 0.4f : 2f;

            if (_catalogOrder.Count == 0) BuildCatalog();
            var text = CatalogText();
            if (text == _catalogSent) return;
            _catalogSent = text;
            _link.Publish("Catalog", text);
        }

        private void BuildCatalog()
        {
            _catalog.Clear();
            _catalogOrder.Clear();

            foreach (var w in Resources.FindObjectsOfTypeAll<WeaponData>())
                if (w != null && w.weaponOwner == WeaponData.WeaponOwnership.Player)
                    AddEntry('W', w.GUID, w, Pick(w.name, AssetName(w)), null);

            foreach (var p in Resources.FindObjectsOfTypeAll<PassiveAbilityData>())
                if (p != null)
                    AddEntry('P', p.GUID, p, Pick(Localized(p.baseStats?.nameLocaKey), p.baseStats?.name, AssetName(p)), null);

            foreach (var a in Resources.FindObjectsOfTypeAll<ActiveAbilityData>())
                if (a != null)
                    AddEntry('A', a.GUID, a, Pick(Localized(a.nameLocaString), AssetName(a)), null);

            foreach (var t in Resources.FindObjectsOfTypeAll<WeaponTrait>())
            {
                if (t == null) continue;
                string title = null;
                try { title = t.GetTitle(); } catch (System.Exception) { }
                AddEntry('T', Pick(t.uniqueNameInternal, AssetName(t)), null, Pick(title, t.weaponTrait?.strTitle, AssetName(t)), t);
            }

            _catalogOrder.Sort((x, y) => x.Kind != y.Kind ? x.Kind.CompareTo(y.Kind) : string.CompareOrdinal(x.Name, y.Name));
        }

        private void AddEntry(char kind, string id, ItemData item, string name, WeaponTrait trait)
        {
            if (string.IsNullOrEmpty(id)) id = name;
            if (string.IsNullOrEmpty(id)) return;
            var key = kind + ":" + Clean(id);
            if (_catalog.ContainsKey(key)) return;
            var entry = new CatalogEntry { Kind = kind, Id = Clean(id), Name = Clean(name), Item = item, Trait = trait };
            _catalog[key] = entry;
            _catalogOrder.Add(entry);
        }

        /// <summary>One line per entry: kind|id|name|level|max|owned|held. Held is the weapon in hand, or a trait on it.</summary>
        private string CatalogText()
        {
            var inventory = Inventory;
            if (inventory == null) return "";
            var hands = Hands;
            WeaponData heldData = null;
            WeaponItem heldItem = null;
            try { heldData = hands != null ? hands.GetActiveWeaponData() : null; heldItem = hands != null ? hands.GetActiveWeaponItem() : null; }
            catch (System.Exception) { }

            var sb = new StringBuilder();
            foreach (var e in _catalogOrder)
            {
                int level = 0, max = 0;
                bool owned, held = false;
                if (e.Kind == 'T')
                {
                    owned = heldItem != null && HasTrait(heldItem, e.Trait);
                    held = owned;
                }
                else
                {
                    Item item = null;
                    try { item = inventory.GetItemInInventory(e.Item); } catch (System.Exception) { }
                    owned = item != null;
                    level = owned ? item.currentLevel : 0;
                    max = owned ? item.maxLevel : e.Item.maxLevel;
                    held = e.Kind == 'W' && heldData != null && heldData.Pointer == e.Item.Pointer;
                }

                sb.Append(e.Kind).Append('|').Append(e.Id).Append('|').Append(e.Name).Append('|')
                  .Append(level).Append('|').Append(max).Append('|')
                  .Append(owned ? '1' : '0').Append('|').Append(held ? '1' : '0').Append('\n');
            }
            return sb.ToString();
        }

        private static bool HasTrait(WeaponItem weapon, WeaponTrait trait)
        {
            var list = weapon.currentTraits;
            if (list == null || trait == null) return false;
            for (var i = 0; i < list.Count; i++)
                if (list[i] != null && list[i].Pointer == trait.Pointer) return true;
            return false;
        }

        // ── Actions from the Codex ────────────────────────────────────────

        private static int ActionNumber(string text)
        {
            if (string.IsNullOrEmpty(text)) return -1;
            var colon = text.IndexOf(':');
            return int.TryParse(colon < 0 ? text : text.Substring(0, colon), out var n) ? n : -1;
        }

        private void RememberCatalogAction() => _catalogSeen = ActionNumber(_link.Get("CatalogAction"));

        private void CatalogActionChanged(string text)
        {
            var n = ActionNumber(text);
            if (n <= _catalogSeen) { _catalogSeen = n; return; }
            _catalogSeen = n;

            var parts = text.Split(new[] { ':' }, 4);
            if (parts.Length < 4) return;
            GameActions.Run(this, () => CatalogAction(parts[1], parts[2], parts[3]));
        }

        private void CatalogAction(string verb, string kind, string id)
        {
            if (_catalogOrder.Count == 0) BuildCatalog();
            if (!_catalog.TryGetValue(kind + ":" + id, out var e)) { Plugin.Log.LogWarning($"Arsenal: unknown {kind}:{id}"); return; }
            var inventory = Inventory;
            if (inventory == null) return;

            switch (verb)
            {
                case "add" when e.Kind == 'T':
                {
                    var weapon = Hands != null ? Hands.GetActiveWeaponItem() : null;
                    if (weapon == null) { Done("Hold a weapon first", "Erst eine Waffe in die Hand nehmen"); return; }
                    if (HasTrait(weapon, e.Trait)) return;
                    weapon.AddWeaponTrait(e.Trait);
                    Done($"{e.Name} on your weapon", $"{e.Name} auf der Waffe");
                    break;
                }
                case "add":
                {
                    var item = inventory.GetItemInInventory(e.Item);
                    if (item == null)
                    {
                        inventory.Add(e.Item);
                        Done($"{e.Name} added", $"{e.Name} hinzugefügt");
                    }
                    else if (item.CanLevelUp())
                    {
                        item.DoLevelUp();
                        Done($"{e.Name}: level {item.currentLevel}", $"{e.Name}: Stufe {item.currentLevel}");
                    }
                    else Done($"{e.Name} is at max level", $"{e.Name} ist auf Maximalstufe");
                    _stats.RecalculateStats();
                    break;
                }
                case "remove" when e.Kind != 'T':
                    if (inventory.Remove(e.Item, false)) Done($"{e.Name} removed", $"{e.Name} entfernt");
                    _stats.RecalculateStats();
                    break;
                case "hold" when e.Kind == 'W':
                {
                    var hands = Hands;
                    var stack = hands != null ? hands.weaponDataInStack : null;
                    if (stack == null) return;
                    for (var i = 0; i < stack.Count; i++)
                    {
                        if (stack[i] == null || stack[i].Pointer != e.Item.Pointer) continue;
                        hands.SelectWeapon(i);
                        Done($"{e.Name} in hand", $"{e.Name} in der Hand");
                        return;
                    }
                    Done($"{e.Name} is not in your slots", $"{e.Name} ist nicht in deinen Slots");
                    break;
                }
            }
            _catalogTimer = 0f;   // show the change right away
        }

        // ── Names ─────────────────────────────────────────────────────────

        private static string AssetName(Object o) => o != null ? o.name : null;

        private static string Localized(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            try
            {
                var lm = LocalizationManager.instance;
                if (lm == null) return null;
                var text = lm.GetLocalizedValue(key);
                return string.IsNullOrEmpty(text) || text == key || text == lm.missingTextString ? null : text;
            }
            catch (System.Exception) { return null; }
        }

        private static string Pick(params string[] names)
        {
            foreach (var n in names)
                if (!string.IsNullOrWhiteSpace(n)) return n;
            return "?";
        }

        /// <summary>No rich-text tags, line breaks or the separators of the catalog text.</summary>
        private static string Clean(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            var sb = new StringBuilder(text.Length);
            var inTag = false;
            foreach (var ch in text)
            {
                if (ch == '<') { inTag = true; continue; }
                if (ch == '>') { inTag = false; continue; }
                if (inTag) continue;
                sb.Append(ch is '|' or '\n' or '\r' or ':' ? ' ' : ch);
            }
            return sb.ToString().Trim();
        }
    }
}
