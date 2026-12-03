// /********************************************************
// *                                                       *
// *   Copyright (C) Microsoft. All rights reserved.       *
// *   Licensed under the MIT license.                     *
// *                                                       *
// ********************************************************/

namespace System.Reactive.Kql
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    [Operator("==", "!=")]
    public class EqualsExpression : BinaryExpression
    {
        public override object GetValue(IDictionary<string, object> value)
        {
            var leftVal = Left.GetValue(value);
            var rightVal = Right.GetValue(value);

            // KQL equality and inequality have explicit nullable operand semantics.
            if (leftVal == null && rightVal == null)
                return null;
            if (leftVal == null || rightVal == null)
                return Operator switch
                {
                    "==" => false,
                    "!=" => true,
                    _ => throw new InvalidOperationException(Operator)
                };

            // Do not round a fractional real to an integer, or narrow a long
            // to Int32, merely because of operand ordering.
            if (TryNumericEquality(leftVal, rightVal, out var equal))
                return Operator switch
                {
                    "==" => equal,
                    "!=" => !equal,
                    _ => throw new InvalidOperationException(Operator)
                };

            switch (leftVal)
            {

                case bool b:
                    return CheckEquals(b, Convert.ToBoolean(rightVal));
                case string s:
                    return CheckEquals(s, Convert.ToString(rightVal));
                case ushort u:
                    return CheckEquals(u, Convert.ToUInt16(rightVal));
                case int i:
                    return CheckEquals(i, Convert.ToInt32(rightVal));
                case long l:
                    return CheckEquals(l, Convert.ToInt64(rightVal));
                case decimal d:
                    return CheckEquals(d, Convert.ToDecimal(rightVal));
                case TimeSpan ts:
                    return CheckEquals(ts, TimeSpan.Parse(rightVal.ToString()));
                case double db:
                    return CheckEquals(db, Convert.ToDouble(rightVal));
                case DateTime dt:
                    return CheckEquals(dt, Convert.ToDateTime(rightVal));
                case object e when leftVal.GetType().IsEnum:
                    return CheckEquals(leftVal.ToString(), rightVal.ToString());
                default:
                    throw new ArgumentException($"Unsupported type {leftVal.GetType()}");
            }
        }

        internal static bool TryNumericEquality(object left, object right, out bool equal)
        {
            if ((left is decimal || right is decimal) &&
                (left is int or long or decimal) && (right is int or long or decimal))
            {
                equal = Convert.ToDecimal(left).Equals(Convert.ToDecimal(right));
                return true;
            }

            if ((left is int or long or double) && (right is int or long or double))
            {
                equal = left is double || right is double
                    ? Convert.ToDouble(left).Equals(Convert.ToDouble(right))
                    : Convert.ToInt64(left).Equals(Convert.ToInt64(right));
                return true;
            }

            equal = false;
            return false;
        }

        private bool CheckEquals<T>(T a, T b) where T : IEquatable<T>
        {
            switch (Operator)
            {
                case "==":
                    return a.Equals(b);
                case "!=":
                    return !a.Equals(b);
                default:
                    throw new InvalidOperationException(Operator);
            }
        }
    }
}
