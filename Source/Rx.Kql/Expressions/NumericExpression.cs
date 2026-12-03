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

    [Operator("-", "+", "*", "/")]
    public class NumericExpression : BinaryExpression
    {
        public override object GetValue(IDictionary<string, object> evt)
        {
            var left = Left.GetValue(evt);
            var right = Right.GetValue(evt);
            if (left == null || right == null)
                return null;

            if ((left is decimal || right is decimal) &&
                (left is int or long or decimal) && (right is int or long or decimal))
            {
                var a = Convert.ToDecimal(left);
                var b = Convert.ToDecimal(right);
                return Operator switch
                {
                    "+" => a + b,
                    "-" => a - b,
                    "*" => a * b,
                    "/" => a / b,
                    _ => throw new InvalidOperationException($"Invalid Operator: {Operator}")
                };
            }

            // Canonical numeric carriers must not pass through culture-sensitive text
            // or an intermediate double for integer-only arithmetic.
            if ((left is int or long) && (right is int or long))
            {
                var a = Convert.ToInt64(left);
                var b = Convert.ToInt64(right);
                return Operator switch
                {
                    "+" => checked(a + b),
                    "-" => checked(a - b),
                    "*" => checked(a * b),
                    "/" => a / b,
                    _ => throw new InvalidOperationException($"Invalid Operator: {Operator}")
                };
            }

            if ((left is int or long or double) && (right is int or long or double))
            {
                var a = Convert.ToDouble(left);
                var b = Convert.ToDouble(right);
                return Operator switch
                {
                    "+" => a + b,
                    "-" => a - b,
                    "*" => a * b,
                    "/" => a / b,
                    _ => throw new InvalidOperationException($"Invalid Operator: {Operator}")
                };
            }

            var leftValue = RxKqlCommonFunctions.ParseNumericExpressionItem(left.ToString());
            var rightValue = RxKqlCommonFunctions.ParseNumericExpressionItem(right.ToString());

            if (leftValue is int || leftValue is long || leftValue is double)
            {
                var num1 = Convert.ToDouble(leftValue);
                var num2 = Convert.ToDouble(rightValue);

                switch (Operator)
                {
                    case "-":
                        return num1 - num2;

                    case "+":
                        return num1 + num2;

                    case "*":
                        return num1 * num2;

                    case "/":
                        return num1 / num2;

                    default:
                        throw new InvalidOperationException($"Invalid Operator: {Operator}");
                }
            }
            else if (leftValue is DateTime)
            {
                var date1 = Convert.ToDateTime(leftValue);
                var date2 = Convert.ToDateTime(rightValue);

                switch (Operator)
                {
                    case "-":
                        return date1 - date2;

                    case "+":
                        return new DateTime(date1.Ticks + date2.Ticks);

                    default:
                        throw new InvalidOperationException($"Invalid Operator: {Operator}");
                }
            }
            else
            {
                throw new InvalidOperationException($"Invalid Numeric type: {leftValue.GetType()}");
            }
        }
    }
}
