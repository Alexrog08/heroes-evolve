using System;
using MCM.Abstractions.Attributes;
using MCM.Abstractions.Attributes.v2;
using MCM.Abstractions.Base.Global;
using MCM.Common;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;
using TaleWorlds.Localization;

namespace HeroesEvolve
{
    /// <summary>
    /// The whole configuration, in the game's own options screen.
    ///
    /// A second face on Settings, not a second source of truth. Everything in
    /// this mod reads Settings and only Settings; McmBridge copies what MCM
    /// holds into those fields at campaign load and again whenever the player
    /// moves a slider. That is the arrangement the Settings doc comment
    /// promised when it first turned MCM down, and keeping it means a switch
    /// changes behaviour the instant the next tick reads it -- no restart, no
    /// reload, and no second place for a value to hide.
    ///
    /// Defaults match settings.xml deliberately. A player who installs MCM
    /// halfway through a campaign should find the switches where he left them.
    ///
    /// Hints are kept short, and that is a constraint of the screen rather
    /// than a style. MCM does not wrap or scroll a long hint, it runs it off
    /// the edge, so a hint that does not fit is not a long explanation -- it
    /// is a truncated one, which is worse than a brief one. These ran to 581
    /// characters before anyone looked at them in the game.
    ///
    /// So each says what the setting does and, where it earns the room, what
    /// moving it costs. The measurements that used to be quoted here -- how
    /// many points a year, what a campaign of 5,968 caravan-days found -- live
    /// in settings.xml instead, which is a file with no margins and is read by
    /// anyone who cares enough to open it.
    ///
    /// MCM is not required. Nothing outside McmBridge names a type from it, and
    /// that one contact point is wrapped, so on a machine without MCM this
    /// class is never loaded and settings.xml carries the whole configuration
    /// exactly as before.
    /// </summary>
    public class McmSettings : AttributeGlobalSettings<McmSettings>
    {
        // Sections follow what the mod does, one area each, in the order the
        // store page tells it: skills, the kit a stripped lord is given, what a
        // lord may wear and buy, caravans, robbery, then the switches that are
        // about you and about the log. Each area's on switch comes first in its
        // section and its dials after it, so nothing about buying sits among
        // the skills or the other way round.
        //
        // GroupOrder counts DOWN the screen: 8 is the top section, 1 the bottom.
        // Backwards from the obvious reading, and not a matter of taste --
        // MCM's CollectionExtensions.SortDefault orders groups by
        // OrderByDescending(isDefaultGroup).ThenByDescending(Order), so the
        // largest number is drawn first. Renumber only in this direction.
        //
        // Within a section properties sort the other way, OrderBy(Order) and then
        // by display name, which is why every property sets Order: without it
        // they fall alphabetical and the switch lands among its own dials.
        //
        // Property names are what MCM saves values under. Moving a property to
        // another section or renaming its label keeps the player's value;
        // renaming the property itself would silently reset it.
        //
        // Every label, hint, section, dropdown entry and the button carries a
        // {=hev_mcm_...} id, and MCM resolves each through TextObject when it
        // draws the screen, so a language folder translates this screen like
        // any other text in the game. Section names must stay identical across
        // a section's properties, id included: the raw string is the section.
        // The ids are a promise to translators as much as the property names
        // are to players -- rename one and its translation quietly falls back
        // to English.
        //
        // The title is the exception: MCM draws DisplayName as given, so it is
        // resolved here, as the excluded-gear screen resolves its own
        // (McmBridge). It went untranslated until the Chinese translator found
        // it was the one text no language file could reach.

        public override string Id { get { return "HeroesEvolve"; } }
        public override string DisplayName { get { return new TextObject("{=hev_mcm_title}Heroes Evolve").ToString(); } }
        public override string FolderName { get { return "HeroesEvolve"; } }
        public override string FormatType { get { return "json2"; } }

        // ---- Skills -----------------------------------------------------------

