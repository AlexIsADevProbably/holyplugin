using System;
using System.Collections.Generic;
using System.Linq;
using CustomPlayerEffects;
using HintServiceMeow.Core.Extension;
using HintServiceMeow.Core.Utilities;
using HintServiceMeow.Core.Models.Hints;
using HintServiceMeow.UI.Utilities;
using LabApi.Events.Arguments.PlayerEvents;
using LabApi.Events.Handlers;
using LabApi.Features.Wrappers;
using MapGeneration;
using Mayhem.Utilities;
using MEC;
using PlayerRoles;
using PlayerStatsSystem;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Mayhem.Effects;

public static class RegularConsumableEffects
{
    private const int RegularConsumableGroupSize = 8;
    private const float PainkillerNoEffectChance = 0.15f;
    private const float AdrenalineNoEffectChance = 0.15f;
    private const int MaxMedicalEffectRollDepth = 2;

    private static readonly Dictionary<int, float> AllDamageReduction = new();
    private static readonly Dictionary<int, float> BodyDamageReduction = new();
    private static readonly Dictionary<int, float> NegativeEffectReduction = new();
    private static readonly Dictionary<int, CoroutineHandle> HerdCoroutines = new();
    private static readonly Dictionary<int, CoroutineHandle> IrradiationCoroutines = new();
    private static readonly Dictionary<int, float> TurboDrunkUntil = new();

    public static void Register()
    {
        ServerEvents.RoundStarted += OnRoundStarted;
        PlayerEvents.UsedItem += OnUsedItem;
        PlayerEvents.Hurting += OnPlayerHurting;
        PlayerEvents.Dying += OnPlayerDying;
    }

    public static void Unregister()
    {
        ServerEvents.RoundStarted -= OnRoundStarted;
        PlayerEvents.UsedItem -= OnUsedItem;
        PlayerEvents.Hurting -= OnPlayerHurting;
        PlayerEvents.Dying -= OnPlayerDying;
    }

    private static void OnRoundStarted()
    {
        AllDamageReduction.Clear();
        BodyDamageReduction.Clear();
        NegativeEffectReduction.Clear();
        HerdCoroutines.Clear();
        IrradiationCoroutines.Clear();
        TurboDrunkUntil.Clear();

        ItemType[] consumables = { ItemType.Painkillers, ItemType.SCP500, ItemType.Adrenaline };
        List<Room> validRooms = Room.List
            .Where(room =>
                room.Zone == FacilityZone.LightContainment ||
                room.Zone == FacilityZone.HeavyContainment ||
                room.Zone == FacilityZone.Entrance)
            .Where(RoomBlacklist.IsAllowed)
            .ToList();

        foreach (Room room in validRooms)
        {
            ItemType itemType = consumables[Random.Range(0, consumables.Length)];
            SpawnConsumableGroup(itemType, room.Position);
        }
    }

    private static void SpawnConsumableGroup(ItemType itemType, Vector3 center)
    {
        for (int i = 0; i < RegularConsumableGroupSize; i++)
        {
            Vector2 offset = Random.insideUnitCircle * 1.75f;
            Pickup pickup = Pickup.Create(itemType, center + new Vector3(offset.x, 1.25f, offset.y));
            pickup.Spawn();
        }
    }

    private static void OnUsedItem(PlayerUsedItemEventArgs ev)
    {
        switch (ev.UsableItem.Type)
        {
            case ItemType.Painkillers:
                ShowConsumableHint(ev.Player, "Painkillers", UsePainkillers(ev.Player));
                break;
            case ItemType.SCP500:
                ShowConsumableHint(ev.Player, "SCP-500", UseScp500(ev.Player));
                break;
            case ItemType.Adrenaline:
                ShowConsumableHint(ev.Player, "Adrenaline", UseAdrenaline(ev.Player));
                break;
        }
    }

    private static string UsePainkillers(Player player)
    {
        if (Random.value < PainkillerNoEffectChance)
            return "Nothing happened";

        if (Random.value < 0.01f)
        {
            player.Kill("Bad painkillers");
            return "Bad painkillers";
        }

        byte currentSpeed = GetEffectIntensity(player, "MovementBoost");
        byte speed = (byte)Mathf.Clamp(currentSpeed + 5, 0, 100);
        ApplyEffectByName(player, "MovementBoost", speed, 999f);
        return $"+5% speed ({speed}% total)";
    }

