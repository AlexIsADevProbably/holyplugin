using System.Collections.Generic;
using System.Linq;
using HintServiceMeow.Core.Models.Hints;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Modules;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Arguments.Scp914Events;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MapGeneration;
using Mayhem.CustomItems.Red;
using Mayhem.Utilities;
using MEC;
using PlayerRoles;
using PlayerStatsSystem;
using Scp914;
using UnityEngine;
using Utils;
using FirearmPickup = LabApi.Features.Wrappers.FirearmPickup;
using Hint = HintServiceMeow.Core.Models.Hints.Hint;
using PlayerDisplay = HintServiceMeow.Core.Utilities.PlayerDisplay;

namespace Mayhem.CustomItems.Rare;

public sealed class PinkExtract : RareItemBase
{
    public override string Id => "PinkExtract";
    public override string Name => "Pink Extract";
    public override string Description => "Gives Sinkhole, then explodes for lethal damage after a short delay.";
    public override ItemType VisualType => ItemType.Adrenaline;

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        ApplyEffectByName(player, "Sinkhole", 1, 4f);
        Timing.CallDelayed(3f, () =>
        {
            if (player == null || !player.IsAlive)
                return;

            Vector3 position = player.Position + Vector3.up;
            SpawnExplosion(position, player);
            DamageNearby(player, position, 8f, 1100f, true, "Pink Extract");
        });
    }
}

public sealed class TurboBoost : RareItemBase
{
    public override string Id => "TurboBoost";
    public override string Name => "Turbo Boost";
    public override string Description => "Adrenaline that gives extreme SCP-207, movement, and short negative-effect immunity.";
    public override ItemType VisualType => ItemType.Adrenaline;

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        ApplyEffectByName(player, "Scp207", 255, 20f);
        ApplyEffectByName(player, "MovementBoost", 255, 15f);
        ApplyFirstEffectByName(player, new[] { "Vitality", "Invigorated" }, 1, 15f);
    }
}

public sealed class WarpCoin : RareItemBase
{
    private static readonly Dictionary<int, float> Cooldowns = new();
    protected override bool AllowScp914Upgrade => true;

    public override string Id => "WarpCoin";
    public override string Name => "Warp Coin";
    public override string Description => "Flipping teleports you to someone random or someone random to you. 30 second cooldown.";
    public override ItemType VisualType => ItemType.Coin;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.FlippingCoin += OnFlippingCoin;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.FlippingCoin -= OnFlippingCoin;
        base.UnsubscribeEvents();
    }

    private void OnFlippingCoin(PlayerFlippingCoinEventArgs ev)
    {
        if (!Check(ev.Item.Serial))
            return;

        if (Cooldowns.TryGetValue(ev.Player.PlayerId, out float readyAt) && Time.time < readyAt)
            return;

        List<Player> targets = Player.List.Where(player => PlayerUtility.IsRealPlayer(player) && player.IsAlive && player != ev.Player && !IsScp(player) && !RoomBlacklist.IsInBlacklistedRoom(player)).ToList();
        if (targets.Count == 0)
            return;

        Cooldowns[ev.Player.PlayerId] = Time.time + 30f;
        Player target = targets[Random.Range(0, targets.Count)];

        if (Random.value < 0.5f)
            ev.Player.Position = target.Position + Vector3.up;
        else
            target.Position = ev.Player.Position + Vector3.up;
    }

    protected override void OnProcessingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
    {
        TryUpgradeInventory(ev, 0.25f, new HotswapCoin());
    }
}