        // A new property rather than the old switch under a new face: the old
        // one was a bool named EnableSkillGrowth, and MCM would read a stored
        // bool into a dropdown as nothing. Index 0 is the mod's growth, the
        // default; see McmBridge.Pull and GrowthMode.
        //
        // The entries name the two systems themselves, because MCM draws an
        // option as one line and the hint only on hover; what each one does and
        // costs is in the window the button below opens.
        [SettingPropertyDropdown("{=hev_mcm_growth_mode}Skill growth", RequireRestart = false, Order = 0,
            HintText = "{=hev_mcm_growth_mode_hint}How heroes' skills grow over the years. Heroes Evolve's replaces the game's own daily experience. A change applies the next time you load a save.")]
        [SettingPropertyGroup("{=hev_mcm_group_skills}Skills", GroupOrder = 8)]
        public Dropdown<string> SkillGrowthMode { get; set; } =
            new Dropdown<string>(new string[]
            {
                "{=hev_mcm_growth_mode_he}Heroes Evolve: by age and hidden talent",
                "{=hev_mcm_growth_mode_game}Vanilla: by focus points"
            }, 0);

        [SettingPropertyButton("{=hev_mcm_growth_compare}Compare the two systems",
            Content = "{=hev_mcm_growth_compare_run}Read",
            RequireRestart = false,
            Order = 1,
            HintText = "{=hev_mcm_growth_compare_hint}Opens a window explaining what each system does and what to expect from it.")]
        [SettingPropertyGroup("{=hev_mcm_group_skills}Skills", GroupOrder = 8)]
        public Action CompareGrowth { get; set; } = ShowGrowthComparison;

        // Named for what a player sees, not for the mechanism: "start lords on
        // their curve" meant nothing to anyone who had not read the code.
        [SettingPropertyBool("{=hev_mcm_start_age}Starting skills match each lord's age", RequireRestart = false, Order = 2,
            HintText = "{=hev_mcm_start_age_hint}New campaigns only, with Heroes Evolve's growth. Lords the game creates as veterans start with the skills of their age instead, so a 20-year-old does not fight like a 50-year-old.")]
        [SettingPropertyGroup("{=hev_mcm_group_skills}Skills", GroupOrder = 8)]
        public bool StartLordsOnCurve { get; set; } = true;

        /// <summary>
        /// The comparison a player needs to choose, in the game's own notice
        /// window. MCM draws no paragraph anywhere -- every option is one line of
        /// fixed height and a hint shows only on hover -- so the pros and cons
        /// live here, one click away and readable. Every line is neutral about
        /// who a hero is: no "his" (see the no-gendered-text rule).
        /// </summary>
        private static void ShowGrowthComparison()
        {
            try
            {
                InformationManager.ShowInquiry(new InquiryData(
                    new TextObject("{=hev_growth_compare_title}Skill growth").ToString(),
                    new TextObject("{=hev_growth_compare_text}HEROES EVOLVE'S (default){newline}"
                        + "Every hero has a hidden talent for combat, management and seafaring. A new campaign sets each lord where their age and talent put them, so young lords start young, and from there they gain a few points a year toward a ceiling that rises with age. Gifted heroes stand out.{newline}"
                        + "- Turns off the game's own daily experience.{newline}"
                        + "- Changing it takes effect when a campaign is loaded.{newline}{newline}"
                        + "VANILLA{newline}"
                        + "Bannerlord's own system since v1.5.7. Every lord, companion and wanderer gains experience each day in the skills they have focus points in. There is no age curve and no talent: the game's character sheets stand as written, so some young lords start as veterans, and skills keep rising for life.{newline}{newline}"
                        + "Either way, a skill a hero has gained is never taken away during play.").ToString(),
                    true, false,
                    new TextObject("{=hev_growth_compare_ok}Close").ToString(), null,
                    null, null));
            }
            catch (Exception ex)
            {
                ModLog.Error("growth comparison window failed: " + ex.GetType().Name + " " + ex.Message);
            }
        }

        // ---- Starting kits --------------------------------------------------

