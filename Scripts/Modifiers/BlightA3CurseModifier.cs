using System;
using System.Linq;
using System.Threading.Tasks;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models.CardPools;
using BlightMod.Modifiers;

namespace BlightMod.Modifiers.A3
{
    /// <summary>
    /// 开局获得一个恶心效果：进入游戏时向牌库塞入一张诅咒
    /// （用作示例，后续你可以添加更多不同类型的A3开局词缀）
    /// </summary>
    public class BlightA3CurseModifier : BlightBaseModifier
    {
        // 游戏创建之后执行，发牌等
        protected override void AfterRunCreated(MegaCrit.Sts2.Core.Runs.RunState runState)
        {
            base.AfterRunCreated(runState);
            // 假设一开局就发一张诅咒卡。你也可以改为挂能力之类。
            // 因为这是异步逻辑，原版 Modifier 喜欢利用 `AfterActEntered` 之类，为了稳定我们在开局塞。
        }

        public override async Task AfterActEntered()
        {
            // 给玩家塞诅咒的逻辑，比如第一幕开始时
            if (base.RunState.CurrentActIndex == 0)
            {
                foreach (Player player in base.RunState.Players)
                {
                    CardModel canonicalCard = base.RunState.Rng.Niche.NextItem(
                        from c in ModelDb.CardPool<CurseCardPool>().GetUnlockedCards(player.UnlockState, player.RunState.CardMultiplayerConstraint)
                        where c.CanBeGeneratedByModifiers
                        select c);
                    
                    if (canonicalCard != null)
                    {
                        var card = player.RunState.CreateCard(canonicalCard, player);
                        var result = await CardPileCmd.Add(card, PileType.Deck);
                        if (LocalContext.IsMe(player))
                        {
                            CardCmd.PreviewCardPileAdd(result);
                        }
                    }
                }
            }
        }
    }
}
