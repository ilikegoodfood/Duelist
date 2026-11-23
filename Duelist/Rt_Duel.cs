using Assets.Code;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Duelist
{
    public class Rt_Duel : Ritual
    {
        public UA target;

        public Rt_Duel(Location location, UA target)
            : base(location)
        {
            this.target = target;
        }

        public override string getName()
        {
            return $"Duel {target.getName()}";
        }

        public override string getDesc()
        {
            return $"A duel is a unique form of combat where minions cannot take part, and which ends at the end of the round during which first blood was spilled.";
        }

        public override string getCastFlavour()
        {
            return $"A sly insult spoken, a long blade flourished, a challenge accepted, a time and place chosen.";
        }

        public override Sprite getSprite()
        {
            return target.getPortraitForeground();
        }

        public override Challenge.challengeStat getChallengeType()
        {
            return Challenge.challengeStat.MIGHT;
        }

        public override bool valid()
        {
            return true;
        }

        public override bool validFor(UM ua)
        {
            return false;
        }

        public override bool validFor(UA ua)
        {
            return ua.location == target.location;
        }

        public override int isGoodTernary()
        {
            return -1;
        }

        public override double getProgressPerTurnInner(UA unit, List<ReasonMsg> msgs)
        {
            msgs?.Add(new ReasonMsg("Base", 1.0));
            return 1.0;
        }

        public override double getComplexity()
        {
            return 0;
        }

        public override void onImmediateBegin(UA ua)
        {
            if (ua.isCommandable() || target.isCommandable())
            {
                if (ua.map.automatic)
                {
                    new BattleAgents_Duel(target, ua).automatic();
                }
                else
                {
                    target.engagedBy = ua;
                    ua.engaging = target;
                    ua.turnLastEngaged = ua.map.turn;
                    target.turnLastEngaged = ua.map.turn;

                    if (ModCore.GetComLib().data.isPlayerTurn)
                    {
                        ua.map.world.prefabStore.popBattle(new BattleAgents_Duel(ua, target));
                    }
                    else
                    {
                        ModCore.Get().pendingDuels.Add(new Tuple<UA, UA>(ua, target));
                    }
                }
            }
            else
            {
                new BattleAgents_Duel(ua, target).automatic();
            }

            ua.task = null;
        }

        public override int getCompletionProfile()
        {
            return map.param.ua_profileFromAttacking * 2 / 3;
        }

        public override int getCompletionMenace()
        {
            return 0;
        }

        public override int[] buildPositiveTags()
        {
            return new int[]
                {
                    Tags.COMBAT,
                    Tags.CRUEL,
                    Tags.MIGHT
                };
        }

        public override int[] buildNegativeTags()
        {
            if (target != null && target.person != null)
            {
                return new int[]
                {
                    target.person.index + 10000
                };
            }

            return new int[0];
        }
    }
}
