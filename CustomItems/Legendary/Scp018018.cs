using System.Collections.Generic;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using Mayhem.Spawnpoints;
using MEC;
using UnityEngine;

namespace Mayhem.CustomItems.Legendary;

public sealed class Scp018018 : LegendaryItemBase
{
    private static readonly Dictionary<Player, float> TeamkillProtectionUntil = new();

    public override string Id => "SCP018018";
    public override string Name => "SCP 018018";
    public override string Description => "An SCP-018 that releases 18 teamkilling SCP-018 balls after a short grace period.";
    public override ItemType VisualType => ItemType.GrenadeHE;
    public override SpawnLocation SpawnLocation => LegendarySpawns.Gr18;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.ThrewProjectile += OnThrewProjectile;
        PlayerEvents.Hurting += OnPlayerHurting;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.ThrewProjectile -= OnThrewProjectile;
        PlayerEvents.Hurting -= OnPlayerHurting;
        base.UnsubscribeEvents();
    }

    private void OnThrewProjectile(PlayerThrewProjectileEventArgs ev)
    {
        if (!Check(ev.ThrowableItem.Serial))
            return;

        TeamkillProtectionUntil[ev.Player] = Time.time + 10f;

        Timing.CallDelayed(3.1f, () =>
        {
            Vector3 center = ev.Projectile.Base.transform.position;

            for (int i = 0; i < 18; i++)
            {
                Vector2 ring = Random.insideUnitCircle * 5f;
                Vector3 position = center + new Vector3(ring.x, 0.5f, ring.y);
                TimedGrenadeProjectile projectile = TimedGrenadeProjectile.SpawnActive(position, ItemType.SCP018, ev.Player, 0d);
                if (projectile is Scp018Projectile ball)
                {
                    Vector3 direction = new Vector3(Random.Range(-1f, 1f), Random.Range(0.2f, 0.8f), Random.Range(-1f, 1f)).normalized;
                    ball.Velocity = direction * Random.Range(14f, 24f);
                }
            }
        });
    }

    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker == null || ev.Player == null)
            return;

        if (!TeamkillProtectionUntil.TryGetValue(ev.Attacker, out float protectedUntil) || Time.time >= protectedUntil)
            return;

        if (SameTeam(ev.Attacker, ev.Player))
            ev.IsAllowed = false;
    }
}
