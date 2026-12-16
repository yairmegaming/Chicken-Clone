using System;

public static class AcademyRealmMilestones
{
    public static long GetMarkReward(int realm, long perRealm = 2L)
    {
        ValidateRealm(realm);
        if (perRealm < 0 || perRealm > long.MaxValue / Essence.MaximumTier)
        {
            throw new ArgumentOutOfRangeException("perRealm");
        }
        return perRealm * realm;
    }

    public static long GetShardReward(int realm, long perRealm = 5L)
    {
        ValidateRealm(realm);
        if (perRealm < 0 || perRealm > long.MaxValue / Essence.MaximumTier)
        {
            throw new ArgumentOutOfRangeException("perRealm");
        }
        return perRealm * realm;
    }

    public static long GetSigilReward(int realm, int everyRealms = 4)
    {
        ValidateRealm(realm);
        if (everyRealms < 1 || everyRealms > Essence.MaximumTier)
        {
            throw new ArgumentOutOfRangeException("everyRealms");
        }
        return realm % everyRealms == 0 ? 1L : 0L;
    }

    private static void ValidateRealm(int realm)
    {
        if (realm < 1 || realm > Essence.MaximumTier)
        {
            throw new ArgumentOutOfRangeException("realm");
        }
    }
}
