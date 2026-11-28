using System;
using HarmonyLib;

// Turbo Stacker
//
// A Hypertech Turbo Booster is upgraded by using Advanced Turbo Boosters on it, so one is all
// anybody needs, and every further one a smuggler brings is dead weight. With this mod a
// Hypertech Turbo Booster can be used on another one. The one used is consumed, and the
// other one gets:
//
//   - 100 charge speed, as much as 20 Advanced Turbo Boosters would give it,
//   - the charge speed upgrades the consumed one had,
//   - the charge the consumed one had stored.
//
// Its power draw goes up with its charge speed, as it does for the game's own upgrade.
//
// Why 20: by value a Hypertech booster is worth 50 Advanced ones (15000 to 300), and more by
// what it costs to buy. But a late store runs on Current Converters, where the extra draw is
// small change, so the full ratio would make boosts practically free.
//
// A booster that is consumed takes whatever is in its power slot with it. That is also true
// of the game's own upgrade, where an Advanced Turbo Booster used on a Hypertech one loses
// its battery. Here the power source is moved out first, in both cases: into the other
// booster if that has none and takes it, else next to the booster it was in.
//
// Nothing is saved by the mod: charge and charge speed are the game's own values.
namespace TurboMerge
{
	public class Mod : IMod
	{
		public void Init(ModManifest manifest)
		{
		}

		public void OnEnable()
		{
			Merge.enabled = true;
		}

		public void OnDisable()
		{
			Merge.enabled = false;
		}
	}

	internal static class Merge
	{
		// What 20 Advanced Turbo Boosters add.
		public const int BONUS_SPEED = 20 * MachineTurboBoosterAdv.HYPERTECH_UPGRADE_RATE;

		public static bool enabled;

		public static bool Applies(GameItem source, GameItem target)
		{
			return enabled && source != null && target != null && source != target
				&& source.IsTag(MachineTurboBoosterAdv.TURBO_BOOST_HYPERTECH)
				&& target.IsTag(MachineTurboBoosterAdv.TURBO_BOOST_HYPERTECH)
				&& GeneralHelper.IsItemOwned(source) && GeneralHelper.IsItemOwned(target);
		}

		public static void Into(GameItem source, GameItem target)
		{
			if (!Power.MoveOut(source, target)) return;

			int speed = MachineTurboBoosterAdv.GetHypertechChargeRate(target) + BONUS_SPEED
				+ MachineTurboBoosterAdv.GetHypertechChargeRate(source) - MachineTurboBoosterAdv.HYPERTECH_BASE_RATE;
			int charge = Charge(target) + Charge(source);

			target.ModifyTag(MachineTurboBoosterAdv.HYPERTECH_CHARGE_RATE_TAG, state => state.Enable().SetInt(speed));
			target.ModifyTag(MachineTurboBoosterAdv.CURRENT_CHARGE_TAG, state => state.Enable().SetInt(charge));
			MachineTurboBoosterAdv.SetHypertechPowerTags(target);
			MachineTurboBoosterAdv.RefreshHypertechReady(target);

			AudioManager.Instance.Play2("turbo");
			source.Destroy();
		}

		static int Charge(GameItem booster)
		{
			return Math.Max(0, booster.GetTagReadonly(MachineTurboBoosterAdv.CURRENT_CHARGE_TAG).GetInt());
		}

	}

	internal static class Power
	{
		// Destroying a booster destroys what is in its power slot. False if there is a power
		// source and no place to put it, in which case the booster should be left alone.
		public static bool MoveOut(GameItem source, GameItem target)
		{
			GameSlotInventory slot = MachineHelper.GetBatterySlot(source);
			GameItem cell = (slot != null) ? slot.childItem : null;
			if (cell == null) return true;

			GameSlotInventory spare = MachineHelper.GetBatterySlot(target);
			if (spare != null && spare.childItem == null) GraphUtils.TryAcceptAll(spare, cell);
			if (cell.parentInventory == slot && source.parentInventory != null) GraphUtils.TryAcceptAll(source.parentInventory, cell);
			if (cell.parentInventory == slot && target.parentInventory != null) GraphUtils.TryAcceptAll(target.parentInventory, cell);
			return cell.parentInventory != slot;
		}
	}

	// The game's upgrade: an Advanced Turbo Booster used on a Hypertech one is consumed.
	[HarmonyPatch(typeof(ToolDirectory), "CreateTurboBoosterAdv")]
	internal static class AdvancedPatch
	{
		static void Postfix(GameItem __result)
		{
			if (__result == null) return;
			Action<GameItem, GameItem> use = __result.onThisTargetItemFunc;
			if (use == null) return;
			__result.onThisTargetItemFunc = (source, target) =>
			{
				bool consumed = Merge.enabled && source != null && target != null && MachineTurboBoosterAdv.CanUpgradeHypertech(target);
				if (consumed && !Power.MoveOut(source, target)) return;
				use(source, target);
			};
		}
	}

	// Every Hypertech Turbo Booster is built here, saved ones included.
	[HarmonyPatch(typeof(ToolDirectory), "CreateTurboBoosterHypertech")]
	internal static class CreatePatch
	{
		static void Postfix(GameItem __result)
		{
			if (__result == null) return;
			// The game asks every function in these lists and takes any yes.
			__result.mayThisTargetItemFunc += Merge.Applies;
			__result.canThisTargetItemFunc += Merge.Applies;
			// The game's own handler would boost the other booster as if it were a machine.
			Action<GameItem, GameItem> boost = __result.onThisTargetItemFunc;
			__result.onThisTargetItemFunc = (source, target) =>
			{
				if (Merge.Applies(source, target)) Merge.Into(source, target);
				else if (boost != null) boost(source, target);
			};
		}
	}
}