public sealed class HotswapCoin : RareItemBase
{
    public override string Id => "HotswapCoin";
    public override string Name => "Hotswap Coin";
    public override string Description => "A stronger Warp Coin that swaps positions with a random non-SCP player.";
    public override ItemType VisualType => ItemType.Coin;
    public override ItemRarity Rarity => ItemRarity.None;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.FlippingCoin += OnFlippingCoin;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.FlippingCoin -= OnFlippingCoin;
        base.UnsubscribeEvents();
    }

    private void OnFlippingCoin(PlayerFlippingCoinEventArgs ev)
    {
        if (!Check(ev.Item.Serial))
            return;

        List<Player> targets = Player.List.Where(player => PlayerUtility.IsRealPlayer(player) && player.IsAlive && player != ev.Player && (!IsScp(player) || player.Role == RoleTypeId.Scp0492) && !RoomBlacklist.IsInBlacklistedRoom(player)).ToList();
        if (targets.Count == 0)
            return;

        Player target = targets[Random.Range(0, targets.Count)];
        Vector3 playerPosition = ev.Player.Position;
        ev.Player.Position = target.Position + Vector3.up;
        target.Position = playerPosition + Vector3.up;
    }
}

public sealed class DivineCoin : RareItemBase
{
    protected override bool AllowScp914Upgrade => true;

    public override string Id => "DivineCoin";
    public override string Name => "Divine Coin";
    public override string Description => "Flipping revives one dead player as your class or kills you.";
    public override ItemType VisualType => ItemType.Coin;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.FlippingCoin += OnFlippingCoin;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.FlippingCoin -= OnFlippingCoin;
        base.UnsubscribeEvents();
    }

    private void OnFlippingCoin(PlayerFlippingCoinEventArgs ev)
    {
        if (!Check(ev.Item.Serial))
            return;

        ev.Player.RemoveItem(ev.Item);

        if (Random.value < 0.5f)
        {
            Player dead = Player.List.Where(player => PlayerUtility.IsRealPlayer(player) && !player.IsAlive).OrderBy(_ => Random.value).FirstOrDefault();
            if (dead == null)
                return;

            RoleTypeId role = ev.Player.Role;
            Vector3 position = ev.Player.Position;
            dead.SetRole(role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);
            Timing.CallDelayed(0.25f, () =>
            {
                if (dead.IsAlive)
                    dead.Position = position + Vector3.up;
            });
        }
        else
        {
            ev.Player.Kill("Divine Coin");
        }
    }

    protected override void OnProcessingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
    {
        TryUpgradeInventory(ev, 0.5f, new RecursiveDestinyCoin());
    }
}

public sealed class RecursiveDestinyCoin : RareItemBase
{
    public override string Id => "RecursiveDestinyCoin";
    public override string Name => "Recursive Destiny Coin";
    public override string Description => "A stronger Divine Coin that revives up to three dead players as your class.";
    public override ItemType VisualType => ItemType.Coin;
    public override ItemRarity Rarity => ItemRarity.None;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.FlippingCoin += OnFlippingCoin;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.FlippingCoin -= OnFlippingCoin;
        base.UnsubscribeEvents();
    }

    private void OnFlippingCoin(PlayerFlippingCoinEventArgs ev)
    {
        if (!Check(ev.Item.Serial))
            return;

        ev.Player.RemoveItem(ev.Item);

        if (Random.value > 0.7f)
        {
            ev.Player.Kill("Recursive Destiny Coin");
            return;
        }

        Player dead = Player.List.Where(player => PlayerUtility.IsRealPlayer(player) && !player.IsAlive).OrderBy(_ => Random.value).FirstOrDefault();
        if (dead == null)
            return;

        RoleTypeId role = ev.Player.Role;
        Vector3 position = ev.Player.Position;
        dead.SetRole(role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);
        Timing.CallDelayed(0.25f, () =>
        {
            if (dead.IsAlive)
                dead.Position = position + Vector3.up;
        });
    }
}

public sealed class Autovest : RareItemBase
{
    public override string Id => "Autovest";
    public override string Name => "Autovest";
    public override string Description => "Heavy armor that reloads your unequipped guns.";
    public override ItemType VisualType => ItemType.ArmorHeavy;

    protected internal override void OnPickup(Player player, Item item)
    {
        Timing.RunCoroutine(ReloadLoop(player, item.Serial));
    }

    protected internal override void OnGranted(Player player, Item item)
    {
        Timing.RunCoroutine(ReloadLoop(player, item.Serial));
    }

