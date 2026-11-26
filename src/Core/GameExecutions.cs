namespace HeroesEvolve.Core
{
    /// <summary>
    /// When Bannerlord itself lets a captor execute a captive, as v1.5.7
    /// decides it. Written here so the robbery floor can be held against it in
    /// a test and the census can count who stands past it; nothing in the mod
    /// executes anybody.
    ///
    /// Read from ExecutionCampaignBehavior, where the figures are literals:
    ///
    /// CalculatePlayerExecutionProbability, the player held by a lord: none
    /// unless his house stands below Mercy x 10 - 50 with the player's, then
    /// (-standing x 0.3 - Mercy x 5)%. The most merciful captor's line is -30,
    /// the cruellest's -70. A house in blood feud with the player executes
    /// him for certain.
    ///
    /// CalculatePlayerClanMemberExecutionProbability, one of the player's
    /// clan held by a lord: none unless the captor's house stands at -50 or
    /// worse with the player's, then the same formula; in blood feud it rises
    /// with every day held.
    ///
    /// Both read Clan.GetRelationWithClan, the standing between the two
    /// houses' leaders, which is the number a robbery moves.
    /// </summary>
    public static class GameExecutions
    {
        /// <summary>Where a captor of neutral Mercy may begin to execute the player.</summary>
        public const int PlayerLine = -50;

        /// <summary>How far each level of the captor's Mercy moves that line.</summary>
        public const int PlayerLinePerMercy = 10;

        /// <summary>Where a house may begin to execute the player's clan.</summary>
        public const int ClanMemberLine = -50;

        /// <summary>Whether a captor of this Mercy, whose house stands so with the player's, may execute him.</summary>
        public static bool MayExecutePlayer(int captorHouseStanding, int captorMercy)
        {
            return captorHouseStanding < captorMercy * PlayerLinePerMercy + PlayerLine;
        }

        /// <summary>Whether a house standing so with the player's may execute one of his clan it holds.</summary>
        public static bool MayExecuteClanMember(int captorHouseStanding)
        {
            return captorHouseStanding <= ClanMemberLine;
        }
    }
}
