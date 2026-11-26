using HeroesEvolve.Core;

namespace HeroesEvolve.Tests
{
    /// <summary>
    /// What a robbery costs, how surely it is answered, and how the census
    /// counts both.
    /// </summary>
    public static class RobberyCostTests
    {
        public static void RunAll()
        {
            WhatItCosts();
            ARobberyStopsAtTheFloor();
            TheFloorIsAboveEveryExecution();
            VengeanceSettlesTheAccount();
            AnOathRemembersWhatItCost();
            AHouseThatIsOwedCollects();
            TheTallyCountsWhatHappened();
        }

        private static void ARobberyStopsAtTheFloor()
        {
            // Well above it, the price as asked.
            Check.Equal(-12, RobberyCost.WithinFloor(0, -12), "a neutral house pays the full price");
            Check.Equal(-12, RobberyCost.WithinFloor(60, -12), "and so does a friendly one");
            Check.Equal(-12, RobberyCost.WithinFloor(-18, -12), "and one that lands exactly on the floor");

            // Near it, only the way down to it.
            Check.Equal(-10, RobberyCost.WithinFloor(-20, -12), "ten left above the floor, ten charged");
            Check.Equal(-5, RobberyCost.WithinFloor(-25, -6), "a reprisal is cut the same way");
            Check.Equal(-1, RobberyCost.WithinFloor(-29, -12), "one left, one charged");

            // On it or past it, nothing: whatever put them there was not this.
            Check.Equal(0, RobberyCost.WithinFloor(RobberyCost.Floor, -12), "nothing at the floor");
            Check.Equal(0, RobberyCost.WithinFloor(-70, -12), "and nothing below it, never adding to it");

            // Only ever cuts a price, never makes one.
            Check.Equal(0, RobberyCost.WithinFloor(-10, 0), "a free robbery stays free");
            Check.Equal(0, RobberyCost.WithinFloor(-70, 0), "wherever the houses stand");

            // Robbing the same house again and again ends on the floor, not past it.
            int standing = 40;
            for (int robbery = 0; robbery < 20; robbery++)
            {
                standing += RobberyCost.WithinFloor(standing, RobberyCost.Standing);
            }
            Check.Equal(RobberyCost.Floor, standing, "twenty robberies of one house end at the floor");
        }

        private static void VengeanceSettlesTheAccount()
        {
            // What the robbery asked comes back, and only that.
            Check.Equal(12, RobberyCost.Settled(RobberyCost.Standing), "a robbery avenged gives back its twelve");
            Check.Equal(6, RobberyCost.Settled(PlunderRules.AfterReprisal(RobberyCost.Standing, true)),
                        "and six for a man who had it coming");
            Check.Equal(0, RobberyCost.Settled(0), "a robbery that cost nothing gives back nothing");

            // Robbed and avenged, two houses end where they began.
            int standing = 5;
            standing += RobberyCost.WithinFloor(standing, RobberyCost.Standing);
            standing += RobberyCost.Settled(RobberyCost.Standing);
            Check.Equal(5, standing, "robbed and avenged, the houses are quits");
        }

        private static void AnOathRemembersWhatItCost()
        {
            // Every price a robbery can charge comes back out of its oath's date.
            double now = 4567891234.6;
            for (int charged = 0; charged <= RobberyCost.MaxStamp; charged++)
            {
                long stamp = RobberyCost.Stamp(now, charged);
                int read;
                Check.True(RobberyCost.ReadStamp(stamp, out read) && read == charged,
                           "an oath that cost " + charged + " says so");
                Check.True(stamp <= now, "and is never dated after the robbery, cost " + charged);
                Check.True(now - stamp < 2000, "nor more than two seconds before it, cost " + charged);
            }

            // At the very start of a second there is no room above, so it goes
            // back one.
            long early = RobberyCost.Stamp(9000.0, 12);
            int early12;
            Check.True(RobberyCost.ReadStamp(early, out early12) && early12 == 12 && early <= 9000,
                       "a robbery at the turn of a second is stamped in the one before");

            // A price outside what the options allow is kept inside it.
            int clamped;
            RobberyCost.ReadStamp(RobberyCost.Stamp(now, 99), out clamped);
            Check.Equal(RobberyCost.MaxStamp, clamped, "nothing above the most a robbery can cost");
            RobberyCost.ReadStamp(RobberyCost.Stamp(now, -5), out clamped);
            Check.Equal(0, clamped, "and nothing below nothing");

            // Oaths sworn before the stamp, dated by the clock as it ran, are
            // not mistaken for one.
            int none;
            Check.False(RobberyCost.ReadStamp(4567891234.6, out none), "a time with a fraction is no stamp");
            Check.False(RobberyCost.ReadStamp(4567891123.0, out none), "nor a whole one outside the stamp's range");
            Check.False(RobberyCost.ReadStamp(4567891531.0, out none), "nor one just past it");
        }