    private IEnumerator<float> ReloadLoop(Player player, ushort armorSerial)
    {
        while (player != null && player.IsAlive && player.Items.Any(item => item.Serial == armorSerial))
        {
            foreach (Item item in player.Items.Where(item => item.Type.ToString().StartsWith("Gun") && item.Serial != player.CurrentItem?.Serial))
                SetFirearmAmmo(item.Serial, 1, additive: true);

            yield return Timing.WaitForSeconds(3f);
        }
    }

    internal static void SetFirearmAmmo(ushort serial, int amount, bool additive)
    {
        Item item = Player.List.SelectMany(player => player.Items).FirstOrDefault(held => held.Serial == serial);
        ItemType type = item?.Type ?? Pickup.Get(serial)?.Type ?? ItemType.None;
        bool heldFirearm = item?.Base is Firearm;
        Firearm firearm;
        if (heldFirearm)
        {
            firearm = (Firearm)item.Base;
        }
        else
        {
            if (!InventoryItemLoader.AvailableItems.TryGetValue(type, out ItemBase itemTemplate) || itemTemplate is not Firearm itemTemplateFirearm)
                return;

            firearm = itemTemplateFirearm;
        }

        MagazineModule magazine = firearm.Modules.FirstOrDefault(module => module is MagazineModule) as MagazineModule;
        if (magazine != null)
        {
            int currentAmmo = magazine.GetAmmoStoredForSerial(serial);
            byte newAmmo = (byte)Mathf.Clamp(additive ? currentAmmo + amount : amount, 0, magazine.AmmoMax);
            magazine.ServerSetInstanceAmmo(serial, newAmmo);
            return;
        }

        CylinderAmmoModule cylinder = firearm.Modules.FirstOrDefault(module => module is CylinderAmmoModule) as CylinderAmmoModule;
        if (cylinder == null)
            return;

        int currentCylinderAmmo = cylinder.GetAmmoStoredForSerial(serial);
        byte newCylinderAmmo = (byte)Mathf.Clamp(additive ? currentCylinderAmmo + amount : amount, 0, cylinder.AmmoMax);
        CylinderAmmoModule.Chamber[] chambers = CylinderAmmoModule.GetChambersArrayForSerial(serial, cylinder.AmmoMax);
        for (int i = 0; i < chambers.Length; i++)
        {
            chambers[i].ServerSyncState = i < newCylinderAmmo
                ? CylinderAmmoModule.ChamberState.Live
                : CylinderAmmoModule.ChamberState.Empty;
        }

        if (heldFirearm)
            cylinder.ServerResync();
    }
}

public sealed class ByeByeMachine : RareItemBase
{
    private readonly Dictionary<ushort, float> _lastShotProcessed = new();