        [SettingPropertyBool("{=hev_mcm_repair}Give a basic kit to lords with no gear", RequireRestart = false, Order = 0,
            HintText = "{=hev_mcm_repair_hint}Fixes a TaleWorlds bug: some lords come of age in civilian clothes or with one weapon. They get a basic kit for their culture and skills, and so do lords freed after a robbery. Anything better, they buy.")]
        [SettingPropertyGroup("{=hev_mcm_group_kits}Starting kits", GroupOrder = 7)]
        public bool EnableRepair { get; set; } = true;

        [SettingPropertyInteger("{=hev_mcm_archer}Ranged skill lead for a bow kit", 0, 300, "0", RequireRestart = false, Order = 1,
            HintText = "{=hev_mcm_archer_hint}A basic kit is a bow or crossbow only if the lord's ranged skill beats their melee skills by this much. Lower means more archers. Default 30.")]
        [SettingPropertyGroup("{=hev_mcm_group_kits}Starting kits", GroupOrder = 7)]
        public int DominanceMargin { get; set; } = 30;

        // ---- Shopping ---------------------------------------------------------

        [SettingPropertyBool("{=hev_mcm_purchases}Lords buy their own gear", RequireRestart = false, Order = 0,
            HintText = "{=hev_mcm_purchases_hint}Lords visiting a town buy better versions of what they already use, with their clan's money. They never change how they fight and never fill an empty slot.")]
        [SettingPropertyGroup("{=hev_mcm_group_shopping}Shopping", GroupOrder = 6)]
        public bool EnablePurchases { get; set; } = true;

        [SettingPropertyFloatingInteger("{=hev_mcm_share}Share of their gold spent per town visit", 0f, 1f, "0.00",
            RequireRestart = false, Order = 2,
            HintText = "{=hev_mcm_share_hint}How much of their gold a lord may spend in one town. Higher: better gear sooner. Lower: poorer lords, slower to re-equip after a robbery. Default 0.30.")]
        [SettingPropertyGroup("{=hev_mcm_group_shopping}Shopping", GroupOrder = 6)]
        public float SpendingShare { get; set; } = 0.30f;

        [SettingPropertyFloatingInteger("{=hev_mcm_reserve}Gold kept back for troop wages", 0f, 10f, "0.00",
            RequireRestart = false, Order = 3,
            HintText = "{=hev_mcm_reserve_hint}Clans never spend this gold on gear, so they can always pay their troops. 1.00 is the game's own safety margin; 0 removes it.")]
        [SettingPropertyGroup("{=hev_mcm_group_shopping}Shopping", GroupOrder = 6)]
        public float ReserveMultiplier { get; set; } = 1.0f;

        // Listed in CultureChoice's own order, so the selected index is the value.
        [SettingPropertyDropdown("{=hev_mcm_culture}Culture favoured when buying", RequireRestart = false, Order = 4,
            HintText = "{=hev_mcm_culture_hint}Gear of this culture counts 25% better to a lord, so they mostly dress in its style but still take a clearly better foreign piece. Basic kits always follow their own culture.")]
        [SettingPropertyGroup("{=hev_mcm_group_shopping}Shopping", GroupOrder = 6)]
        public Dropdown<string> ShoppingCulture { get; set; } =
            new Dropdown<string>(new string[]
            {
                "{=hev_mcm_culture_clan}The clan's culture",
                "{=hev_mcm_culture_own}The lord's own culture",
                "{=hev_mcm_culture_none}No preference"
            }, 1);

        [SettingPropertyBool("{=hev_mcm_own_armour}Only armour of the favoured culture", RequireRestart = false, Order = 5,
            HintText = "{=hev_mcm_own_armour_hint}Lords never buy or wear foreign armour or horse harness. Gear of no culture is still allowed. Most cultures have a single pair of boots, so expect lords' boots to match.")]
        [SettingPropertyGroup("{=hev_mcm_group_shopping}Shopping", GroupOrder = 6)]
        public bool OwnCultureArmorOnly { get; set; } = false;