        private static void TheFloorIsAboveEveryExecution()
        {
            // Bannerlord v1.5.7 executes the player's people and the player
            // himself only below lines of its own (GameExecutions). The floor
            // exists to stay above all of them, for every captor.
            for (int mercy = -2; mercy <= 2; mercy++)
            {
                Check.False(GameExecutions.MayExecutePlayer(RobberyCost.Floor, mercy),
                            "no captor executes the player at the floor, mercy " + mercy);
            }
            Check.False(GameExecutions.MayExecuteClanMember(RobberyCost.Floor),
                        "and no house executes his people at it");

            // And it is not set higher than it needs to be: one below it the
            // most merciful captor alive would be allowed to.
            Check.True(GameExecutions.MayExecutePlayer(RobberyCost.Floor - 1, 2),
                       "one point under the floor the game's own line begins");
            Check.False(GameExecutions.MayExecutePlayer(-40, 0), "an ordinary captor waits until under -50");
            Check.True(GameExecutions.MayExecutePlayer(-51, 0), "and then may");
            Check.True(GameExecutions.MayExecutePlayer(-61, -1), "a cruel one from -60, being cruel");
            Check.False(GameExecutions.MayExecuteClanMember(-49), "his people are safe above -50");
            Check.True(GameExecutions.MayExecuteClanMember(-50), "and not at it");
        }

        private static void WhatItCosts()
        {
            // Standing with the house he robbed, and half of it against a
            // scoundrel who is not his friend.
            Check.Equal(-12, RobberyCost.Standing, "a robbery costs twelve with the robbed man's house");
            Check.Equal(-6, PlunderRules.AfterReprisal(RobberyCost.Standing, true),
                        "and six when the man had it coming");

            // The game's Honor figure for an execution, as shipped in v1.4.8
            // and v1.5.7 alike.
            Check.Equal(-1000, RobberyCost.ExecutionHonor, "an execution costs a thousand Honor");
            Check.Equal(-500, RobberyCost.Of(RobberyCost.ExecutionHonor), "half an execution's Honor");
            Check.Equal(-250, PlunderRules.AfterReprisal(RobberyCost.Of(RobberyCost.ExecutionHonor), true),
                        "a quarter against a scoundrel");
            Check.Equal(-10, PlunderRules.AfterReprisal(RobberyCost.MercyXp, true),
                        "and the small mark on Mercy halves with it");

            Check.Equal(0, RobberyCost.Of(0), "nothing halves to nothing");
            Check.Equal(0, RobberyCost.Of(-1), "and a price never rounds away from zero");
        }

