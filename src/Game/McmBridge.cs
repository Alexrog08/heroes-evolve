using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using MCM.Abstractions.Base.Global;
using MCM.Abstractions.FluentBuilder;
using MCM.Common;
using TaleWorlds.Localization;

namespace HeroesEvolve
{
    /// <summary>
    /// The one place in this mod that names a type from MCM.
    ///
    /// Which is the whole trick. MCM is optional, and a missing assembly does
    /// not announce itself politely -- it throws a TypeLoadException or a
    /// FileNotFoundException the moment the runtime prepares a method whose
    /// body mentions one of its types. The .NET runtime resolves that per
    /// method, not per class, so confining every mention to Attach's callees
    /// means a machine without MCM throws exactly once, inside a catch, and
    /// carries on with settings.xml as though this file did not exist.
    ///
    /// NoInlining is load-bearing rather than decorative: an inlined Bind would
    /// drag MCM's types into Attach itself, and the throw would then land
    /// outside the try instead of inside it.
    /// </summary>
    public static class McmBridge
    {
        private static bool _bound;

        /// <summary>
        /// Whether the mod-gear screen has been built. Separate from _bound
        /// because MCM refuses a second registration under the same id, and
        /// Attach runs again on every campaign load.
        /// </summary>
        private static bool _gearModsBound;

        /// <summary>
        /// What the mod-gear screen holds, written down here because nothing
        /// else keeps it for longer than one campaign.
        ///
        /// The screen owns no state: its tick boxes read and write Settings.
        /// MCM stores their values in a file of its own and hands them back
        /// once, when the screen is registered -- and it refuses a second
        /// registration, so that is the first campaign of a sitting and never
        /// again. Settings.Load, meanwhile, runs on every campaign load and
        /// puts both lists back to what settings.xml says, which for a player
        /// with MCM is nothing. So loading a second save without leaving the
        /// game emptied them: every excluded mod was back on the shelves, the
        /// screen showed its boxes unticked, and pressing Done there saved
        /// them that way. A player reported exactly that.
        ///
        /// The main screen never had the fault, because MCM keeps its object
        /// and Pull copies it over Settings on every load. This is the same
        /// thing done for the screen that has no object to copy from.
        ///
        /// Null until the screen has been built. The modules as ids and not as
        /// one line of text: a line is split on spaces when it is read back,
        /// and a module's id is a folder name, which may have one.
        /// </summary>
        private static string[] _gearModules;
        private static string _gearItems;

