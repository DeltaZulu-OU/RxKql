// /********************************************************
// *                                                       *
// *   Copyright (C) Microsoft. All rights reserved.       *
// *   Licensed under the MIT license.                     *
// *                                                       *
// ********************************************************/

namespace System.Reactive.Kql.Expressions
{
    using System;
    using System.Collections.Generic;
    using System.Reactive.Kql.ExceptionTypes;

    [Operator("<", ">", "<=", ">=")]
    public class ComparisonExpression : BinaryExpression
    {
        public override object GetValue(IDictionary<string, object> evt)
        {
            return CompareValues(Left.GetValue(evt), Right.GetValue(evt), Operator);
        }

        internal static bool? CompareValues(object leftVal, object rightVal, string op)
        {
            if (leftVal == null || rightVal == null)
                return null;
            
            if ((leftVal is decimal || rightVal is decimal) &&
                (leftVal is int or long or decimal) && (rightVal is int or long or decimal))
                return Compare(Convert.ToDecimal(leftVal), Convert.ToDecimal(rightVal), op);

            // Use a common numeric carrier instead of narrowing the right operand
            // to the left operand's type. Integer-only comparisons retain all bits.
            if ((leftVal is int or long or double) && (rightVal is int or long or double))
            {
                if (leftVal is double || rightVal is double)
                {
                    var a = Convert.ToDouble(leftVal);
                    var b = Convert.ToDouble(rightVal);
                    return op switch
                    {
                        "<" => a < b,
                        ">" => a > b,
                        "<=" => a <= b,
                        ">=" => a >= b,
                        _ => throw new InvalidOperationException(op)
                    };
                }

                return Compare(Convert.ToInt64(leftVal), Convert.ToInt64(rightVal), op);
            }

            if (leftVal is ushort)
            {
                return Compare((ushort)leftVal, Convert.ToUInt16(rightVal), op);
            }

            if (leftVal is int)
            {
                return Compare((int)leftVal, Convert.ToInt32(rightVal), op);
            }

            if (leftVal is long)
            {
                return Compare((long)leftVal, Convert.ToInt64(rightVal), op);
            }

            if (leftVal is decimal)
            {
                return Compare((decimal)leftVal, Convert.ToDecimal(rightVal), op);
            }

            if (leftVal is DateTime)
            {
                return Compare((DateTime)leftVal, Convert.ToDateTime(rightVal), op);
            }

            if (leftVal is DateTimeOffset)
            {
                DateTimeOffset dto = (DateTimeOffset)leftVal;
                return Compare(dto.DateTime, Convert.ToDateTime(rightVal), op);
            }

            throw new EvaluationTypeMismatchException($"Cannot perform operation {op} on types {leftVal.GetType()} and {rightVal.GetType()}");
        }

        private static bool Compare<T>(T a, T b, string op) where T : IComparable
        {
            switch (op)
            {
                case "<":
                    return a.CompareTo(b) < 0;
                case ">":
                    return a.CompareTo(b) > 0;
                case "<=":
                    return a.CompareTo(b) <= 0;
                case ">=":
                    return a.CompareTo(b) >= 0;
                case "==":
                    return a.CompareTo(b) == 0;
                case "!=":
                    return a.CompareTo(b) != 0;
                default:
                    throw new InvalidOperationException(op);
            }
        }
    }
}
