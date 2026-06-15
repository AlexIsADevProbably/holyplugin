using System.Collections.Generic;
using System.Linq;
using InventorySystem;
using InventorySystem.Items;
using InventorySystem.Items.Firearms;
using InventorySystem.Items.Firearms.Modules;
using InventorySystem.Items.Jailbird;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MapGeneration;
using Mayhem.CustomItems.Rare;
using Mayhem.Utilities;
using MEC;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;
using Utils;
using JailbirdMessageType = InventorySystem.Items.Jailbird.JailbirdMessageType;
using MicroHIDEnergyManager = InventorySystem.Items.MicroHID.Modules.EnergyManagerModule;
using MicroHIDItemBase = InventorySystem.Items.MicroHID.MicroHIDItem;
using PrimitiveFlags = AdminToys.PrimitiveFlags;
using Random = UnityEngine.Random;

namespace Mayhem.CustomItems.Red;

public sealed class Hellfire : RedItemBase
{
    private const float BubbleRadius = 4.5f;
    private const float BubbleDuration = 8f;
    private const float SurfaceBubbleCooldown = 0.75f;
    private readonly Dictionary<int, HellfireAttachedBubble> _attachedBubbles = new();
    private readonly Dictionary<ushort, Vector3> _lastBubbleCenter = new();
    private readonly Dictionary<ushort, float> _lastBubbleTime = new();
    private readonly HashSet<ushort> _regenerating = new();

    public override string Id => "Hellfire";
    public override string Name => "Hellfire";
    public override string Description => "Logicer that spawns a burning damage field where enemies are shot.";
    public override ItemType VisualType => ItemType.GunLogicer;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurt += OnPlayerHurt;
        PlayerEvents.PlacedBulletHole += OnPlacedBulletHole;
        PlayerEvents.PlacedBlood += OnPlacedBlood;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurt -= OnPlayerHurt;
        PlayerEvents.PlacedBulletHole -= OnPlacedBulletHole;
        PlayerEvents.PlacedBlood -= OnPlacedBlood;
        base.UnsubscribeEvents();
    }

    protected internal override void OnGranted(Player player, Item item)
    {
        StartRegeneration(item.Serial);
    }

    protected internal override void OnPickup(Player player, Item item)
    {
        StartRegeneration(item.Serial);
    }

    private void StartRegeneration(ushort serial)
    {
        if (!_regenerating.Add(serial))
            return;

        Timing.RunCoroutine(RegenerateAmmo(serial));
    }

    private IEnumerator<float> RegenerateAmmo(ushort serial)
    {
        while (Player.List.Any(player => player.IsAlive && player.Items.Any(item => item.Serial == serial)))
        {
            yield return Timing.WaitForSeconds(1f);
            Autovest.SetFirearmAmmo(serial, 5, additive: true);
        }

        _regenerating.Remove(serial);
    }

    private void OnPlayerHurt(PlayerHurtEventArgs ev)
    {
        if (ev.Attacker?.CurrentItem == null || !Check(ev.Attacker.CurrentItem.Serial))
            return;

        TrySpawnAttachedBubble(ev.Attacker, ev.Player);
    }

    private void OnPlacedBulletHole(PlayerPlacedBulletHoleEventArgs ev)
    {
        if (ev.Player.CurrentItem == null || !Check(ev.Player.CurrentItem.Serial))
            return;

        TrySpawnSurfaceBubble(ev.Player, ev.HitPosition + Vector3.up * 0.15f);
    }

    private void OnPlacedBlood(PlayerPlacedBloodEventArgs ev)
    {
        if (ev.Attacker?.CurrentItem == null || !Check(ev.Attacker.CurrentItem.Serial))
            return;

        TrySpawnAttachedBubble(ev.Attacker, ev.Player);
    }

    private void TrySpawnAttachedBubble(Player owner, Player target)
    {
        if (target == null || !target.IsAlive)
            return;

        if (_attachedBubbles.TryGetValue(target.PlayerId, out HellfireAttachedBubble active))
        {
            active.Owner = owner;
            active.ExpiresAt = Time.time + BubbleDuration;
            return;
        }

        HellfireAttachedBubble bubble = new()
        {
            Owner = owner,
            Target = target,
            ExpiresAt = Time.time + BubbleDuration
        };

        _attachedBubbles[target.PlayerId] = bubble;
        Timing.RunCoroutine(AttachedHellfireBubble(target.PlayerId, bubble));
    }

    private void TrySpawnSurfaceBubble(Player owner, Vector3 center)
    {
        ushort serial = owner.CurrentItem?.Serial ?? 0;
        if (_lastBubbleTime.TryGetValue(serial, out float lastTime) &&
            _lastBubbleCenter.TryGetValue(serial, out Vector3 lastCenter) &&
            Time.time - lastTime < SurfaceBubbleCooldown &&
            Vector3.Distance(lastCenter, center) < 1.5f)
        {
            return;
        }

        _lastBubbleTime[serial] = Time.time;
        _lastBubbleCenter[serial] = center;
        Timing.RunCoroutine(SurfaceHellfireBubble(center, owner));
    }

    private IEnumerator<float> AttachedHellfireBubble(int targetId, HellfireAttachedBubble active)
    {
        Transform parent = active.Target.ReferenceHub.transform;
        LightSourceToy light = LightSourceToy.Create(new Vector3(0f, 1f, 0f), Quaternion.identity, Vector3.one, parent, false);
        light.Color = new Color32(0xFF, 0x78, 0x00, 0xFF);
        light.Intensity = 3f;
        light.Range = 7f;
        light.ShadowType = LightShadows.None;
        light.Spawn();

        PrimitiveObjectToy bubble = PrimitiveObjectToy.Create(new Vector3(0f, 1f, 0f), Quaternion.identity, Vector3.one * BubbleRadius, parent, false);
        bubble.Type = PrimitiveType.Sphere;
        bubble.Color = new Color(1f, 0.35f, 0f, 0.24f);
        bubble.Flags = PrimitiveFlags.Visible;
        bubble.Spawn();

        while (active.Target != null && active.Target.IsAlive && Time.time < active.ExpiresAt)
        {
            DamageHellfireTargets(active.Target.Position + Vector3.up, active.Owner);
            yield return Timing.WaitForSeconds(1f);
        }

        light.Destroy();
        bubble.Destroy();
        _attachedBubbles.Remove(targetId);
    }

    private IEnumerator<float> SurfaceHellfireBubble(Vector3 center, Player owner)
    {
        LightSourceToy light = LightSourceToy.Create(center, null, false);
        light.Color = new Color32(0xFF, 0x78, 0x00, 0xFF);
        light.Intensity = 3f;
        light.Range = 7f;
        light.ShadowType = LightShadows.None;
        light.Spawn();

        PrimitiveObjectToy bubble = PrimitiveObjectToy.Create(center, Quaternion.identity, Vector3.one * (BubbleRadius), null, false);
        bubble.Type = PrimitiveType.Sphere;
        bubble.Color = new Color(1f, 0.35f, 0f, 0.24f);
        bubble.Flags = PrimitiveFlags.Visible;
        bubble.Spawn();

        for (int i = 0; i < 8; i++)
        {
            DamageHellfireTargets(center, owner);
            yield return Timing.WaitForSeconds(1f);
        }

        light.Destroy();
        bubble.Destroy();
    }

    private void DamageHellfireTargets(Vector3 center, Player owner)
    {
        foreach (Player target in AlivePlayersNear(center, BubbleRadius))
        {
            if (SameTeam(owner, target))
                continue;

            ApplyFirstEffectByName(target, new[] { "Burned" }, 1, 4f);
            target.ReferenceHub.playerStats.DealDamage(new CustomReasonDamageHandler("Hellfire", 11f));
        }
    }

    private sealed class HellfireAttachedBubble
    {
        internal Player Owner;
        internal Player Target;
        internal float ExpiresAt;
    }
}

