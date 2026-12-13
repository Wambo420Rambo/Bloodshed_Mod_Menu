using System.Collections.Generic;
using com8com1.SCFPS;
using UnityEngine;

namespace mod_menu
{
    public partial class ModMenuBehaviour
    {
        private readonly List<Weapon> _weapons = new();

        // WeaponData is shared by every copy of a weapon, so its reload time is changed once and put back later.
        private readonly Dictionary<System.IntPtr, (WeaponData Data, float Reload)> _reloadBefore = new();

        // The same for the spread and recoil values while "always precise" is on.
        private readonly Dictionary<System.IntPtr, (WeaponData Data, float MinDev, float MaxDev, float Random, float Recoil, float Loss)> _aimBefore = new();

        private void CacheWeapons()
        {
            _weapons.Clear();
            if (_player == null) return;
            foreach (var weapon in _player.GetComponentsInChildren<Weapon>(true))
                if (weapon != null) _weapons.Add(weapon);
        }

        private void UpdateWeapons()
        {
            foreach (var weapon in _weapons)
            {
                if (weapon == null) continue;
                var data = weapon.weaponData;

                if (Cfg.InfiniteAmmo && data != null && data.magazineBased && weapon.mag < data.magazineSize)
                    weapon.mag = data.magazineSize;

                if (Cfg.NoOverheat)
                {
                    weapon.overheatLevel = 0f;
                    weapon.isOverheated = false;
                }

                if (Cfg.NoReload && data != null && !_reloadBefore.ContainsKey(data.Pointer))
                {
                    _reloadBefore[data.Pointer] = (data, data.reloadDuration);
                    data.reloadDuration = 0.01f;
                }

                if (Cfg.AlwaysPrecise && data != null && !_aimBefore.ContainsKey(data.Pointer))
                {
                    _aimBefore[data.Pointer] = (data, data.minAccuracyDeviation, data.maxAccuracyDeviation,
                        data.maxRandomSpreadAngle, data.recoilOnShot, data.precisionReductionPerShot);
                    data.minAccuracyDeviation = 0f;
                    data.maxAccuracyDeviation = 0f;
                    data.recoilOnShot = 0f;
                    data.precisionReductionPerShot = 0f;
                    // Shotguns keep their pellet pattern; everything else shoots dead straight.
                    if (data.weaponCategory != WeaponData.WeaponCategory.Shotguns) data.maxRandomSpreadAngle = 0f;
                }
            }

            if (!Cfg.NoReload && _reloadBefore.Count > 0) RestoreReloads();
            if (!Cfg.AlwaysPrecise && _aimBefore.Count > 0) RestoreAim();
        }

        private void RestoreAim()
        {
            foreach (var (data, minDev, maxDev, random, recoil, loss) in _aimBefore.Values)
            {
                if (data == null) continue;
                data.minAccuracyDeviation = minDev;
                data.maxAccuracyDeviation = maxDev;
                data.maxRandomSpreadAngle = random;
                data.recoilOnShot = recoil;
                data.precisionReductionPerShot = loss;
            }
            _aimBefore.Clear();
        }

        private void RestoreReloads()
        {
            foreach (var (data, reload) in _reloadBefore.Values)
                if (data != null) data.reloadDuration = reload;
            _reloadBefore.Clear();
        }

        private void RestoreWeapons() { RestoreReloads(); RestoreAim(); }

        private void ForgetWeapons() => _weapons.Clear();
    }
}
