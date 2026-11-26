namespace HeroesEvolve.Core
{
    /// <summary>
    /// What a robbery costs the man who did it, apart from the vengeance sworn
    /// on him for it (VengeanceOaths).
    ///
    /// Two prices, and only one of them is new. His house loses standing with
    /// the house he robbed, much as it always has. And the player, who alone
    /// has a name that moves, loses half of what the game takes from it for
    /// an execution (ExecutionHonor).
    ///
    /// Both are halved against a prisoner without honour who is not the
    /// robber's friend, which is the game's own discount for the same case
    /// (PlunderRules.IsReprisal).
    /// </summary>
    public static class RobberyCost
    {
        /// <summary>
        /// Standing with the robbed man's house.
        ///
        /// Twelve, which is what the player paid before any of this. An AI
        /// lord paid ten, and paid it whoever the prisoner was, for no reason
        /// anybody wrote down; one figure and one discount serve both now
        /// (PlunderRules.AfterReprisal). For an AI lord it comes to much what
        /// it was: about one prisoner in five has no honour, and twelve four
        /// times in five with six the fifth is 10.8.
        ///
        /// For two versions that never shipped it was a great deal more:
        /// thirty with his clan, fifteen with each of his friends and five
        /// with every house of his kingdom, half the game's price for an
        /// execution. That was built to make the people a robbery wrongs
        /// likelier to rob the robber, when the standing between two houses
        /// was the only thing there was to carry a grievance. The oath
        /// carries it now, exactly and in one direction, and the wide charge
        /// had a price of its own: simulated over thirteen years it doubled
        /// the pairs of houses at minus thirty or worse, where this leaves
        /// the map within a tenth of a point of where the old ten left it.
        /// </summary>
        public const int Standing = -12;

        /// <summary>
        /// The lowest a robbery can bring two houses: it charges only the way
        /// down to here, and nothing once they stand here or worse.
        ///
        /// Bannerlord v1.5.7 executes captives on standing alone: the player's
        /// people below -50 and the player himself below a line his captor's
        /// Mercy moves, -30 for the most merciful (GameExecutions). The price
        /// was set when neither was there, and at twelve a robbery a war's
        /// worth of them took whole kingdoms past both, so a player who robbed
        /// watched his companions beheaded by houses he had only stripped. A
        /// robbed house resents the robber; it does not want him dead for it.
        /// Whatever takes two houses further than this is something else,
        /// which the game prices on its own.
        ///
        /// A standing, not a share: two houses already this low stay where
        /// they are, and what a robbery would have cost them is not banked
        /// against a later rise.
        /// </summary>
        public const int Floor = -30;

        /// <summary>
        /// A price in standing once the floor has had its say, given how the
        /// two houses stand before it is charged. Only ever cuts a price.
        /// </summary>
        public static int WithinFloor(int standingNow, int cost)
        {
            if (cost >= 0) return cost;
            if (standingNow <= Floor) return 0;

            int room = Floor - standingNow;
            return cost > room ? cost : room;
        }

        /// <summary>
        /// What two houses get back when the robbed one collects its oath, for
        /// an oath that does not say what its robbery cost (ReadStamp): the
        /// price the rules ask, which is what every robbery cost before the
        /// floor. An oath that does say gives back exactly that.
        ///
        /// Either way a robbery answered leaves the two houses quits. Without
        /// it standing only ever fell by robbery, a little with every offence
        /// and never back, and over the years of a campaign that was a drift
        /// down for the whole map that nothing in the game had caused. An oath
        /// nobody collects keeps its price: that grievance is still open.
        /// </summary>
        public static int Settled(int askedPrice)
        {
            return askedPrice < 0 ? -askedPrice : 0;
        }

        /// <summary>Where in its second an oath's date carries its price.</summary>
        public const int StampBase = 500;

        /// <summary>The most a robbery can cost, the top of the options' range.</summary>
        public const int MaxStamp = 30;

        /// <summary>
        /// The date an oath is entered under, in campaign milliseconds, so that
        /// it carries what its robbery charged: the whole second, then
        /// StampBase plus the price. Never after nowMs and never two seconds
        /// before it.
        ///
        /// The oath is the game's own record and holds two men and a soldier,
        /// with no room for a figure. Without one a robbery the floor made
        /// free, or one the player's house was never charged for, was settled
        /// at full price when avenged: eight robberies of a house, five of
        /// them free at the floor, gave back ninety-six when collected, and
        /// two houses that had robbed each other blind ended friends. Its date
        /// is saved with it to the tick and is read by nothing finer than a
        /// day, so its last digits are room nobody else uses.
        /// </summary>
        public static long Stamp(double nowMs, int charged)
        {
            if (charged < 0) charged = 0;
            if (charged > MaxStamp) charged = MaxStamp;

            long second = (long)System.Math.Floor(nowMs / 1000.0);
            if (second * 1000 + StampBase + charged > nowMs) second--;
            return second * 1000 + StampBase + charged;
        }

        /// <summary>
        /// What an oath dated ms says its robbery charged, or false when the
        /// date is not a stamp. Oaths sworn before there was one are dated by
        /// the clock as it ran, which seldom lands on a whole millisecond and
        /// almost never in the stamp's thirty-one.
        /// </summary>
        public static bool ReadStamp(double ms, out int charged)
        {
            charged = 0;
            double whole = System.Math.Floor(ms);
            if (whole != ms) return false;

            long part = (long)whole % 1000;
            if (part < StampBase || part > StampBase + MaxStamp) return false;

            charged = (int)(part - StampBase);
            return true;
        }

        /// <summary>A robbery against an execution, for what it does to a name.</summary>
        public const int ExecutionDivisor = 2;

        /// <summary>
        /// The Honor the game takes from the player for executing a lord.
        ///
        /// Written here because the game no longer says it anywhere it can be
        /// read. Until v1.4.8 it was ExecutionRelationModel's
        /// PlayerExecutingHeroHonorPenalty, read while the campaign ran so a
        /// mod that repriced executions repriced robbery with them. v1.5.7
        /// removed the model, and the same thousand is now a literal inside
        /// TraitLevelingHelper.OnBloodFeudStarted, charged only when the
        /// executed man's Honor is not negative.
        /// </summary>
        public const int ExecutionHonor = -1000;

        /// <summary>
        /// What the act leaves on the robber's Mercy. Unchanged from when it
        /// was charged through TraitLevelingHelper.OnHostileAction, twenty to
        /// Honor and Mercy alike: Honor now pays half an execution, and until
        /// v1.5.7 the game charged an execution to Honor alone, so Mercy keeps
        /// the small mark it always took for a small cruelty.
        /// </summary>
        public const int MercyXp = -20;

        /// <summary>A robbery's share of what the game charges for an execution.</summary>
        public static int Of(int executionPenalty)
        {
            // Integer division truncates toward zero: a price never grows and
            // never changes sign on the way through.
            return executionPenalty / ExecutionDivisor;
        }
    }
}