    private static string UseScp500(Player player)
    {
        return RollScp500Effect(player, 0, string.Empty);
    }

    private static string RollScp500Effect(Player player, int depth, string prefix)
    {
        int roll = Random.Range(0, 100);
        if (roll < 18)
        {
            ReviveDead(player, all: false);
            return $"{prefix}Revived one dead player";
        }

        if (roll < 23)
        {
            ReviveDead(player, all: true);
            return $"{prefix}Revived all dead players";
        }

        if (roll < 33)
        {
            player.SetRole(RoleTypeId.Scp0492, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);
            Timing.CallDelayed(0.25f, () =>
            {
                if (player.IsAlive)
                    player.Health = 1500f;
            });
            return $"{prefix}Zombie transformation";
        }

        if (roll < 47)
        {
            ShuffleInventory(player);
            return $"{prefix}Inventory shuffle";
        }

        if (roll < 61)
            return $"{prefix}{RollRandomMedicalEffects(player, depth)}";

        if (roll < 69)
        {
            if (player.Role == RoleTypeId.ClassD)
            {
                TeleportFoundationForces(player.Position);
                return $"{prefix}Teleported Foundation forces";
            }

            return $"{prefix}Nothing happened";
        }

        if (roll < 78)
        {
            CureZombiesAsClass(player);
            return $"{prefix}Cured zombies into your class";
        }

        if (roll < 88)
        {
            TeleportToMainScp(player);
            return $"{prefix}Teleported to the main SCP";
        }

        return $"{prefix}Nothing happened";
    }

    private static string UseAdrenaline(Player player)
    {
        if (Random.value < AdrenalineNoEffectChance)
            return "Nothing happened";

        switch (Random.Range(0, 35))
        {
            case 0:
                ApplyEffectByName(player, "Scp1853", 5, 999f);
                return "SCP-1853";
            case 1:
                ApplyEffectByName(player, "Scp207", 1, 999f);
                return "SCP-207";
            case 2:
                ApplyEffectByName(player, "MovementBoost", 15, 999f);
                return "+15% speed";
            case 3:
                SpawnScp018Balls(player, player.Position + Vector3.up, 7);
                return "Spawned 7 SCP-018 balls";
            case 4:
                player.ClearInventory();
                ApplyFirstEffectByName(player, new[] { "Disabled", "Tazed" }, 1, 15f);
                return "Your hands were cut off";
            case 5:
                ApplyEffectByName(player, "CardiacArrest", 1, 30f);
                return "Cardiac arrest";
            case 6:
                player.Kill("bad adrenaline");
                return "Bad adrenaline";
            case 7:
                StackReduction(AllDamageReduction, player.PlayerId, 0.05f, 0.5f);
                return "+5% global damage reduction";
            case 8:
                StackReduction(BodyDamageReduction, player.PlayerId, 0.05f, 0.5f);
                return "+5% body damage reduction";
            case 9:
                StackNegativeReduction(player);
                return "Negative effect reduction";
            case 10:
                ApplyEffectByName(player, "Stained", 1, 30f);
                ApplyEffectByName(player, "MovementBoost", 0, 0.1f);
                return "Stained";
            case 11:
                ApplyEffectByName(player, "Sinkhole", 1, 30f);
                return "Sinkhole";
            case 12:
                Timing.RunCoroutine(GasGas(player));
                return "GAS GAS GAS";
            case 13:
                TurboDrunkUntil[player.PlayerId] = Time.time + 15f;
                return "TURBO drunk (15s)";
            case 14:
                ApplyEffectByName(player, "Flashed", 1, 3f);
                player.ReferenceHub.playerStats.DealDamage(new CustomReasonDamageHandler("Adrenaline flash", 50f));
                return "Flash damage";
            case 15:
                ApplyEffectByName(player, "Burned", 1, 30f);
                return "Burned";
            case 16:
                ApplyFirstEffectByName(player, new[] { "Tazed", "Disabled" }, 1, 8f);
                return "Tazed";
            case 17:
                TeleportRandomSpawn(player);
                return "Random teleport";
            case 18:
                ApplyEffectByName(player, "Deafened", 1, 20f);
                return "Deafened";
            case 19:
                ApplyFirstEffectByName(player, new[] { "Confused", "AmnesiaVision" }, 1, 20f);
                return "Confused";
            case 20:
                SpawnGrenades(player);
                return "Spawned grenades";
            case 21:
                ApplyEffectByName(player, "Disabled", 1, 20f);
                return "Disabled";
            case 22:
                return StartHerdOrIrradiationOrExplosion(player);
            default:
                return "Nothing happened";
        }
    }

