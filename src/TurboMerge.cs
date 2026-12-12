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
// A Hypertech Module Programmer used on another one is merged the same way. The other one gets
// 20 more charges per night (changed in the settings), the upgrades the consumed one had and
// the charges it had stored. Its power draw goes up with its charges per night, as it does for
// the game's own upgrade, so each night its power source has to give all of it: an Energy Cell
// soon cannot, a Current Converter or a Hypertech Battery can. Before the consumed programmer
// goes, its power source and its module are moved out.
//
// The only thing the mod saves is its settings: charges and rates are the game's own values.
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

		public static int Fit(long value)
		{
			return (int)Math.Min(int.MaxValue, Math.Max(0L, value));
		}
	}

	// A Hypertech Module Programmer used on another one.
	internal static class Programmers
	{
		public static bool Applies(GameItem source, GameItem target)
		{
			return Merge.enabled && source != null && target != null && source != target
				&& ModuleProgrammerHelper.IsHypertech(source) && ModuleProgrammerHelper.IsHypertech(target)
				&& GeneralHelper.IsItemOwned(source) && GeneralHelper.IsItemOwned(target);
		}

		public static void Into(GameItem source, GameItem target)
		{
			if (!Power.MoveOut(source, target)) return;

			// In the game's units: a charge is HYPERTECH_UPGRADE_RATE energy.
			int rate = Merge.Fit((long)ModuleProgrammerHelper.GetNightlyRate(target)
				+ (long)Settings.ProgrammerBonus * ModuleProgrammerHelper.HYPERTECH_UPGRADE_RATE
				+ ModuleProgrammerHelper.GetNightlyRate(source) - ModuleProgrammerHelper.HYPERTECH_BASE_RATE);
			int energy = Merge.Fit((long)ModuleProgrammerHelper.GetEnergy(target) + ModuleProgrammerHelper.GetEnergy(source));

			target.ModifyTag(ModuleProgrammerHelper.HYPERTECH_RATE_INT, state => state.Enable().SetInt(rate));
			target.ModifyTag(ModuleProgrammerHelper.CHARGE_INT, state => state.Enable().SetInt(energy));
			// The power draw is the rate, as the game's upgrade sets it.
			target.ModifyTag("machinery_drawn_power", state => state.Enable().SetInt(rate));
			target.ModifyTag("MACHINERY_DRAWN_POWER_BASE", state => state.Enable().SetInt(rate));

			AudioManager.Instance.Play2("turbo");
			source.Destroy();
		}
	}

	internal static class Settings
	{
		// What 20 Advanced Turbo Boosters add.
		public const int DEFAULT_BONUS = 20 * MachineTurboBoosterAdv.HYPERTECH_UPGRADE_RATE;

		// What 20 Module Programmers add.
		public const int DEFAULT_PROGRAMMER_BONUS = 20;

		// Stored in English; Title shows them in the game's language.
		public const string SECTION = "Hypertech Turbo Booster";

		public const string PROGRAMMER_SECTION = "Hypertech Module Programmer";

		static ConfigEntry<int> bonus, programmerBonus;

		// Charge speed a merge adds on top of both boosters' own.
		public static int Bonus => (bonus != null) ? Math.Max(0, bonus.Value) : DEFAULT_BONUS;

		// Charges per night a merge adds on top of both programmers' own.
		public static int ProgrammerBonus => (programmerBonus != null) ? Math.Max(0, programmerBonus.Value) : DEFAULT_PROGRAMMER_BONUS;

		public static void Init()
		{
			// A number setting without a range is drawn as a text box; with one, as a slider.
			bonus = ModConfig.For(Mod.ID).Define("Bonus", DEFAULT_BONUS, SECTION, () => ModHelper.GetLocalized(Mod.ID, "cfg_bonus", new object[0]));
			// A negative number is applied as 0, and shown as 0.
			bonus.OnChanged += value => { if (value < 0) bonus.Set(0); };
			programmerBonus = ModConfig.For(Mod.ID).Define("ProgrammerBonus", DEFAULT_PROGRAMMER_BONUS, PROGRAMMER_SECTION, () => ModHelper.GetLocalized(Mod.ID, "cfg_programmer_bonus", new object[0]));
			programmerBonus.OnChanged += value => { if (value < 0) programmerBonus.Set(0); };
			Title.Apply();
		}
	}

	// The settings window shows a section by the name it was defined with. These patches show
	// the item's name in the game's language instead, in this mod's window only. They are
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
				if (!ours || __1 != "section_" + __0) return;
				if (__0 == Settings.SECTION) __0 = LocHelper.GetLocalizedItem("item_turbo_booster_hypertech_name", new object[0]);
				else if (__0 == Settings.PROGRAMMER_SECTION) __0 = LocHelper.GetLocalizedItem("item_module_programmer_hypertech_name", new object[0]);
			}
			catch (Exception e)
			{
				UnityEngine.Debug.LogWarning("[Turbo Stacker] settings title: " + e.Message);
			}
		}
	}

	internal static class Power
	{
		// Destroying an item destroys what is in it. Its power source goes into the other item's
		// empty power slot if that takes it; that and the rest (a programmer's module) else next
		// to either item. False if something has no place, in which case leave the item alone.
		public static bool MoveOut(GameItem source, GameItem target)
		{
			GameSlotInventory slot = MachineHelper.GetBatterySlot(source);
			GameItem cell = (slot != null) ? slot.childItem : null;
			GameSlotInventory spare = MachineHelper.GetBatterySlot(target);
			if (cell != null && spare != null && spare.childItem == null) GraphUtils.TryAcceptAll(spare, cell);

			bool left = false;
			foreach (GameItem item in GraphUtils.FindAllChildrenType<GameItem>(source, null, null))
			{
				if (!In(item, source)) continue;
				if (source.parentInventory != null) GraphUtils.TryAcceptAll(source.parentInventory, item);
				if (In(item, source) && target.parentInventory != null) GraphUtils.TryAcceptAll(target.parentInventory, item);
				left |= In(item, source);
			}
			return !left;
		}

		// Lies directly in one of item's own slots or grids.
		static bool In(GameItem item, GameItem owner)
		{
			return item.parentInventory != null && item.parentInventory.GetParentItem() == owner;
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

	// Every Hypertech Module Programmer is built here, saved ones included.
	[HarmonyPatch(typeof(ModuleProgrammerHelper), nameof(ModuleProgrammerHelper.CreateHypertech))]
	internal static class ProgrammerPatch
	{
		static void Postfix(GameItem __result)
		{
			if (__result == null) return;
			__result.mayThisTargetItemFunc += Programmers.Applies;
			__result.canThisTargetItemFunc += Programmers.Applies;
			Action<GameItem, GameItem> use = __result.onThisTargetItemFunc;
			__result.onThisTargetItemFunc = (source, target) =>
			{
				if (Programmers.Applies(source, target)) Programmers.Into(source, target);
				else if (use != null) use(source, target);
			};
		}
	}
}