        private static void AHouseThatIsOwedCollects()
        {
            const PlunderRules.Kinship Stranger = PlunderRules.Kinship.None;

            // For certain, whoever he is and however little he cares for
            // robbery, at the dial's normal setting.
            Check.True(PlunderRules.Vengeance(0, Stranger, 1f) == 1f,
                       "a house that is owed always collects");
            Check.True(PlunderRules.Vengeance(0, Stranger, 0f) == 0f,
                       "the campaign's dial still switches it off with everything else");
            Check.True(PlunderRules.Vengeance(0, Stranger, 0.5f) == 0.5f,
                       "and turns it down with everything else");
            Check.True(PlunderRules.Vengeance(0, Stranger, 2f) == 1f, "and past certain there is nothing");

            // A debt is a debt: how the two houses stand does not enter into
            // it, either way.
            Check.True(PlunderRules.Vengeance(80, Stranger, 1f) == PlunderRules.Vengeance(-80, Stranger, 1f),
                       "standing neither excuses a debt nor adds to it");

            // Blood is still blood.
            Check.True(PlunderRules.Vengeance(-30, PlunderRules.Kinship.Immediate, 1f) == 0f,
                       "a man does not collect from his own son");
            Check.True(PlunderRules.Vengeance(-80, PlunderRules.Kinship.Immediate, 1f) > 0f,
                       "unless they are past that");
            Check.True(PlunderRules.Vengeance(-30, PlunderRules.Kinship.Clan, 1f)
                       < PlunderRules.Vengeance(-30, Stranger, 1f),
                       "and a clansman is collected from less readily than a stranger");

            // Owed: every robbery is vengeance, including the ones his
            // character would have done anyway.
            Check.True(PlunderRules.Judge(0.02f, 0.06f, 0.10f, 1f) == PlunderRules.Motive.Vengeance,
                       "a man collecting a debt is not also committing an offence");
            Check.True(PlunderRules.Judge(0.9999f, 0.06f, 0.10f, 1f) == PlunderRules.Motive.Vengeance,
                       "and no draw lets the prisoner keep his arms");

            // With the dial turned down a debt is as unsure as everything else.
            Check.True(PlunderRules.Judge(0.40f, 0.03f, 0.05f, 0.5f) == PlunderRules.Motive.Vengeance,
                       "at half the dial, vengeance reaches half the captures");
            Check.True(PlunderRules.Judge(0.60f, 0.03f, 0.05f, 0.5f) == PlunderRules.Motive.None,
                       "and in the other half the prisoner keeps his arms");

            // A brute who is owed is no less sure than his own appetite.
            Check.True(PlunderRules.Judge(0.90f, 0.95f, 0.95f, 0.5f) == PlunderRules.Motive.Vengeance,
                       "the higher of the two bars is the one that counts");

            // Not owed: the plain reading, unchanged.
            Check.True(PlunderRules.Judge(0.02f, 0.06f, 0.10f, 0f) == PlunderRules.Motive.Character,
                       "with nothing owed his own doing is his own doing");
            Check.True(PlunderRules.Judge(0.08f, 0.06f, 0.10f, 0f) == PlunderRules.Motive.Justice,
                       "and past it only the prisoner's name is left to explain it");
        }

        private static void TheTallyCountsWhatHappened()
        {
            RobberyTally.Reset();
            Check.Equal("offences=0 oaths=0 vengeance=0 justice=0 bandits=0 floored=0 spared=0"
                        + " settled=0 restored=0",
                        RobberyTally.Describe(), "an empty session");

            RobberyTally.Offence();
            RobberyTally.Oath();
            RobberyTally.Avenged();
            RobberyTally.Justified();
            RobberyTally.Bandit();
            RobberyTally.Bandit();

            // Charged what was asked: the floor did nothing, nothing counted.
            RobberyTally.Charged(-12, -12);
            // Cut by the floor, from twelve to five and from six to nothing.
            RobberyTally.Charged(-12, -5);
            RobberyTally.Charged(-6, 0);

            // Two accounts settled by vengeance, twelve and six given back.
            RobberyTally.Settle(12);
            RobberyTally.Settle(6);

            Check.Equal("offences=1 oaths=1 vengeance=1 justice=1 bandits=2 floored=2 spared=13"
                        + " settled=2 restored=18",
                        RobberyTally.Describe(), "each kind counted once, what the floor spared, what vengeance settled");

            RobberyTally.Reset();
            Check.Equal(0, RobberyTally.Offences + RobberyTally.Oaths + RobberyTally.Vengeance
                           + RobberyTally.Justice + RobberyTally.Bandits
                           + RobberyTally.Floored + RobberyTally.Spared
                           + RobberyTally.Settled + RobberyTally.Restored,
                        "a new session starts from nothing");
        }
    }
}