    private static void ShowConsumableHint(Player player, string itemName, string effectName)
    {
        PlayerDisplay.Get(player).ShowHint(new DynamicHint
        {
            Text = $"<b>{itemName}</b>\n<color=#9EE7FF>{effectName}</color>",
        }, 3f);
    }

    private static void OnPlayerHurting(PlayerHurtingEventArgs ev)
    {
        if (ev.Attacker?.Role == RoleTypeId.Scp173 && ev.DamageHandler is StandardDamageHandler scp173Damage)
        {
            scp173Damage.Damage = Mathf.Max(scp173Damage.Damage, 10000f);
            return;
        }

        if (AllDamageReduction.TryGetValue(ev.Player.PlayerId, out float allReduction) && ev.DamageHandler is StandardDamageHandler allDamage)
            allDamage.Damage *= Mathf.Clamp01(1f - allReduction);

        if (BodyDamageReduction.TryGetValue(ev.Player.PlayerId, out float bodyReduction) && ev.DamageHandler is StandardDamageHandler bodyDamage)
            bodyDamage.Damage *= Mathf.Clamp01(1f - bodyReduction);

        if (ev.Attacker != null &&
            IsTurboDrunk(ev.Attacker) &&
            ev.DamageHandler is FirearmDamageHandler &&
            ev.Attacker.Role.GetTeam() != ev.Player.Role.GetTeam())
        {
            ApplyRandomEffect(ev.Player, 1, 8f);
        }
    }

    private static void OnPlayerDying(PlayerDyingEventArgs ev)
    {
        TurboDrunkUntil.Remove(ev.Player.PlayerId);
    }

    private static bool IsTurboDrunk(Player player)
    {
        if (player == null || !TurboDrunkUntil.TryGetValue(player.PlayerId, out float expiresAt))
            return false;

        if (Time.time <= expiresAt)
            return true;

        TurboDrunkUntil.Remove(player.PlayerId);
        return false;
    }

    private static void ApplyEffectByName(Player player, string effectName, byte intensity, float duration)
    {
        StatusEffectBase effect = player.ReferenceHub.playerEffectsController.AllEffects
            .FirstOrDefault(activeEffect => string.Equals(activeEffect.GetType().Name, effectName, StringComparison.OrdinalIgnoreCase));

        if (effect == null)
            return;

        bool isMovementBoost = string.Equals(effect.GetType().Name, "MovementBoost", StringComparison.OrdinalIgnoreCase);
        if (isMovementBoost)
        {
            if (duration >= 900f)
                intensity = (byte)Mathf.Min(intensity, 100);

            effect.ServerSetState(intensity, duration, false);
            return;
        }

        effect.ServerSetState(intensity, duration, true);
    }

    private static byte GetEffectIntensity(Player player, string effectName)
    {
        StatusEffectBase effect = player.ReferenceHub.playerEffectsController.AllEffects
            .FirstOrDefault(activeEffect => string.Equals(activeEffect.GetType().Name, effectName, StringComparison.OrdinalIgnoreCase));

        return effect?.Intensity ?? 0;
    }

    private static void ApplyFirstEffectByName(Player player, string[] effectNames, byte intensity, float duration)
    {
        foreach (string effectName in effectNames)
        {
            StatusEffectBase effect = player.ReferenceHub.playerEffectsController.AllEffects
                .FirstOrDefault(activeEffect => string.Equals(activeEffect.GetType().Name, effectName, StringComparison.OrdinalIgnoreCase));

            if (effect == null)
                continue;

            effect.ServerSetState(intensity, duration, true);
            return;
        }
    }

