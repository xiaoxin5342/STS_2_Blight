using System;
using System.Threading;
using MegaCrit.Sts2.Core.Entities.Players;

namespace BlightMod.Enchantments
{
    internal static class BlightEnchantmentPlayContext
    {
        private static readonly AsyncLocal<Player?> CurrentPlayOwnerSlot = new AsyncLocal<Player?>();

        public static Player? CurrentPlayOwner => CurrentPlayOwnerSlot.Value;

        public static IDisposable PushOwner(Player? owner)
        {
            Player? previous = CurrentPlayOwnerSlot.Value;
            CurrentPlayOwnerSlot.Value = owner;
            return new Scope(previous);
        }

        private sealed class Scope : IDisposable
        {
            private readonly Player? _previous;
            private bool _disposed;

            public Scope(Player? previous)
            {
                _previous = previous;
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                CurrentPlayOwnerSlot.Value = _previous;
                _disposed = true;
            }
        }
    }
}