using System;
using HarmonyLib;

// Turbo Stacker
//
// A Hypertech Turbo Booster is upgraded by using Advanced Turbo Boosters on it, so one is all
// anybody needs, and every further one a smuggler brings is dead weight. With this mod a
// Hypertech Turbo Booster can be used on another one. The one used is consumed, and the
// other one gets:
//
//   - a bonus charge speed, 100 unless changed in the mod's settings,
//   - the charge speed upgrades the consumed one had,
//   - the charge the consumed one had stored.
//
// Its power draw goes up with its charge speed, as it does for the game's own upgrade.
//
// Why 100 by default, as much as 20 Advanced Turbo Boosters give: by value a Hypertech booster
// is worth 50 Advanced ones (15000 to 300), and more by what it costs to buy. But a late store
// runs on Current Converters, where the extra draw is small change, so the full ratio would
// make boosts practically free.
//
// A booster that is consumed takes whatever is in its power slot with it. That is also true
// of the game's own upgrade, where an Advanced Turbo Booster used on a Hypertech one loses
// its battery. Here the power source is moved out first, in both cases: into the other
// booster if that has none and takes it, else next to the booster it was in.
//
// The only thing the mod saves is its setting: charge and charge speed are the game's own values.
namespace TurboMerge
{
	public class Mod : IMod
	{
		public const string ID = "turbo_merge";

		public void Init(ModManifest manifest)
		{
			Settings.Init();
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

			// Added up in long: the bonus is whatever the player typed.
			int speed = Fit((long)MachineTurboBoosterAdv.GetHypertechChargeRate(target) + Settings.Bonus
				+ MachineTurboBoosterAdv.GetHypertechChargeRate(source) - MachineTurboBoosterAdv.HYPERTECH_BASE_RATE);
			int charge = Fit((long)Charge(target) + Charge(source));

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

		static int Fit(long value)
		{
			return (int)Math.Min(int.MaxValue, Math.Max(0L, value));
		}
	}

	internal static class Settings
	{
		// What 20 Advanced Turbo Boosters add.
		public const int DEFAULT_BONUS = 20 * MachineTurboBoosterAdv.HYPERTECH_UPGRADE_RATE;

		// Stored in English; Title shows it in the game's language.
		public const string SECTION = "Hypertech Turbo Booster";

		static ConfigEntry<int> bonus;

		// Charge speed a merge adds on top of both boosters' own.
		public static int Bonus => (bonus != null) ? Math.Max(0, bonus.Value) : DEFAULT_BONUS;

		public static void Init()
		{
			// A number setting without a range is drawn as a text box; with one, as a slider.
			bonus = ModConfig.For(Mod.ID).Define("Bonus", DEFAULT_BONUS, SECTION, () => ModHelper.GetLocalized(Mod.ID, "cfg_bonus", new object[0]));
			// A negative number is applied as 0, and shown as 0.
			bonus.OnChanged += value => { if (value < 0) bonus.Set(0); };
			Title.Apply();
		}
	}

	// The settings window shows a section by the name it was defined with. These patches show
	// the booster's name in the game's language instead, in this mod's window only. They are
	// put on by hand so that, should they fail, merging still works.
	internal static class Title
	{
		static bool ours;

		public static void Apply()
		{
			try
			{
				Harmony harmony = new Harmony(Mod.ID + ".settings");
				harmony.Patch(AccessTools.Method(typeof(ModConfigWindow), "Open"),
					new HarmonyMethod(typeof(Title), nameof(Begin)), new HarmonyMethod(typeof(Title), nameof(End)));
				harmony.Patch(AccessTools.Method(typeof(CustomUIBuilder), "AddHeader"),
					new HarmonyMethod(typeof(Title), nameof(Translate)));
			}
			catch (Exception e)
			{
				UnityEngine.Debug.LogWarning("[Turbo Stacker] settings title not translated: " + e.Message);
			}
		}

		// ModConfigWindow.Open(mod)
		static void Begin(LoadedMod __0)
		{
			ours = __0 != null && __0.Manifest != null && __0.Manifest.ID == Mod.ID;
		}

		static void End()
		{
			ours = false;
		}

		// CustomUIBuilder.AddHeader(text, id). A section's header has the id "section_" + its name.
		static void Translate(ref string __0, string __1)
		{
			try
			{
				if (ours && __0 == Settings.SECTION && __1 == "section_" + Settings.SECTION)
					__0 = LocHelper.GetLocalizedItem("item_turbo_booster_hypertech_name", new object[0]);
			}
			catch (Exception e)
			{
				UnityEngine.Debug.LogWarning("[Turbo Stacker] settings title: " + e.Message);
			}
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