public sealed class MayhemCoin : RedItemBase
{
    private static float _nextUseTime;

    public override string Id => "MayhemCoin";
    public override string Name => "Mayhem Coin";
    public override string Description => "Shuffles alive players' classes, locations, items, and effects.";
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
        if (!Check(ev.Item.Serial) || Time.time < _nextUseTime)
            return;

        _nextUseTime = Time.time + 300f;
        List<Player> players = Player.List.Where(player => PlayerUtility.IsRealPlayer(player) && player.IsAlive).ToList();
        List<Vector3> positions = players.Select(player => player.Position).OrderBy(_ => Random.value).ToList();
        List<RoleTypeId> roles = players.Select(player => (RoleTypeId)player.Role).OrderBy(_ => Random.value).ToList();
        List<List<ItemType>> inventories = players.Select(player => player.Items.Select(item => item.Type).ToList()).OrderBy(_ => Random.value).ToList();

        for (int i = 0; i < players.Count; i++)
        {
            Player player = players[i];
            Vector3 position = positions[i];
            List<ItemType> items = inventories[i];
            player.SetRole(roles[i], RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);

            Timing.CallDelayed(0.3f, () =>
            {
                if (!player.IsAlive)
                    return;

                player.Position = position + Vector3.up;
                player.ClearInventory();
                foreach (ItemType item in items)
                    player.AddItem(item);

                ApplyRandomMayhemEffect(player);
            });
        }
    }

    private static void ApplyRandomMayhemEffect(Player player)
    {
        string[] effects =
        {
            "MovementBoost", "Scp207", "AntiScp207", "Invigorated", "Vitality", "Sinkhole", "SilentWalk", "Burned", "Tazed", "Manic"
        };

        ApplyEffectByName(player, effects[Random.Range(0, effects.Length)], (byte)Random.Range(1, 6), 20f);
    }
}