    public override string Id => "ByeByeMachine";
    public override string Name => "Bye Bye Machine";
    public override string Description => "Particle Disruptor that sends hit players to a random area.";
    public override ItemType VisualType => ItemType.ParticleDisruptor;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurting += OnPlayerHurting;
        PlayerEvents.Hurt += OnPlayerHurt;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurting -= OnPlayerHurting;
        PlayerEvents.Hurt -= OnPlayerHurt;
        base.UnsubscribeEvents();
    }

    protected internal override void OnSpawned(Pickup pickup)
    {
        base.OnSpawned(pickup);
        Autovest.SetFirearmAmmo(pickup.Serial, 3, additive: false);
    }

    protected internal override void OnGranted(Player player, Item item)
    {
        Autovest.SetFirearmAmmo(item.Serial, 3, additive: false);
        Timing.RunCoroutine(RegenerateAmmo(player, item.Serial));
    }

    protected internal override void OnPickup(Player player, Item item)
    {
        Timing.RunCoroutine(RegenerateAmmo(player, item.Serial));
    }

    private IEnumerator<float> RegenerateAmmo(Player player, ushort serial)
    {
        while (player != null && player.IsAlive && player.Items.Any(item => item.Serial == serial))
        {
            yield return Timing.WaitForSeconds(15f);
            Autovest.SetFirearmAmmo(serial, 1, additive: true);
        }
    }


    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker?.CurrentItem == null || !Check(ev.Attacker.CurrentItem.Serial))
            return;

        TeleportToRandomRoom(ev.Player);
        ev.IsAllowed = false; 
    }

    private void OnPlayerHurt(PlayerHurtEventArgs ev)
    {
        if (ev.Attacker?.CurrentItem == null || !Check(ev.Attacker.CurrentItem.Serial))
            return;

        TeleportToRandomRoom(ev.Player);
    }

    private void TryTeleportShotTargets(Player shooter, ushort serial)
    {
        if (shooter == null || !Check(serial))
            return;

        if (_lastShotProcessed.TryGetValue(serial, out float lastProcessed) && Time.time - lastProcessed < 0.08f)
            return;

        _lastShotProcessed[serial] = Time.time;

        Vector3 origin = shooter.Camera.transform.position;
        Vector3 forward = shooter.Camera.transform.forward;
        bool singleShot = shooter.CurrentItem is ParticleDisruptorItem disruptor ? disruptor.SingleShotMode : true;
        float maxDistance = singleShot ? 95f : 55f;
        float coneAngle = singleShot ? 3.5f : 10f;

        List<Player> targets = Player.List
            .Where(target => target.IsAlive && target != shooter && IsInShotCone(origin, forward, target, maxDistance, coneAngle))
            .OrderBy(target => Vector3.Distance(origin, target.Position))
            .ToList();

        if (targets.Count == 0)
            return;

        IEnumerable<Player> selectedTargets = singleShot ? targets.Take(1) : targets;
        foreach (Player target in selectedTargets)
            TeleportToRandomRoom(target);
    }

    private static bool IsInShotCone(Vector3 origin, Vector3 forward, Player target, float maxDistance, float coneAngle)
    {
        Vector3 targetPosition = target.Position + Vector3.up;
        Vector3 toTarget = targetPosition - origin;
        if (toTarget.sqrMagnitude > maxDistance * maxDistance)
            return false;

        return Vector3.Angle(forward, toTarget.normalized) <= coneAngle;
    }

    private static void TeleportToRandomRoom(Player player)
    {
        List<Room> rooms = Room.List.Where(room => room.Zone != FacilityZone.Other && RoomBlacklist.IsAllowed(room)).ToList();
        if (rooms.Count == 0)
            return;

        Room room = rooms[Random.Range(0, rooms.Count)];
        Vector3 destination = room.Position + Vector3.up * 1.5f;
        ForceTeleport(player, destination);
    }

    private static void ForceTeleport(Player player, Vector3 destination)
    {
        if (player == null || !player.IsAlive)
            return;

        player.Position = destination;
        Timing.CallDelayed(0.05f, () =>
        {
            if (player != null && player.IsAlive)
                player.Position = destination;
        });
        Timing.CallDelayed(0.2f, () =>
        {
            if (player != null && player.IsAlive)
                player.Position = destination;
        });
    }
}

public sealed class Pinpointer : RareItemBase
{
    public override string Id => "Pinpointer";
    public override string Name => "Pinpointer";
    public override string Description => "A7 that deals 200 damage on hit and kills you on miss.";
    public override ItemType VisualType => ItemType.GunA7;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurting += OnPlayerHurting;
        PlayerEvents.PlacedBulletHole += OnPlacedBulletHole;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurting -= OnPlayerHurting;
        PlayerEvents.PlacedBulletHole -= OnPlacedBulletHole;
        base.UnsubscribeEvents();
    }

    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker?.CurrentItem == null || !Check(ev.Attacker.CurrentItem.Serial) || ev.DamageHandler is not FirearmDamageHandler firearmDamage)
            return;

        firearmDamage.Damage = 200f;
    }

    private void OnPlacedBulletHole(PlayerPlacedBulletHoleEventArgs ev)
    {
        if (ev.Player.CurrentItem != null && Check(ev.Player.CurrentItem.Serial))
            ev.Player.Kill("Pinpointer missed");
    }
}

