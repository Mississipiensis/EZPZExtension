// EZPZExtension, Copyright (C) 2026 Mississipiensis
// SPDX-License-Identifier: GPL-3.0-only. See LICENSE and NOTICE.md.

using System;
using System.Linq.Expressions;
using System.Reflection;

namespace EZPZ
{
    // Reads BasePlayer.userID without naming its type. Some game builds store it as a wrapper with an
    // implicit conversion to ulong, others as a plain ulong; code compiled against one fails to load the
    // field on the other. The reader is built once, at first use, from whatever the running game has.
    internal static class PlayerIds
    {
        private static readonly Func<BasePlayer, ulong> Reader = Build();

        internal static ulong EzId(this BasePlayer player) => Reader(player);

        private static Func<BasePlayer, ulong> Build()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            ParameterExpression player = Expression.Parameter(typeof(BasePlayer), "player");
            MemberInfo member = (MemberInfo)typeof(BasePlayer).GetField("userID", flags) ?? typeof(BasePlayer).GetProperty("userID", flags);
            if (member != null)
            {
                try
                {
                    Expression value = Expression.MakeMemberAccess(player, member);
                    return Expression.Lambda<Func<BasePlayer, ulong>>(Expression.Convert(value, typeof(ulong)), player).Compile();
                }
                catch (InvalidOperationException) { }
            }
            return p => ulong.TryParse(p.UserIDString, out ulong id) ? id : 0UL;
        }
    }
}
