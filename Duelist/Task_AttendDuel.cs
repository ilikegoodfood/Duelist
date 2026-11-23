using Assets.Code;
using CommunityLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Duelist
{
    public class Task_AttendDuel : Task_AttackUnit
    {
        public bool flipRoles;

        public Task_AttendDuel(Unit self, Unit target, bool flipRoles = false)
            : base (self, target)
        {
            this.flipRoles = flipRoles;
        }

        public override string getShort()
        {
            return "Attending Duel";
        }

        public override string getLong()
        {
            return "This agent is off to answer a challenge to a duel by " + target.getName() + ".";
        }

        public override void turnTick(Unit unit)
        {
            if (target == null)
            {
                unit.task = null;
                return;
            }

            if (target.isDead || !target.location.units.Contains(target) || (unit.isCommandable() && target.isCommandable()) || unit == unit.map.awarenessManager.chosenOne || !(unit is UA ua))
            {
                unit.task = null;
                if (target.task is Task_PerformChallenge perform && perform.challenge is Ch_ChallengeToDuel c && c.target == unit)
                {
                    c.cancel(target as UA);
                }
                return;
            }

            if (!(target.task is Task_PerformChallenge performChallenge) || !(performChallenge.challenge is Ch_ChallengeToDuel challenge) || challenge.target != ua)
            {
                ua.challengesSinceRest += 2;

                bool dislike = false;
                if (Eleven.random.Next(4) == 0)
                {
                    ua.person.decreasePreference(target.personID + 10000);
                    dislike = true;
                }

                target.addMenace(ua.map.param.ua_menaceFromAttacking);
                ua.map.addUnifiedMessage(ua, target, target.getName() + " fled Duel", ua.getName() + " has made all reasonable haste to answer " + target.getName() + "'s call to a duel, but " + target.getName() + " has abandonned honour, and fled the challenge they themselves made. " + target.getName() + "has gained " + ua.map.param.ua_menaceFromAttacking + " menace" + (dislike? " and " + ua.getName() + " has lost respect for them." : "."), "Fled Duel");

                ua.task = null;
                return;
            }

            if (ua.location != target.location)
            {
                Location[] path = Pathfinding.getPathTo(ua.location, target.location);
                if (path == null)
                {
                    World.log("No path to target. Cancelling go to challenge");
                    unit.task = null;
                    challenge.cancel(target as UA, $"{ua.getName()} is unable to reach {target.getName()}.");
                    return;
                }

                int i = 0;
                while (ua.movesTaken < ua.getMaxMoves())
                {
                    if (ua.location != path[i])
                    {
                        path = Pathfinding.getPathTo(ua.location, target.location);
                        if (path == null)
                        {
                            World.log("No path to target. Cancelling go to challenge");
                            ua.task = null;
                            challenge.cancel(target as UA, $"{ua.getName()} is unable to reach {target.getName()}.");
                            return;
                        }
                        i = 0;
                    }

                    if (path.Length < 2)
                    {
                        break;
                    }

                    unit.map.adjacentMoveTo(unit, path[i + 1]);
                    unit.movesTaken++;

                    if (unit.location == target.location)
                    {
                        break;
                    }

                    i++;
                }
            }

            if (unit.location == target.location)
            {
                if (target.engagedBy == null && target.turnLastEngaged != unit.map.turn)
                {
                    if (unit is UA self && target is UA other)
                    {
                        unit.task = null;
                        if (self.isCommandable() || other.isCommandable())
                        {
                            if (unit.map.automatic)
                            {
                                BattleAgents_Duel duel;
                                if (flipRoles)
                                {
                                    duel = new BattleAgents_Duel(other, self);
                                }
                                else
                                {
                                    duel = new BattleAgents_Duel(self, other);
                                }
                                duel.automatic();
                            }
                            else
                            {
                                if (flipRoles)
                                {
                                    target.engaging = unit;
                                    unit.engagedBy = target;
                                    unit.turnLastEngaged = unit.map.turn;
                                    target.turnLastEngaged = unit.map.turn;
                                    ModCore.Get().pendingDuels.Add(new Tuple<UA, UA>(other, self));
                                }
                                else
                                {
                                    unit.engaging = target;
                                    target.engagedBy = unit;
                                    unit.turnLastEngaged = unit.map.turn;
                                    target.turnLastEngaged = unit.map.turn;
                                    ModCore.Get().pendingDuels.Add(new Tuple<UA, UA>(self, other));
                                }
                            }
                        }
                        else
                        {
                            if (flipRoles)
                            {
                                new BattleAgents_Duel(other, self)
                                {
                                    attackReason = "They were challenged to a duel by " + other.getName()
                                }.automatic();
                                other.addProfile(unit.map.param.ua_profileFromAttacking * 2 / 3);
                                other.addMenace(unit.map.param.ua_menaceFromAttacking / 3);
                            }
                            else
                            {
                                new BattleAgents_Duel(self, other)
                                {
                                    attackReason = "They were challenged to a duel by " + other.getName()
                                }.automatic();
                                other.addProfile((unit.map.param.ua_profileFromAttacking * 2) / 3);
                            }
                        }
                    }
                    unit.task = null;
                }
            }
        }
    }
}