public sealed class RealScp207 : RareItemBase
{
    protected override bool AllowScp914Upgrade => true;

    public override string Id => "RealScp207";
    public override string Name => "Real SCP-207";
    public override string Description => "Grants 3x SCP-207 and a strong movement boost.";
    public override ItemType VisualType => ItemType.SCP207;

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        ApplyEffectByName(player, "Scp207", 3, 999f);
        ApplyEffectByName(player, "MovementBoost", 100, 999f);
    }

    protected override void OnProcessingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
    {
        TryUpgradeInventory(ev, 0.25f, new RealestScp207());
    }
}

public sealed class RealestScp207 : RareItemBase
{
    public override string Id => "RealestScp207";
    public override string Name => "Realest SCP-207";
    public override string Description => "A stronger Real SCP-207.";
    public override ItemType VisualType => ItemType.SCP207;
    public override ItemRarity Rarity => ItemRarity.None;

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        ApplyEffectByName(player, "Scp207", 4, 999f);
        ApplyEffectByName(player, "MovementBoost", 100, 999f);
    }
}

public sealed class RealAntiScp207 : RareItemBase
{
    private static readonly HashSet<int> ProtectedPlayers = new();
    protected override bool AllowScp914Upgrade => true;

    public override string Id => "RealAntiScp207";
    public override string Name => "Real Anti SCP-207";
    public override string Description => "Grants Anti SCP-207 and 25% damage reduction.";
    public override ItemType VisualType => ItemType.AntiSCP207;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurting += OnPlayerHurting;
        PlayerEvents.Dying += OnPlayerDying;
        ServerEvents.RoundStarted += OnRoundStarted;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurting -= OnPlayerHurting;
        PlayerEvents.Dying -= OnPlayerDying;
        ServerEvents.RoundStarted -= OnRoundStarted;
        base.UnsubscribeEvents();
    }

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        ApplyEffectByName(player, "AntiScp207", 3, 999f);
        ProtectedPlayers.Add(player.PlayerId);
    }

    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker?.Role == RoleTypeId.Scp173 && ev.DamageHandler is StandardDamageHandler scp173Damage)
        {
            scp173Damage.Damage = Mathf.Max(scp173Damage.Damage, 10000f);
            return;
        }

        if (ProtectedPlayers.Contains(ev.Player.PlayerId) && ev.DamageHandler is StandardDamageHandler standardDamage)
            standardDamage.Damage *= 0.75f;
    }

    private static void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        ProtectedPlayers.Remove(ev.Player.PlayerId);
    }

    private static void OnRoundStarted()
    {
        ProtectedPlayers.Clear();
    }

    protected override void OnProcessingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
    {
        TryUpgradeInventory(ev, 0.25f, new PaladinsElixir());
    }
}

public sealed class RealestAntiScp207 : RareItemBase
{
    private static readonly HashSet<int> ProtectedPlayers = new();

    public override string Id => "RealestAntiScp207";
    public override string Name => "Realest Anti SCP-207";
    public override string Description => "A stronger Real Anti SCP-207 with 40% damage reduction.";
    public override ItemType VisualType => ItemType.AntiSCP207;
    public override ItemRarity Rarity => ItemRarity.None;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurting += OnPlayerHurting;
        PlayerEvents.Dying += OnPlayerDying;
        ServerEvents.RoundStarted += OnRoundStarted;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurting -= OnPlayerHurting;
        PlayerEvents.Dying -= OnPlayerDying;
        ServerEvents.RoundStarted -= OnRoundStarted;
        base.UnsubscribeEvents();
    }

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        ApplyEffectByName(player, "AntiScp207", 6, 999f);
        ProtectedPlayers.Add(player.PlayerId);
    }

    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker?.Role == RoleTypeId.Scp173 && ev.DamageHandler is StandardDamageHandler scp173Damage)
        {
            scp173Damage.Damage = Mathf.Max(scp173Damage.Damage, 10000f);
            return;
        }

        if (ProtectedPlayers.Contains(ev.Player.PlayerId) && ev.DamageHandler is StandardDamageHandler standardDamage)
            standardDamage.Damage *= 0.6f;
    }

    private static void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        ProtectedPlayers.Remove(ev.Player.PlayerId);
    }

    private static void OnRoundStarted()
    {
        ProtectedPlayers.Clear();
    }
}

