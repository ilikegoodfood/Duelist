using Assets.Code;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Duelist
{
    public class ComLibHooks
    {
        public ComLibHooks(Map map, CommunityLib.HooksDelegateRegistry registry)
        {
            registry.RegisterHook_onMoveTaken(onMoveTaken);
            registry.RegisterHook_onAgentBattleStarts(onAgentBattleStarts);
            registry.RegisterHook_onAgentBattle_Setup(onAgentBattle_Setup);
            registry.RegisterHook_interceptAgentBattleStep(interceptAgentBattleStep);
            registry.RegisterHook_onPopupBattleAgent_Populate(onPopupBattleAgent_Populate);
            registry.RegisterHook_onAgentAI_EndOfProcess(onAgentAI_EndOfProcess);
        }

        public void onMoveTaken(Unit u, Location locA, Location locB)
        {
            if (!CommunityLib.ModCore.Get().data.isPlayerTurn || locA == locB)
            {
                return;
            }

            if (!(u is UA ua) || ua is UAEN)
            {
                return;
            }

            UAE_Duelist duelist = ua as UAE_Duelist;
            ModCore core = ModCore.Get();
            if (core.tryGetDualistsAtLocation(locA, out List<UAE_Duelist> duelists))
            {
                for (int i = 0; i < duelists.Count; i++)
                {
                    UAE_Duelist other = duelists[i];
                    if (other == duelist)
                    {
                        continue;
                    }

                    Rt_Duel duel = other.duels.FirstOrDefault(d => d.target == ua);
                    if (duel != null)
                    {
                        other.rituals.Remove(duel);
                        other.duels.Remove(duel);
                    }
                }

                if (duelist != null)
                {
                    if (duelists.Remove(duelist) && duelists.Count == 0)
                    {
                        core.duelistsByLocation.Remove(locA);
                    }
                }
            }

            if (duelist != null)
            {
                if (!core.tryGetDualistsAtLocation(locB, out duelists))
                {
                    core.duelistsByLocation.Add(locB, new List<UAE_Duelist> { duelist });
                }
                else if (!duelists.Contains(duelist))
                {
                    duelists.Add(duelist);
                }

                foreach (Rt_Duel duel in duelist.duels)
                {
                    duelist.rituals.Remove(duel);
                }
                duelist.duels.Clear();

                foreach (Unit otherU in locB.units)
                {
                    if (!(otherU is UA otherUa) || otherU is UAEN || otherUa.isDead || otherU == duelist || (otherU.isCommandable() && duelist.isCommandable()))
                    {
                        continue;
                    }

                    Rt_Duel duel = new Rt_Duel(locB, otherUa);
                    duelist.duels.Add(duel);
                    duelist.rituals.Add(duel);
                }
            }

            if (core.tryGetDualistsAtLocation(locB, out duelists))
            {
                foreach (UAE_Duelist other in duelists)
                {
                    if (other == duelist || other.isDead || (other.isCommandable() && ua.isCommandable()))
                    {
                        continue;
                    }

                    if (!other.duels.Any(d => d.target == ua))
                    {
                        Rt_Duel duel = new Rt_Duel(locB, ua);
                        other.duels.Add(duel);
                        other.rituals.Add(duel);
                    }
                }
            }

            /* LEGACY CODE
            foreach (T_Champion champion in ModCore.Get().champions)
            {
                if (champion.getLocation() == locB)
                {
                    champion.populateDuels();
                }
            }
            */
        }

        public BattleAgents onAgentBattleStarts(UA att, UA def)
        {
            //Console.WriteLine("Duelist: Agent Battle Started");
            Tuple<UA, UA> pair = new Tuple<UA, UA>(att, def);
            if (ModCore.Get().pendingDuels.Contains(pair))
            {
                //Console.WriteLine("Duelist: Pending Duel Started");
                ModCore.Get().pendingDuels.Remove(pair);
                return new BattleAgents_Duel(att, def);
            }

            if (def.person != null)
            {
                if (def.person.traits.FirstOrDefault(t => t is T_HonourableDuel) != null)
                {
                    if (!(att is UAE))
                    {
                        //Console.WriteLine("Duelist: Duel Started");
                        return new BattleAgents_Duel(att, def);
                    }
                }
            }

            return null;
        }

        public void onAgentBattle_Setup(BattleAgents battle)
        {
            //Console.WriteLine("Duelist: Battle setup underway");
            if (battle is BattleAgents_Duel duel)
            {
                //Console.WriteLine("Duelist: Battle is Duel");
                duel.setup();
            }
        }

        public bool interceptAgentBattleStep(PopupBattleAgent popupBattle, BattleAgents battle, out bool battleOver)
        {
            //Console.WriteLine("Duelist: Battle intercept step hook called");
            if (battle is BattleAgents_Duel duel)
            {
                //Console.WriteLine("Duelist: Intercepting duel");
                battleOver = duel.stepAlt(popupBattle);
                return true;
            }

            battleOver = false;
            return false;
        }

        public void onPopupBattleAgent_Populate(PopupBattleAgent popupBattle, BattleAgents battle)
        {
            //Console.WriteLine("Duelist: Popup Battle populate hook called");
            if (battle is BattleAgents_Duel duel)
            {
                //Console.WriteLine("Duelist: Battle is Duel");
                duel.populatePopup(popupBattle);
            }
        }

        public void onAgentAI_EndOfProcess(UA ua, CommunityLib.AgentAI.AIData aiData, List<CommunityLib.AgentAI.ChallengeData> validChallengeData, List<CommunityLib.AgentAI.TaskData> validTaskData, List<Unit> visibleUnits)
        {
            if (ua.task is Task_PerformChallenge tChallenge && tChallenge.challenge is Rt_ChampionDuel duel)
            {
                duel.onImmediateBegin(ua);
            }
            else if (ua.task is Task_GoToPerformChallenge tGoChallenge && tGoChallenge.challenge is Rt_ChampionDuel duel2)
            {
                duel2.onImmediateBegin(ua);
            }
        }
    }
}