    private static void ApplyRandomEffect(Player player, byte intensity, float duration)
    {
        StatusEffectBase[] effects = player.ReferenceHub.playerEffectsController.AllEffects
            .Where(RandomEffectUtility.IsSafeRandomEffect)
            .ToArray();

        if (effects.Length == 0)
            return;

        effects[Random.Range(0, effects.Length)].ServerSetState(intensity, duration, true);
    }

    private static void ReviveDead(Player user, bool all)
    {
        List<Player> deadPlayers = Player.List.Where(target => PlayerUtility.IsRealPlayer(target) && !target.IsAlive && target != user).ToList();
        if (!all)
            deadPlayers = deadPlayers.OrderBy(_ => Random.value).Take(1).ToList();

        RoleTypeId role = user.Role;
        Vector3 position = user.Position;
        foreach (Player dead in deadPlayers)
        {
            dead.SetRole(role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);
            Timing.CallDelayed(0.25f, () =>
            {
                if (dead.IsAlive)
                    dead.Position = position + Vector3.up;
            });
        }
    }

    private static void ShuffleInventory(Player player)
    {
        int count = Mathf.Max(1, player.Items.Count());
        player.ClearInventory();

        ItemType[] possibleItems = ((ItemType[])Enum.GetValues(typeof(ItemType)))
            .Where(type => type != ItemType.None)
            .ToArray();

        for (int i = 0; i < count; i++)
            player.AddItem(possibleItems[Random.Range(0, possibleItems.Length)]);
    }

    private static string RollRandomMedicalEffects(Player player, int depth)
    {
        int amount = Random.Range(1, 6);
        List<string> effects = new();

        for (int i = 0; i < amount; i++)
        {
            switch (Random.Range(0, 3))
            {
                case 0:
                    effects.Add(UsePainkillers(player));
                    break;
                case 1:
                    effects.Add(UseAdrenaline(player));
                    break;
                case 2:
                    if (depth >= MaxMedicalEffectRollDepth)
                        effects.Add(UsePainkillers(player));
                    else
                        effects.Add(UseScp500FromMedicalRoll(player, depth + 1));
                    break;
            }
        }

        return $"Medical roll: {string.Join(", ", effects)}";
    }

    private static string UseScp500FromMedicalRoll(Player player, int depth)
    {
        return RollScp500Effect(player, depth, "500 ");
    }

    private static void TeleportFoundationForces(Vector3 position)
    {
        foreach (Player target in Player.List.Where(target => PlayerUtility.IsRealPlayer(target) && target.IsAlive && target.Role.GetTeam() == Team.FoundationForces))
            target.Position = position + Vector3.up;
    }

    private static void CureZombiesAsClass(Player user)
    {
        RoleTypeId role = user.Role;
        foreach (Player zombie in Player.List.Where(target => PlayerUtility.IsRealPlayer(target) && target.IsAlive && target.Role == RoleTypeId.Scp0492).ToList())
            zombie.SetRole(role, RoleChangeReason.RemoteAdmin, RoleSpawnFlags.UseSpawnpoint);
    }

    private static void TeleportToMainScp(Player player)
    {
        Player scp = Player.List.FirstOrDefault(target => PlayerUtility.IsRealPlayer(target) && target.IsAlive && target.Role.GetTeam() == Team.SCPs && target.Role != RoleTypeId.Scp0492);
        if (scp != null)
            player.Position = scp.Position + Vector3.up;
    }

    private static void StackReduction(Dictionary<int, float> reductions, int playerId, float amount, float max)
    {
        reductions[playerId] = Mathf.Min(max, reductions.GetValueOrDefault(playerId, 0f) + amount);
    }

    private static void StackNegativeReduction(Player player)
    {
        float current = NegativeEffectReduction.GetValueOrDefault(player.PlayerId, 0f);
        NegativeEffectReduction[player.PlayerId] = current <= 0f ? 0.4f : current < 0.6f ? 0.6f : 0.65f;
        ApplyFirstEffectByName(player, new[] { "Vitality", "Invigorated" }, 1, 20f);
    }