public sealed class WarpHighExplosiveGrenade : RareItemBase
{
    public override string Id => "WarpHE";
    public override string Name => "Warp High Explosive Grenade";
    public override string Description => "A grenade that teleports to a random enemy when thrown.";
    public override ItemType VisualType => ItemType.GrenadeHE;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.ThrewProjectile += OnThrewProjectile;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.ThrewProjectile -= OnThrewProjectile;
        base.UnsubscribeEvents();
    }

    private void OnThrewProjectile(PlayerThrewProjectileEventArgs ev)
    {
        if (!Check(ev.ThrowableItem.Serial))
            return;

        List<Player> enemies = Player.List
            .Where(player => PlayerUtility.IsRealPlayer(player) && player.IsAlive && player != ev.Player && IsWarpEnemy(ev.Player, player))
            .ToList();
        if (enemies.Count == 0)
            return;

        Player target = enemies[Random.Range(0, enemies.Count)];
        ev.Projectile.Base.transform.position = target.Position + Vector3.up;
    }

    private static bool IsWarpEnemy(Player thrower, Player target)
    {
        Team throwerTeam = thrower.Role.GetTeam();
        Team targetTeam = target.Role.GetTeam();

        if (targetTeam == Team.Dead || targetTeam == Team.OtherAlive || targetTeam == Team.Flamingos)
            return false;

        if (throwerTeam == Team.SCPs)
            return targetTeam != Team.SCPs;

        if (targetTeam == Team.SCPs)
            return true;

        bool throwerFoundation = throwerTeam is Team.FoundationForces or Team.Scientists;
        bool targetFoundation = targetTeam is Team.FoundationForces or Team.Scientists;
        bool throwerChaosSide = throwerTeam is Team.ChaosInsurgency or Team.ClassD;
        bool targetChaosSide = targetTeam is Team.ChaosInsurgency or Team.ClassD;

        return (throwerFoundation && targetChaosSide) || (throwerChaosSide && targetFoundation);
    }
}

public sealed class ClusterGrenade : RareItemBase
{
    protected override bool AllowScp914Upgrade => true;

    public override string Id => "ClusterGrenade";
    public override string Name => "Cluster Grenade";
    public override string Description => "Explodes, then spreads multiple grenades over a large distance.";
    public override ItemType VisualType => ItemType.GrenadeHE;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.ThrewProjectile += OnThrewProjectile;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.ThrewProjectile -= OnThrewProjectile;
        base.UnsubscribeEvents();
    }

    private void OnThrewProjectile(PlayerThrewProjectileEventArgs ev)
    {
        if (!Check(ev.ThrowableItem.Serial))
            return;

        Timing.CallDelayed(3.2f, () =>
        {
            Vector3 center = ev.Projectile.Base.transform.position;
            for (int i = 0; i < 8; i++)
            {
                Vector2 offset = Random.insideUnitCircle * 8f;
                ExplosiveGrenadeProjectile.SpawnActive(center + new Vector3(offset.x, 1f, offset.y), ItemType.GrenadeHE, ev.Player, 1.5f);
            }
        });
    }

    protected override void OnProcessingInventoryItem(Scp914ProcessingInventoryItemEventArgs ev)
    {
        TryUpgradeInventory(ev, 0.005f, new PocketNuke());
    }
}

public sealed class PocketNuke : RedItemBase
{
    private static readonly HashSet<int> IrradiatedPlayers = new();