        [SettingPropertyBool("{=hev_mcm_own_weapons}Only weapons of the favoured culture", RequireRestart = false, Order = 6,
            HintText = "{=hev_mcm_own_weapons_hint}Lords never buy or take foreign weapons; weapons of no culture are still allowed. Only the Empire and Vlandia make crossbows, so other cultures' crossbowmen stop upgrading.")]
        [SettingPropertyGroup("{=hev_mcm_group_shopping}Shopping", GroupOrder = 6)]
        public bool OwnCultureWeaponsOnly { get; set; } = false;

        // ---- Gear limits: what a lord may wear, from a kit or a market --------------

        [SettingPropertyInteger("{=hev_mcm_skill_per_tier}Combat skill needed per gear tier", 1, 400, "0", RequireRestart = false, Order = 0,
            HintText = "{=hev_mcm_skill_per_tier_hint}A lord may wear one more tier of gear for every this many points of combat skill. Lower means better-equipped lords. The first setting to change if lords look too poor or too rich.")]
        [SettingPropertyGroup("{=hev_mcm_group_limits}Gear limits", GroupOrder = 5)]
        public int SkillPerTier { get; set; } = 28;

        [SettingPropertyFloatingInteger("{=hev_mcm_skill_weight}How much fighting skill counts", 0f, 10f, "0.00",
            RequireRestart = false, Order = 1,
            HintText = "{=hev_mcm_skill_weight_hint}How much a lord's own combat skill decides the best gear they may wear. 1.00 is normal; 0 ignores skill.")]
        [SettingPropertyGroup("{=hev_mcm_group_limits}Gear limits", GroupOrder = 5)]
        public float SkillWeight { get; set; } = 1.0f;

        [SettingPropertyFloatingInteger("{=hev_mcm_clan_weight}How much clan rank counts", 0f, 10f, "0.00",
            RequireRestart = false, Order = 2,
            HintText = "{=hev_mcm_clan_weight_hint}0 by default: a clan's rank does not decide its lords' gear. Raise it to let great clans dress their lords well whatever their skill.")]
        [SettingPropertyGroup("{=hev_mcm_group_limits}Gear limits", GroupOrder = 5)]
        public float ClanWeight { get; set; } = 0.0f;

        [SettingPropertyInteger("{=hev_mcm_min_tier}Lowest gear tier for anyone", 1, 6, "0", RequireRestart = false, Order = 3,
            HintText = "{=hev_mcm_min_tier_hint}Every lord may wear gear of at least this tier, however unskilled.")]
        [SettingPropertyGroup("{=hev_mcm_group_limits}Gear limits", GroupOrder = 5)]
        public int MinimumTier { get; set; } = 1;


        // ---- Caravans ------------------------------------------------------------

        [SettingPropertyFloatingInteger("{=hev_mcm_commission}Caravan leader's commission", 0f, 1f, "0.00",
            RequireRestart = false, Order = 0,
            HintText = "{=hev_mcm_commission_hint}The share of a caravan's profit its leader keeps to buy their own armour. Higher: better-armed leaders, less profit for you. Nothing is taken once they have nothing to improve.")]
        [SettingPropertyGroup("{=hev_mcm_group_caravans}Caravans", GroupOrder = 4)]
        public float CaravanGearShare { get; set; } = 0.20f;

        // ---- Robbery ---------------------------------------------------------------

        [SettingPropertyBool("{=hev_mcm_robbery}Lords rob their prisoners", RequireRestart = false, Order = 0,
            HintText = "{=hev_mcm_robbery_hint}Turns robbery on or off. Captors may take a prisoner's weapons and armour, depending on their character; the gear can be won back. You rob by talking to your prisoners.")]
        [SettingPropertyGroup("{=hev_mcm_group_robbery}Robbery", GroupOrder = 3)]
        public bool EnableCaptureLoss { get; set; } = true;