    private static IEnumerator<float> GasGas(Player player)
    {
        ApplyEffectByName(player, "MovementBoost", 255, 10f);
        ApplyEffectByName(player, "Scp207", 255, 10f);
        yield return Timing.WaitForSeconds(10f);

        if (player != null && player.IsAlive)
            player.Kill("gas gas gas");
    }

    private static void SpawnScp018Balls(Player owner, Vector3 center, int count)
    {
        for (int i = 0; i < count; i++)
        {
            Vector2 offset = Random.insideUnitCircle * 3f;
            TimedGrenadeProjectile projectile = TimedGrenadeProjectile.SpawnActive(center + new Vector3(offset.x, 0.5f, offset.y), ItemType.SCP018, owner, 0d);
            if (projectile is Scp018Projectile ball)
            {
                Vector3 direction = new(Random.Range(-1f, 1f), Random.Range(0.2f, 0.8f), Random.Range(-1f, 1f));
                ball.Velocity = direction.normalized * Random.Range(14f, 24f);
            }
        }
    }

    private static void TeleportRandomSpawn(Player player)
    {
        RoomName[] rooms =
        {
            RoomName.Lcz173,
            RoomName.Hcz049,
            RoomName.Hcz939,
            RoomName.LczClassDSpawn,
            RoomName.HczCheckpointToEntranceZone,
            RoomName.EzGateA
        };

        Room room = Room.List.FirstOrDefault(target => target.Name == rooms[Random.Range(0, rooms.Length)] && RoomBlacklist.IsAllowed(target));
        if (room != null)
            player.Position = room.Position + Vector3.up;
    }

    private static void SpawnGrenades(Player player)
    {
        for (int i = 0; i < 6; i++)
        {
            Vector2 offset = Random.insideUnitCircle * 4f;
            ExplosiveGrenadeProjectile.SpawnActive(player.Position + new Vector3(offset.x, 1f, offset.y), ItemType.GrenadeHE, player, 1.5f);
        }
    }

    private static string StartHerdOrIrradiationOrExplosion(Player player)
    {
        switch (Random.Range(0, 3))
        {
            case 0:
                if (HerdCoroutines.TryGetValue(player.PlayerId, out CoroutineHandle herd))
                    Timing.KillCoroutines(herd);
                HerdCoroutines[player.PlayerId] = Timing.RunCoroutine(HerdHealing(player.PlayerId));
                return "Herd healing";
            case 1:
                ApplyEffectByName(player, "Irradiated", 1, 999f);
                if (IrradiationCoroutines.TryGetValue(player.PlayerId, out CoroutineHandle irradiation))
                    Timing.KillCoroutines(irradiation);
                IrradiationCoroutines[player.PlayerId] = Timing.RunCoroutine(Irradiation(player.PlayerId));
                return "Irradiated";
            case 2:
                ExplosiveGrenadeProjectile.SpawnActive(player.Position + Vector3.up, ItemType.GrenadeHE, player, 0f);
                return "Explosion";
            default:
                return "Nothing happened";
        }
    }

    private static IEnumerator<float> HerdHealing(int playerId)
    {
        for (int i = 0; i < 30; i++)
        {
            Player player = Player.List.FirstOrDefault(target => target.PlayerId == playerId);
            if (player == null || !player.IsAlive)
                yield break;

            int nearby = Player.List.Count(target => target.IsAlive && target != player && (target.Position - player.Position).sqrMagnitude <= 64f);
            player.Health = Mathf.Min(player.MaxHealth, player.Health + nearby * 3f);
            yield return Timing.WaitForSeconds(1f);
        }
    }

    private static IEnumerator<float> Irradiation(int playerId)
    {
        while (true)
        {
            Player player = Player.List.FirstOrDefault(target => target.PlayerId == playerId);
            if (player == null || !player.IsAlive)
                yield break;

            player.ReferenceHub.playerStats.DealDamage(new CustomReasonDamageHandler("Irradiated", 3f));
            yield return Timing.WaitForSeconds(1f);
        }
    }
}