    public override string Id => "PocketNuke";
    public override string Name => "Pocket Nuke";
    public override string Description => "Blows up an entire zone and irradiates everyone in it until SCP-500 cures them.";
    public override ItemType VisualType => ItemType.GrenadeHE;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.ThrewProjectile += OnThrewProjectile;
        PlayerEvents.UsedItem += OnUsedItemGlobal;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.ThrewProjectile -= OnThrewProjectile;
        PlayerEvents.UsedItem -= OnUsedItemGlobal;
        base.UnsubscribeEvents();
    }

    private void OnThrewProjectile(PlayerThrewProjectileEventArgs ev)
    {
        if (!Check(ev.ThrowableItem.Serial))
            return;

        Timing.CallDelayed(3.1f, () =>
        {
            Vector3 position = ev.Projectile.Base.transform.position;
            FacilityZone zone = GetNearestZone(position);
            SpawnExplosion(position, ev.Player);
            foreach (Player target in Player.List.Where(player => PlayerUtility.IsRealPlayer(player) && player.IsAlive && GetNearestZone(player.Position) == zone))
            {
                IrradiatedPlayers.Add(target.PlayerId);
                ApplyFirstEffectByName(target, new[] { "Irradiated", "Poisoned", "Burned" }, 1, 999f);
                Timing.RunCoroutine(IrradiationLoop(target.PlayerId));
            }
        });
    }

    private static IEnumerator<float> IrradiationLoop(int playerId)
    {
        while (IrradiatedPlayers.Contains(playerId))
        {
            Player player = Player.List.FirstOrDefault(target => target.PlayerId == playerId);
            if (player == null || !player.IsAlive)
                yield break;

            player.ReferenceHub.playerStats.DealDamage(new CustomReasonDamageHandler("Irradiation", player.MaxHealth * 0.1f));
            yield return Timing.WaitForSeconds(1f);
        }
    }

    private static void OnUsedItemGlobal(PlayerUsedItemEventArgs ev)
    {
        if (ev.UsableItem.Type == ItemType.SCP500)
            IrradiatedPlayers.Remove(ev.Player.PlayerId);
    }

    private static FacilityZone GetNearestZone(Vector3 position)
    {
        Room room = Room.List.OrderBy(room => (room.Position - position).sqrMagnitude).FirstOrDefault();
        return room?.Zone ?? FacilityZone.Other;
    }
}

public sealed class Tazer : RareItemBase
{
    public override string Id => "Tazer";
    public override string Name => "Tazer";
    public override string Description => "COM-18 that gives shot enemies the tazed status effect.";
    public override ItemType VisualType => ItemType.GunCOM18;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurt += OnPlayerHurt;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurt -= OnPlayerHurt;
        base.UnsubscribeEvents();
    }

    private void OnPlayerHurt(PlayerHurtEventArgs ev)
    {
        if (ev.Attacker?.CurrentItem != null && Check(ev.Attacker.CurrentItem.Serial))
            ApplyFirstEffectByName(ev.Player, new[] { "Tazed", "Stained", "Disabled" }, 1, 5f);
    }
}

