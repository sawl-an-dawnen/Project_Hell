using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectHell
{
    public interface IWeaponFireProfile
    {
        WeaponFireProfile FireProfile { get; }
    }

    [Serializable]
    public sealed class WeaponFireProfile
    {
        public enum Kind { Cooldown, Magazine, Overheat }
        [SerializeField] private Kind mode;
        [SerializeField, Min(0)] private int extraRollAllowance;
        [SerializeField, Min(1)] private int magazineSize = 8;
        [SerializeField, Min(0.05f)] private float reloadSeconds = 1.2f;
        [SerializeField, Min(0.05f)] private float secondsToOverheat = 2.5f;
        [SerializeField, Min(0.05f)] private float overheatLockout = 1.4f;
        [SerializeField, Min(0.05f)] private float passiveCoolingSeconds = 1.25f;

        internal Kind Mode => mode;
        internal int ExtraRollAllowance => Mathf.Max(0, extraRollAllowance);
        internal int MagazineSize => Mathf.Max(1, magazineSize);
        internal float ReloadSeconds => Mathf.Max(0.05f, reloadSeconds);
        internal float SecondsToOverheat => Mathf.Max(0.05f, secondsToOverheat);
        internal float OverheatLockout => Mathf.Max(0.05f, overheatLockout);
        internal float PassiveCoolingSeconds => Mathf.Max(0.05f, passiveCoolingSeconds);

        internal void AddRollStats(WeaponRollOptions options)
        {
            if (Mode == Kind.Magazine)
            {
                options.Int(WeaponRollStat.Magazine, 2, () => magazineSize, v => magazineSize = v, 2, 60);
                options.Reduce(WeaponRollStat.Reload, 2, () => reloadSeconds, v => reloadSeconds = v, 0.9f, 0.2f);
            }
            else if (Mode == Kind.Overheat)
            {
                options.Increase(WeaponRollStat.HeatCapacity, 2, () => secondsToOverheat, v => secondsToOverheat = v, 0.5f, 12f);
                options.Reduce(WeaponRollStat.HeatRecovery, 2, () => overheatLockout, v => overheatLockout = v, 0.9f, 0.2f);
                options.Reduce(WeaponRollStat.Cooling, 2, () => passiveCoolingSeconds, v => passiveCoolingSeconds = v, 0.9f, 0.2f);
            }
        }

        internal IEnumerable<StatLine> ReadStats()
        {
            yield return new StatLine("Firing mode", Mode.ToString());
            if (Mode == Kind.Magazine)
            {
                yield return new StatLine("Magazine", $"{MagazineSize} shots");
                yield return new StatLine("Reload", $"{ReloadSeconds:0.##} s");
            }
            else if (Mode == Kind.Overheat)
            {
                yield return new StatLine("Time to overheat", $"{SecondsToOverheat:0.##} s");
                yield return new StatLine("Overheat recovery", $"{OverheatLockout:0.##} s");
                yield return new StatLine("Passive cooling", $"{PassiveCoolingSeconds:0.##} s");
            }
        }
    }

    internal sealed class WeaponFireState
    {
        private readonly WeaponFireProfile profile;
        private int rounds;
        private float heat;
        private float nextShot;
        private float recoveryEnds;
        private float lastUpdate = Time.time;
        private bool heating;

        internal WeaponFireState(WeaponFireProfile profile)
        {
            this.profile = profile ?? new WeaponFireProfile();
            rounds = this.profile.MagazineSize;
        }

        internal string Status => Time.time < recoveryEnds
            ? $"{(profile.Mode == WeaponFireProfile.Kind.Magazine ? "Reload" : "Overheated")} {recoveryEnds - Time.time:0.0}s"
            : profile.Mode == WeaponFireProfile.Kind.Magazine
                ? $"{(rounds == 0 ? profile.MagazineSize : rounds)}/{profile.MagazineSize}"
                : profile.Mode == WeaponFireProfile.Kind.Overheat ? $"Heat {heat:P0}" :
                    Time.time < nextShot ? $"Cooldown {nextShot - Time.time:0.0}s" : "";

        internal bool CanSustain(bool requested, float now)
        {
            float elapsed = now - lastUpdate;
            lastUpdate = now;
            if (recoveryEnds > 0f)
            {
                heating = false;
                if (now < recoveryEnds)
                    return false;
                recoveryEnds = 0f;
                rounds = profile.MagazineSize;
                heat = 0f;
                elapsed = 0f;
            }

            if (profile.Mode == WeaponFireProfile.Kind.Overheat)
            {
                heat = heating ? Mathf.Clamp01(heat + elapsed / profile.SecondsToOverheat) :
                    Mathf.MoveTowards(heat, 0f, elapsed / profile.PassiveCoolingSeconds);
                heating = requested;
                if (heat >= 1f)
                {
                    recoveryEnds = now + profile.OverheatLockout;
                    heating = false;
                    return false;
                }
            }
            return requested;
        }

        internal bool TryFire(float now, float interval)
        {
            if (now < nextShot)
                return false;
            nextShot = now + interval;
            if (profile.Mode == WeaponFireProfile.Kind.Magazine && --rounds == 0)
                recoveryEnds = now + profile.ReloadSeconds;
            return true;
        }
    }
}