        /// <summary>
        /// Copies MCM's stored values into Settings and keeps them there.
        ///
        /// Called after Settings.Load, so MCM wins where both have an opinion.
        /// That is the right way round: settings.xml is the configuration for a
        /// player without MCM, and the in-game screen is what a player with MCM
        /// will actually believe he is looking at.
        /// </summary>
        public static void Attach()
        {
            try
            {
                // Not guarded by _bound, and that was a real bug. RegisterEvents
                // runs Settings.Load on every campaign load, which resets every
                // field to what settings.xml says; returning early here left the
                // second and every later campaign of a session running on the
                // file while the options screen showed something else. The
                // subscription is what must happen once, not the copy.
                Bind();
                ModLog.Info("MCM attached; the capture settings are live in the options screen");
            }
            catch (Exception ex)
            {
                // Not an error. The overwhelmingly likely cause is that the
                // player has not installed MCM, which is allowed.
                ModLog.Info("MCM not available (" + ex.GetType().Name + "); settings.xml stands alone");
            }
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Bind()
        {
            McmSettings settings = McmSettings.Instance;
            if (settings == null) throw new InvalidOperationException("MCM holds no settings instance");

            // The mod-gear screen's lists first, so that what Pull reports as
            // changed and what it checks the item list against are the lists
            // the player ticked and not the ones Settings.Load just put back.
            RestoreGear();

            // Always copy; subscribe once. MCM keeps one settings instance for
            // the process, so subscribing again would fire Pull twice for every
            // slider the player moves.
            Pull(settings);

            if (!_bound)
            {
                settings.PropertyChanged += OnChanged;
                _bound = true;
            }

            // Its own catch. Without one, a fluent builder that threw would
            // reach Attach's handler and be logged as "MCM not available",
            // which is the sort of message that sends somebody reinstalling
            // MCM for an hour. The main screen is already bound by here, so
            // losing this one costs the tick boxes and nothing else.
            try
            {
                BindGearMods();
            }
            catch (Exception ex)
            {
                ModLog.Error("MCM mod-gear screen failed, the rest of the options stand: "
                             + ex.GetType().Name + " " + ex.Message);
            }
        }

        /// <summary>
        /// A second options screen: everything about gear a player wants kept
        /// out of his campaign, in one place.
        ///
        /// Two groups. A tick box per gear mod he has installed, and the list
        /// of single item ids that used to sit on the main screen under Gear
        /// limits. They answer the same question at two sizes -- a whole mod,
        /// or one sword another mod got wrong -- and reading them beside each
        /// other is how a player works out which one he needs.
        ///
        /// Because the first version of this feature was a text box asking for
        /// module ids, and ids are folder names a player would have had to go
        /// and find -- by running a console command and reading a log. That is
        /// a developer's answer to a player's problem. A mod is something you
        /// recognise by its name on its download page, so the screen shows that
        /// name and the player ticks it.
        ///
        /// It has to be built rather than declared because nobody knows at
        /// compile time which mods are installed, and MCM's attribute screen is
        /// a fixed class. Its fluent builder exists for exactly this.
        ///
        /// A separate screen rather than a group on the first one, which is not
        /// a preference: the attribute-driven settings object and a built one
        /// are two different containers in MCM and cannot be merged. It is
        /// registered whether or not any gear mod is installed, because the
        /// item box belongs to a player who has none just as much; MCM draws no
        /// group for an empty one.
        ///
        /// Every control reads and writes Settings directly through ProxyRef,
        /// so this screen owns no state of its own and cannot drift from the
        /// lists settings.xml carries for players without MCM. What it holds
        /// is written down beside it all the same, because Settings forgets
        /// it on every campaign load: see _gearModules.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void BindGearMods()
        {
            if (_gearModsBound) return;

            List<ItemModules.GearModule> mods = ItemModules.GearModules();

            // Null is the catalogue saying it is not loaded yet, which is a
            // different answer from an empty list and must not be remembered as
            // one. Attach runs again on the next campaign load, and by then it
            // will be.
            if (mods == null) return;

            _gearModsBound = true;

            // The title is resolved here because MCM does not resolve it: it
            // draws a screen's DisplayName as given (SettingsVM.RefreshValues)
            // and orders the mod list by that text, so a raw "{=" would both
            // show and file this page after every other mod. Section names,
            // labels and hints MCM resolves itself, as on the main screen;
            // the per-mod hint is resolved here all the same, because its
            // numbers are this mod's and MCM would not fill them in.
            ISettingsBuilder builder = BaseSettingsBuilder
                .Create("HeroesEvolve_ExcludedGear",
                        new TextObject("{=hev_mcm_gear_title}Heroes Evolve - Excluded gear").ToString())
                .SetFormat("xml")
                .SetFolderName("HeroesEvolve")
                .SetSubFolder("ExcludedGear");

            builder.CreateGroup("{=hev_mcm_gear_mods}Mods whose gear lords never get", group =>
            {
                group.SetGroupOrder(0);

                // Empty when he runs no gear mods, and MCM simply draws no
                // group. The page is still worth registering for the box below,
                // which is why this no longer returns early on an empty list.
                for (int i = 0; i < mods.Count; i++)
                {
                    // Copied out of the loop before the closure takes it. The
                    // language makes this safe on its own for foreach; an index
                    // loop it does not, and this is the one place where getting
                    // it wrong would tick every box at once.
                    string id = mods[i].Id;
                    string name = mods[i].Name;
                    TextObject hint = new TextObject(
                        "{=hev_mcm_gear_mod_hint}Ticked, lords never buy or receive this mod's "
                        + "{ITEMS} items. You and your troops can still use them."
                        + " Folder name: {FOLDER}.");
                    hint.SetTextVariable("ITEMS", mods[i].Items);
                    hint.SetTextVariable("FOLDER", id);
                    string hintText = hint.ToString();

                    group.AddBool(id, name,
                        new ProxyRef<bool>(
                            () => Settings.IsModuleExcluded(id),
                            value => ExcludeModule(id, value)),
                        box => box.SetHintText(hintText));
                }
            });

            builder.CreateGroup("{=hev_mcm_gear_items_group}Single items", group =>
            {
                group.SetGroupOrder(1);
                group.AddText("ExcludedItems", "{=hev_mcm_gear_items}Items lords never get",
                    new ProxyRef<string>(
                        () => Settings.ExcludedItemsText(),
                        value => ExcludeItems(value)),
                    box => box.SetHintText(
                        "{=hev_mcm_gear_items_hint}Item ids separated by commas: lords never buy them or get them"
                        + " in a kit. For a single bad piece, when excluding its whole mod above would"
                        + " be too much. Fire weapons are already left out."));
            });

            builder.BuildAsGlobal().Register();

            // Registering is when MCM hands back what it stored, through the
            // setters above. Written down here as well, for the player who
            // has stored nothing yet: his lists are settings.xml's, and they
            // are the screen's from now on.
            RememberGear();

            ModLog.Info("MCM excluded-gear screen built; " + mods.Count + " installed gear mods listed, "
                        + Settings.ExcludedModuleIds().Length + " excluded, "
                        + Settings.ExcludedIds().Length + " single items");
        }

        /// <summary>Writes down what the mod-gear screen holds. See _gearModules.</summary>
        private static void RememberGear()
        {
            _gearModules = Settings.ExcludedModuleIds();
            _gearItems = Settings.ExcludedItemsText();
        }

        /// <summary>
        /// Puts the mod-gear screen's lists back into Settings after
        /// Settings.Load has replaced them with settings.xml's. Nothing to do
        /// before the screen exists: MCM restores them itself when it is
        /// registered.
        /// </summary>
        private static void RestoreGear()
        {
            if (_gearModules == null) return;

            Settings.SetExcludedModules("");
            for (int i = 0; i < _gearModules.Length; i++)
            {
                Settings.SetModuleExcluded(_gearModules[i], true);
            }

            Settings.SetExcludedItems(_gearItems);

            ModLog.Info("MCM excluded-gear screen kept across the load: "
                        + Settings.ExcludedModuleIds().Length + " mods excluded, "
                        + Settings.ExcludedIds().Length + " single items");
        }

        /// <summary>
        /// One tick box moved. The catalogue's scan of what is on sale was made
        /// against the old answer, so it goes, exactly as it does when the item
        /// exclusion list changes.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ExcludeModule(string moduleId, bool excluded)
        {
            bool was = Settings.IsModuleExcluded(moduleId);

            Settings.SetModuleExcluded(moduleId, excluded);
            RememberGear();
            ItemCatalog.ResetSession();

            // Only a box that moved. MCM writes every box when it registers
            // the screen, ticked or not, and one line per installed gear mod
            // at every start would bury the ones that say something. What is
            // left is each box MCM handed back ticked, and each one the player
            // moves afterwards -- which the log could not show at all before:
            // SETTINGS changed belongs to the main screen (see Pull).
            if (was != excluded)
            {
                ModLog.Info("EXCLUDED mod " + moduleId + (excluded ? " ticked" : " unticked"));
            }
        }

        /// <summary>
        /// The item list rewritten. Same reason for forgetting the scan: the
        /// best tier on sale was worked out against the old list.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void ExcludeItems(string ids)
        {
            Settings.SetExcludedItems(ids);
            RememberGear();
            ItemCatalog.ResetSession();
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void OnChanged(object sender, PropertyChangedEventArgs e)
        {
            try
            {
                McmSettings settings = sender as McmSettings;
                if (settings != null) Pull(settings);
            }
            catch (Exception ex)
            {
                ModLog.Error("MCM change failed: " + ex.GetType().Name + " " + ex.Message);
            }
        }

        /// <summary>
        /// Every field this screen owns, copied whole rather than by name.
        ///
        /// MCM raises PropertyChanged for the property that moved, but reading
        /// all of them costs two assignments and cannot drift out of step with
        /// the screen the way a switch on the property name would.
        /// </summary>
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static void Pull(McmSettings settings)
        {
            // What it looked like before, so a change can be reported rather
            // than merely made. Without this the options screen was a silent
            // partner: SETTINGS in force is written once per campaign load, so
            // anything moved afterwards left no trace at all and neither the
            // player nor anyone reading his log could tell a setting that had
            // failed to apply from one applied after the line was written.
            string before = Settings.Describe();

            Settings.EnableRepair = settings.EnableRepair;
            // Index 0 is the mod's growth, and anything unreadable keeps it: the
            // default a player who never opened the screen is running.
            Settings.EnableSkillGrowth = settings.SkillGrowthMode == null
                                         || settings.SkillGrowthMode.SelectedIndex != 1;
            Settings.StartLordsOnCurve = settings.StartLordsOnCurve;
            Settings.EnablePurchases = settings.EnablePurchases;
            Settings.EnableLogging = settings.EnableLogging;
            Settings.ManageOwnClan = settings.ManageOwnClan;

            Settings.SkillPerTier = settings.SkillPerTier;
            Settings.SkillWeight = settings.SkillWeight;
            Settings.ClanWeight = settings.ClanWeight;
            Settings.MinimumTier = settings.MinimumTier;
            Settings.DominanceMargin = settings.DominanceMargin;

            Settings.ShoppingCulture = Core.CultureChoices.FromIndex(
                settings.ShoppingCulture != null ? settings.ShoppingCulture.SelectedIndex : -1,
                Settings.ShoppingCulture);
            Settings.OwnCultureArmorOnly = settings.OwnCultureArmorOnly;
            Settings.OwnCultureWeaponsOnly = settings.OwnCultureWeaponsOnly;
            Settings.SpendingShare = settings.SpendingShare;
            Settings.ReserveMultiplier = settings.ReserveMultiplier;

            Settings.EnableCaptureLoss = settings.EnableCaptureLoss;
            Settings.RobberyRate = settings.RobberyRate;
            Settings.RobberyRelationLoss = settings.RobberyRelationLoss;
            Settings.CaravanGearShare = settings.CaravanGearShare;

            // Two that are not plain fields, and both would have gone stale.
            //
            // The log's own switch lives on ModLog and was only ever set inside
            // Settings.Load, so toggling it here would have changed a field
            // nobody reads. And the exclusion list is held parsed, so it has to
            // be handed the text rather than the array.
            ModLog.Enabled = Settings.EnableLogging;

            // The best tier on sale was scanned against the old list. Forgotten
            // every time rather than only on a change, because swapping one id
            // for another leaves the settings description below the same.
            ItemCatalog.ResetSession();
            ItemModules.ResetSession();

            // Only when something actually moved. MCM does not raise a change
            // per property or per slider step: BaseSettingsContainer.SaveSettings
            // writes the file and then raises PropertyChanged exactly once, with
            // the property name "SAVE_TRIGGERED" -- which is also why Pull copies
            // every field rather than switching on the name, since the name never
            // identifies what changed. So this fires once per press of Done, and
            // the comparison keeps a press that changed nothing out of the log.
            string after = Settings.Describe();
            if (after == before) return;

            ModLog.Info("SETTINGS changed: " + after);
            ItemCatalog.ReportUnknownExclusions();
        }
    }
}