public sealed class Peacemaker : RareItemBase
{
    public override string Id => "Peacemaker";
    public override string Name => "Peacemaker";
    public override string Description => "COM-18 that converts enemies to your class, but heals SCPs at your health cost.";
    public override ItemType VisualType => ItemType.GunCOM18;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurting += OnPlayerHurting;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurting -= OnPlayerHurting;
        base.UnsubscribeEvents();
    }

    protected internal override void OnSpawned(Pickup pickup)
    {
        base.OnSpawned(pickup);
        Autovest.SetFirearmAmmo(pickup.Serial, 3, additive: false);
    }

    protected internal override void OnGranted(Player player, Item item)
    {
        Autovest.SetFirearmAmmo(item.Serial, 3, additive: false);
        Timing.RunCoroutine(RegenerateAmmo(player, item.Serial));
    }

    protected internal override void OnPickup(Player player, Item item)
    {
        Timing.RunCoroutine(RegenerateAmmo(player, item.Serial));
    }

    private IEnumerator<float> RegenerateAmmo(Player player, ushort serial)
    {
        while (player != null && player.IsAlive && player.Items.Any(item => item.Serial == serial))
        {
            yield return Timing.WaitForSeconds(20f);
            Autovest.SetFirearmAmmo(serial, 1, additive: true);
        }
    }

    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker?.CurrentItem == null || !Check(ev.Attacker.CurrentItem.Serial) || ev.DamageHandler is not FirearmDamageHandler)
            return;

        if (SameTeam(ev.Attacker, ev.Player))
        {
            ev.IsAllowed = false;
            return;
        }

        ev.IsAllowed = false;

        if (IsScp(ev.Player))
        {
            ev.Player.Health = Mathf.Min(ev.Player.MaxHealth + 200f, ev.Player.Health + 220f);
            ev.Attacker.Health = Mathf.Max(1f, ev.Attacker.Health - 40f);
            return;
        }

        RoleTypeId role = ev.Attacker.Role;
        Vector3 position = ev.Player.Position;
        ev.Player.SetRole(role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);
        Timing.CallDelayed(0.25f, () =>
        {
            if (ev.Player.IsAlive)
                ev.Player.Position = position;
        });
    }
}

public sealed class HomecookedDinner : RareItemBase
{
    public override string Id => "HomecookedDinner";
    public override string Name => "Homecooked Dinner";
    public override string Description => "A medkit that grants large AHP, Invigorated, and Manic.";
    public override ItemType VisualType => ItemType.Medkit;

    protected internal override void OnUsedItem(Player player, UsableItem item)
    {
        if (!Check(item.Serial))
            return;

        player.ArtificialHealth = Mathf.Max(player.ArtificialHealth, 280f);
        ApplyEffectByName(player, "Invigorated", 1, 30f);
        ApplyEffectByName(player, "Manic", 1, 30f);
    }
}

public sealed class PaddedArmour : RareItemBase
{
    public override string Id => "PaddedArmour";
    public override string Name => "Padded Armour";
    public override string Description => "Armor that removes your footsteps.";
    public override ItemType VisualType => ItemType.ArmorCombat;

    protected internal override void OnPickup(Player player, Item item)
    {
        ApplyFirstEffectByName(player, new[] { "SilentWalk", "SilentWalking" }, 1, 999f);
    }

    protected internal override void OnGranted(Player player, Item item)
    {
        ApplyFirstEffectByName(player, new[] { "SilentWalk", "SilentWalking" }, 1, 999f);
    }
}

public sealed class AnomalousTracker : RareItemBase
{
    public override string Id => "AnomalousTracker";
    public override string Name => "Anomalous Tracker";
    public override string Description => "Radio that reports whether SCPs are nearby and their distance.";
    public override ItemType VisualType => ItemType.Radio;

    protected internal override void OnPickup(Player player, Item item)
    {
        Timing.RunCoroutine(TrackerLoop(player, item.Serial));
    }

    protected internal override void OnGranted(Player player, Item item)
    {
        Timing.RunCoroutine(TrackerLoop(player, item.Serial));
    }

    private IEnumerator<float> TrackerLoop(Player player, ushort serial)
    {
        while (player != null && player.IsAlive && player.Items.Any(item => item.Serial == serial))
        {
            if (player.CurrentItem?.Serial == serial)
            {
                Player nearestScp = Player.List
                    .Where(target => PlayerUtility.IsRealPlayer(target) && IsScp(target))
                    .OrderBy(target => (target.Position - player.Position).sqrMagnitude)
                    .FirstOrDefault();

                if (nearestScp != null)
                {
                    float distance = Vector3.Distance(player.Position, nearestScp.Position);
                    PlayerDisplay.Get(player).ShowHint(new DynamicHint
                    {
                        Text = $"<color=#0070DD>SCP detected: {Mathf.RoundToInt(distance)}m</color>"
                    }, 1.2f);
                }
            }

            yield return Timing.WaitForSeconds(2f);
        }
    }
}