public sealed class HellsReckoning : RedItemBase
{
    private const int MaxCharges = 3;
    private static readonly Dictionary<int, int> Charges = new();
    private static readonly Dictionary<int, float> ActiveUntil = new();
    private static readonly HashSet<int> Rewarded = new();

    public override string Id => "HellsReckoning";
    public override string Name => "Hell's Reckoning";
    public override string Description => "Jailbird that grants huge power for two minutes. Kill an SCP before it claims you.";
    public override ItemType VisualType => ItemType.Jailbird;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.Hurting += OnPlayerHurting;
        PlayerEvents.Dying += OnPlayerDying;
        PlayerEvents.InteractingDoor += OnInteractingDoor;
        ServerEvents.RoundStarted += OnRoundStarted;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.Hurting -= OnPlayerHurting;
        PlayerEvents.Dying -= OnPlayerDying;
        PlayerEvents.InteractingDoor -= OnInteractingDoor;
        ServerEvents.RoundStarted -= OnRoundStarted;
        base.UnsubscribeEvents();
    }

    public static void HandleJailbirdMessage(Player player, JailbirdMessageType message)
    {
        if (player?.CurrentItem == null || CustomItemHandler.GetCustomForItem(player.CurrentItem.Serial)?.Id != "HellsReckoning")
            return;

        if (message != JailbirdMessageType.AttackPerformed && message != JailbirdMessageType.ChargeFailed)
            return;

        Charges[player.PlayerId] = Charges.GetValueOrDefault(player.PlayerId, MaxCharges) - 1;
        if (Charges[player.PlayerId] > 0)
            return;

    }

    protected internal override void OnPickup(Player player, Item item)
    {
        Activate(player);
    }
    
    private static void Activate(Player player)
    {
        Charges[player.PlayerId] = MaxCharges;
        ActiveUntil[player.PlayerId] = Time.time + 120f;
        Rewarded.Remove(player.PlayerId);
        ApplyEffectByName(player, "Scp207", 3, 120f);
        Timing.RunCoroutine(ReckoningTimer(player.PlayerId));
    }

    private static IEnumerator<float> ReckoningTimer(int playerId)
    {
        float speed = 0f;
        while (ActiveUntil.TryGetValue(playerId, out float endTime) && Time.time < endTime)
        {
            Player player = Player.List.FirstOrDefault(target => target.PlayerId == playerId);
            if (player == null || !player.IsAlive)
                yield break;

            ApplyEffectByName(player, "MovementBoost", (byte)Mathf.Clamp(speed, 0f, 200f), 2f);
            speed = Mathf.Min(200f, speed + 1f);
            if (speed > 121)
            {
                RemoveReckoning(player);
                player.Kill("Not in time.");
            }
            yield return Timing.WaitForSeconds(1f);
        }
    }

    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker != null && ActiveUntil.ContainsKey(ev.Attacker.PlayerId) && ev.DamageHandler is StandardDamageHandler outgoing)
            outgoing.Damage *= 6f;

        if (ActiveUntil.ContainsKey(ev.Player.PlayerId) && ev.DamageHandler is StandardDamageHandler incoming)
            incoming.Damage *= 0.15f;
    }

    private void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        ActiveUntil.Remove(ev.Player.PlayerId);
        Charges.Remove(ev.Player.PlayerId);
        Rewarded.Remove(ev.Player.PlayerId);

        if (ev.Attacker == null || !ActiveUntil.ContainsKey(ev.Attacker.PlayerId) || !IsScp(ev.Player))
            return;

        Rewarded.Add(ev.Attacker.PlayerId);
        ActiveUntil.Remove(ev.Attacker.PlayerId);
        Charges.Remove(ev.Attacker.PlayerId);

        CustomItem reward = CustomItemHandler.RegisteredItems
            .Where(item => item.Rarity == ItemRarity.None && item.Id != Id && item is not RedItemBase)
            .OrderBy(_ => Random.value)
            .FirstOrDefault();

        reward?.GrantItem(ev.Attacker);
    }

    private static void OnRoundStarted()
    {
        Charges.Clear();
        ActiveUntil.Clear();
        Rewarded.Clear();
    }

    private void OnInteractingDoor(PlayerInteractingDoorEventArgs ev)
    {
        if (ev.Player.CurrentItem == null || !Check(ev.Player.CurrentItem.Serial))
            return;

        if (ev.Door is BreakableDoor breakableDoor)
            breakableDoor.IsBroken = true;
        else
            ev.Door.IsOpened = true;
    }

    private static void RemoveReckoning(Player player)
    {
        foreach (Item item in player.Items.Where(held => CustomItemHandler.GetCustomForItem(held.Serial)?.Id == "HellsReckoning").ToList())
            player.RemoveItem(item);
    }
}

