using Assets.Code;
using Assets.Code.Modding;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Duelist
{
    public class ModCore : ModKernel
    {
        private static ModCore modCore;

        private static CommunityLib.ModCore comLib;

        private ComLibHooks comLibHooks;

        public int majorVersion = 0;

        private Dictionary<UA, Ch_ChallengeToDuel> duelChallenges;

        public List<Tuple<UA, UA>> pendingDuels;

        public Dictionary<Location, List<UAE_Duelist>> duelistsByLocation;

        public bool tryGetDualistsAtLocation(Location loc, out List<UAE_Duelist> duelists)
        {
            if (loc == null)
            {
                duelists = null;
                return false;
            }

            if (duelistsByLocation == null) // If not intialised, create the dictionary and initialize it.
            {
                duelistsByLocation = new Dictionary<Location, List<UAE_Duelist>>();

                duelists = new List<UAE_Duelist>();

                foreach (Location l in loc.map.locations)
                {
                    foreach (Unit u in l.units)
                    {
                        if (!(u is UAE_Duelist duelist) || duelist.isDead)
                        {
                            continue;
                        }

                        duelists.Add(duelist);
                    }

                    if (duelists.Count > 0)
                    {
                        duelistsByLocation.Add(l, duelists.ToList());
                        duelists.Clear();
                    }
                }

                return duelistsByLocation.TryGetValue(loc, out duelists);
            }

            if (!duelistsByLocation.TryGetValue(loc, out duelists))
            {
                return false;
            }

            if (duelists == null || duelists.Count == 0)
            {
                duelistsByLocation.Remove(loc);
                return false;
            }

            for (int i = duelists.Count - 1; i >= 0; i--)
            {
                UAE_Duelist duelist = duelists[i];
                if (duelist == null || duelist.isDead || duelist.location != loc)
                {
                    duelists.RemoveAt(i);
                }
            }

            if (duelists.Count == 0)
            {
                duelistsByLocation.Remove(loc);
                duelists = null;
                return false;
            }

            return true;
        }

        public List<T_Champion> champions;

        public static bool opt_oldPortraits = false;

        public static bool opt_oldBrightPortraits = false;

        public static ModCore Get() => modCore;

        public static CommunityLib.ModCore GetComLib() => comLib;

        public override void onModsInitiallyLoaded()
        {
            HarmonyPatches.PatchingInit();
        }

        public override void receiveModConfigOpts_bool(string optName, bool value)
        {
            if (optName == "Old Bright Portraits")
            {
                opt_oldBrightPortraits = value;
            }
            else if (optName == "Old Portraits")
            {
                opt_oldPortraits = value;
            }
        }

        public override void beforeMapGen(Map map)
        {
            modCore = this;
            majorVersion = 2;

            Get().getModKernels(map);

            Get().duelChallenges = new Dictionary<UA, Ch_ChallengeToDuel>();
            Get().pendingDuels = new List<Tuple<UA, UA>>();
            Get().champions = new List<T_Champion>();
        }

        public override void afterLoading(Map map)
        {
            modCore = this;

            Get().getModKernels(map);

            Get().duelChallenges = new Dictionary<UA, Ch_ChallengeToDuel>();

            if (Get().pendingDuels == null)
            {
                Get().pendingDuels = new List<Tuple<UA, UA>>();
            }

            if (Get().champions == null)
            {
                Get().champions = new List<T_Champion>();
            }

            foreach (Location location in map.locations)
            {
                if (location.settlement is  SettlementHuman settlementHuman)
                {
                    foreach (Challenge challenge in settlementHuman.customChallenges)
                    {
                        if (challenge is Ch_ChallengeToDuel duel)
                        {
                            if (!duelChallenges.ContainsKey(duel.target))
                            {
                                duelChallenges.Add(duel.target, duel);
                            }
                        }
                    }
                }
            }

            updateSave(map);
        }

        private void updateSave(Map map)
        {
            if (majorVersion != 2)
            {
                majorVersion = 2;
                // Throw update message.

                foreach (Location loc in map.locations)
                {
                    foreach (Unit u in loc.units)
                    {
                        if (!(u is UAE_Duelist duelist))
                        {
                            continue;
                        }

                        if (!tryGetDualistsAtLocation(loc, out List<UAE_Duelist> duelists))
                        {
                            duelistsByLocation.Add(loc, new List<UAE_Duelist> { duelist });
                        }
                        else if (duelists == null)
                        {
                            duelistsByLocation[loc] = new List<UAE_Duelist> { duelist };
                        }
                        else if (!duelists.Contains(duelist))
                        {
                            duelists.Add(duelist);
                        }

                        duelist.repopulateDuels();
                    }
                }
            }
        }

        private void getModKernels(Map map)
        {
            foreach (ModKernel kernel in map.mods)
            {
                if (kernel is CommunityLib.ModCore core)
                {
                    comLib = core;

                    comLibHooks = new ComLibHooks(map, core.HookRegistry);
                    break;
                }
            }
        }

        public override void afterMapGenAfterHistorical(Map map)
        {
            if (!map.tutorial)
            {
                map.overmind.agentsGeneric.Add(new UAE_Abstraction_Duelist(map));
            }
        }

        public override void onTurnEnd(Map map)
        {
            Get().pendingDuels.Clear();
        }

        public override void onTurnStart(Map map)
        {
            if (!map.burnInComplete)
            {
                return;
            }

            Dictionary<UA, Ch_ChallengeToDuel> oldDuelChallenges = new Dictionary<UA, Ch_ChallengeToDuel>(duelChallenges); // Copy the current duel challenges to a local dictionary.
            duelChallenges.Clear(); // Clear the original for repopulation.
            foreach (Unit unit in map.units) // Check all units for those valid as targets for the Challenge To Duel challenge at their home locations, recording, and conditionally instantiating, the challenges for valid targets.
            {
                if (unit.isDead || unit.isCommandable())
                {
                    continue;
                }

                if (!(unit is UA ua) || unit is UAEN)
                {
                    continue;
                }

                if (ua == map.awarenessManager.chosenOne)
                {
                    continue;
                }

                if (ua.person == null || ua.homeLocation < 0 || ua.homeLocation >= map.locations.Count)
                {
                    continue;
                }

                Location home = map.locations[unit.homeLocation];

                if (!(home.settlement is SettlementHuman settlementHuman))
                {
                    continue;
                }

                Ch_ChallengeToDuel duel = (Ch_ChallengeToDuel)settlementHuman.customChallenges.FirstOrDefault(ch => ch is Ch_ChallengeToDuel d && d.target == ua);
                if (duel == null) // If the agent is a valid target, but their home location does not have the corresponding challenge, create and add it.
                {
                    duel = new Ch_ChallengeToDuel(home, ua);
                    settlementHuman.customChallenges.Add(duel);
                } // Otherwise use the existing challenge.

                duelChallenges.Add(ua, duel);
            }

            foreach (KeyValuePair<UA, Ch_ChallengeToDuel> kvp in oldDuelChallenges) // Go through all previously recorded Challenge To Duel challenges.
            {
                UA ua = kvp.Key;
                Ch_ChallengeToDuel oldDuel = kvp.Value;
                if (!duelChallenges.TryGetValue(ua, out Ch_ChallengeToDuel currentDuel) || currentDuel != oldDuel)
                {
                    oldDuel.location.settlement?.customChallenges.Remove(oldDuel);
                }
            }

            foreach (KeyValuePair<Location, List<UAE_Duelist>> kvp in duelistsByLocation.ToList())
            {
                Location loc = kvp.Key;
                List<UAE_Duelist> duelists = kvp.Value;
                if (duelists == null || duelists.Count == 0)
                {
                    duelistsByLocation.Remove(loc);
                    continue;
                }

                for (int i = duelists.Count - 1; i >= 0; i--)
                {
                    UAE_Duelist duelist = duelists[i];
                    duelist.repopulateDuels();
                }
            }
        }

        public override void onAgentAIDecision(UA ua)
        {
            if (ua.task is Task_PerformChallenge tChallenge && tChallenge.challenge is Rt_ChampionDuel duel)
            {
                if (duel.target.location != ua.location)
                {
                    ua.task = null;
                    return;
                }
                duel.onImmediateBegin(ua);
            }
            else if (ua.task is Task_GoToPerformChallenge tGoChallenge && tGoChallenge.challenge is Rt_ChampionDuel duel2)
            {
                if (duel2.target.location != ua.location)
                {
                    ua.task = null;
                    return;
                }
                duel2.onImmediateBegin(ua);
            }
        }

        public override string interceptCombatOutcomeEvent(string currentlyChosenEvent, UA victor, UA defeated, BattleAgents battleAgents)
        {
            if (battleAgents is BattleAgents_Duel duel)
            {
                if (defeated.isDead)
                {
                    if (victor.isCommandable())
                    {
                        if (victor == duel.att)
                        {
                            return "duelist.duelVictoryAttackingLethal";
                        }
                        else
                        {
                            return "duelist.duelVictoryDefendingLethal";
                        }
                    }
                    else if (defeated.isCommandable())
                    {
                        if (defeated == duel.att)
                        {
                            return "duelist.duelDefeatAttackingLethal";
                        }
                        else
                        {
                            return "duelist.duelDefeatDefendingLethal";
                        }
                    }
                }
                else
                {
                    if (victor.isCommandable())
                    {
                        if (victor == duel.att)
                        {
                            return "duelist.duelVictoryAttackingRetreat";
                        }
                        else
                        {
                            return "duelist.duelVictoryDefendingRetreat";
                        }
                    }
                    else if (defeated.isCommandable())
                    {
                        if (defeated == duel.att)
                        {
                            return "duelist.duelDefeatAttackingRetreat";
                        }
                        else
                        {
                            return "duelist.duelDefeatDefendingRetreat";
                        }
                    }
                }
            }

            return currentlyChosenEvent;
        }
    }
}