        [SettingPropertyFloatingInteger("{=hev_mcm_robbery_rate}How often lords rob", 0f, 2f, "0.00",
            RequireRestart = false, Order = 1,
            HintText = "{=hev_mcm_robbery_rate_hint}1.00 is the normal rate. 2.00 doubles every captor's chance; 0 stops AI lords robbing, though you still can by talking to prisoners.")]
        [SettingPropertyGroup("{=hev_mcm_group_robbery}Robbery", GroupOrder = 3)]
        public float RobberyRate { get; set; } = 1.0f;

        [SettingPropertyInteger("{=hev_mcm_robbery_relation}Relation lost per robbery", 0, 30, "0",
            RequireRestart = false, Order = 2,
            HintText = "{=hev_mcm_robbery_relation_hint}Relation the robber's clan loses with the robbed clan, for you and AI lords alike; half against a dishonourable prisoner. Never below -30, so robbery alone gets nobody executed.")]
        [SettingPropertyGroup("{=hev_mcm_group_robbery}Robbery", GroupOrder = 3)]
        public int RobberyRelationLoss { get; set; } = 12;

        // ---- Your own clan ----------------------------------------------------------

        [SettingPropertyBool("{=hev_mcm_own_clan}Also equip my clan's heroes", RequireRestart = false, Order = 0,
            HintText = "{=hev_mcm_own_clan_hint}Your family and the companions leading your parties and caravans get basic kits and buy gear like other lords. Turn off to equip them yourself. Heroes in your own party are never touched.")]
        [SettingPropertyGroup("{=hev_mcm_group_clan}Your own clan", GroupOrder = 2)]
        public bool ManageOwnClan { get; set; } = true;

        // ---- Diagnostics --------------------------------------------------------

        [SettingPropertyBool("{=hev_mcm_log}Keep a log (hev.log)", RequireRestart = false, Order = 0,
            HintText = "{=hev_mcm_log_hint}Writes what the mod does to hev.log, in Bannerlord's logs folder. Useful for bug reports; the report below needs it on.")]
        [SettingPropertyGroup("{=hev_mcm_group_diagnostics}Diagnostics", GroupOrder = 1)]
        public bool EnableLogging { get; set; } = true;

        /// <summary>
        /// The census, without the developer console.
        ///
        /// Worth having for a reason that took a live campaign to notice. The
        /// console only opens with cheat_mode = 1 in engine_config.txt, and
        /// cheat mode is not a quiet flag: PartyScreenHelper.OpenScreenAsNormal
        /// diverts to OpenScreenAsCheat and fills the party screen from
        /// GetRosterWithAllGameTroops, while the inventory screen stocks its
        /// far side with the whole item catalogue. Turning the console on to
        /// read a diagnostic therefore turns the game into a sandbox, which is
        /// a steep price for a log file. This button costs nothing and leaves
        /// cheat mode off.
        /// </summary>
        [SettingPropertyButton("{=hev_mcm_census}Write a report on every lord",
            Content = "{=hev_mcm_census_run}Run",
            RequireRestart = false,
            Order = 1,
            HintText = "{=hev_mcm_census_hint}Writes every lord's gear, skills and traits to hev.log, for bug reports. Changes nothing in your game. Needs the log on.")]
        [SettingPropertyGroup("{=hev_mcm_group_diagnostics}Diagnostics", GroupOrder = 1)]
        public Action RunCensus { get; set; } = Census;

        /// <summary>
        /// Guarded the same way every other entry point in this mod is: a
        /// diagnostic must never be the thing that takes a campaign down.
        /// </summary>
        private static void Census()
        {
            try
            {
                if (Campaign.Current == null)
                {
                    ModLog.Info("CENSUS refused: no campaign is running");
                    return;
                }

                Diagnostics.RunCensus(HeroLoadoutBehavior.ClanWeight, HeroLoadoutBehavior.SkillWeight,
                                      HeroLoadoutBehavior.MinimumTier, HeroLoadoutBehavior.DominanceMargin);
            }
            catch (Exception ex)
            {
                ModLog.Error("census failed: " + ex.GetType().Name + " " + ex.Message);
            }
        }
    }
}