public sealed class PaladinsElixir : RedItemBase
{
    private static readonly HashSet<int> ProtectedPlayers = new();

    public override string Id => "PaladinsElixir";
    public override string Name => "Paladin's Elixir";
    public override string Description => "Grants two Anti Colas and 87.5% global damage reduction.";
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

        ApplyEffectByName(player, "AntiScp207", 2, 999f);
        ProtectedPlayers.Add(player.PlayerId);
    }

    private void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ProtectedPlayers.Contains(ev.Player.PlayerId) && ev.DamageHandler is StandardDamageHandler damage)
            damage.Damage *= 0.125f;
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

public sealed class ScroogeGrenade : RedItemBase
{
    public override string Id => "ScroogeGrenade";
    public override string Name => "Scrooge Grenade";
    public override string Description => "Spawns five non-admin custom items after exploding.";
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
            List<CustomItem> pool = CustomItemHandler.RegisteredItems
                .Where(item => item.Rarity != ItemRarity.None)
                .ToList();

            for (int i = 0; i < 5 && pool.Count > 0; i++)
            {
                CustomItem item = pool[Random.Range(0, pool.Count)];
                Vector2 offset = Random.insideUnitCircle * 2f;
                item.SpawnItem(center + new Vector3(offset.x, 1f, offset.y));
            }
        });
    }
}

public sealed class DubstepGun : RedItemBase
{
    private static readonly Dictionary<int, float> LastKill = new();

    public override string Id => "DubstepGun";
    public override string Name => "Dubstep Gun";
    public override string Description => "Micro HID that feeds on kills. Wait too long and the dubstep wins.";
    public override ItemType VisualType => ItemType.MicroHID;

    protected internal override void SubscribeEvents()
    {
        PlayerEvents.ChangedItem += OnChangedItem;
        PlayerEvents.Dying += OnPlayerDying;
        base.SubscribeEvents();
    }

    protected internal override void UnsubscribeEvents()
    {
        PlayerEvents.ChangedItem -= OnChangedItem;
        PlayerEvents.Dying -= OnPlayerDying;
        base.UnsubscribeEvents();
    }

    private void OnChangedItem(PlayerChangedItemEventArgs ev)
    {
        if (ev.NewItem != null && Check(ev.NewItem.Serial))
        {
            LastKill[ev.Player.PlayerId] = Time.time;
            Timing.RunCoroutine(DubstepDrain(ev.Player, ev.NewItem.Serial));
        }
    }

    private IEnumerator<float> DubstepDrain(Player player, ushort serial)
    {
        while (player != null && player.IsAlive && player.CurrentItem?.Serial == serial)
        {
            player.Health = Mathf.Max(1f, player.Health - 2f);

            if (Time.time - LastKill.GetValueOrDefault(player.PlayerId, Time.time) > 45f)
            {
                player.Kill("Could not handle the dubstep");
                yield break;
            }

            yield return Timing.WaitForSeconds(1f);
        }
    }

    private void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        if (ev.Attacker?.CurrentItem != null && Check(ev.Attacker.CurrentItem.Serial))
        {
            LastKill[ev.Attacker.PlayerId] = Time.time;
            RestoreMicroCharge(ev.Attacker);
            ev.Attacker.Health = Mathf.Min(ev.Attacker.MaxHealth, ev.Attacker.Health + 35f);
        }
    }

    private static void RestoreMicroCharge(Player player)
    {
        if (player.CurrentItem?.Base is not MicroHIDItemBase microHid)
            return;

        float currentEnergy = MicroHIDEnergyManager.GetEnergy(player.CurrentItem.Serial);
        microHid.EnergyManager.ServerSetEnergy(player.CurrentItem.Serial, Mathf.Min(1f, currentEnergy + 0.35f));
    }
}

public sealed class SonicSurge : RedItemBase
{
    private static readonly Dictionary<int, byte> SpeedStacks = new();

    public override string Id => "SonicSurge";
    public override string Name => "Sonic Surge";
    public override string Description => "AK that grants +2% movement speed each time you shoot an enemy.";
    public override ItemType VisualType => ItemType.GunAK;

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
        if (ev.Attacker?.CurrentItem == null || !Check(ev.Attacker.CurrentItem.Serial) || SameTeam(ev.Attacker, ev.Player))
            return;

        byte speed = (byte)Mathf.Clamp(SpeedStacks.GetValueOrDefault(ev.Attacker.PlayerId, (byte)0) + 2, 0, 200);
        SpeedStacks[ev.Attacker.PlayerId] = speed;
        ApplyEffectByName(ev.Attacker, "MovementBoost", speed, 999f);
    }
}
